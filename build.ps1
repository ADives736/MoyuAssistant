param(
  [switch]$Test,
  [switch]$RefreshIcons,
  [switch]$Pack,
  [string]$App,
  [string]$OutputDirectory
)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if($Test -and $App){throw '-Test and -App cannot be combined'}
$project=if($OutputDirectory){$OutputDirectory}elseif($Test){'build\test'}else{'dist'}
$project=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($project)
New-Item -ItemType Directory -Force -Path build | Out-Null
New-Item -ItemType Directory -Force -Path $project | Out-Null

$pluginIds=@(Get-ChildItem -LiteralPath plugins -Directory | Where-Object Name -ne 'shared' |
  Sort-Object Name | Select-Object -ExpandProperty Name)
if(!$pluginIds.Count){throw 'No bundled plugins found'}
if($App -and $App -ne 'all'){
  if($App -notin $pluginIds){throw "Unknown plugin: $App. Available: $($pluginIds -join ', ')"}
  $pluginIds=@($App.ToLowerInvariant())
}
foreach($id in $pluginIds){
  $manifest=Get-Content -LiteralPath "plugins\$id\manifest.json" -Raw -Encoding UTF8 | ConvertFrom-Json
  if($id -cnotmatch '^[a-z][a-z0-9.-]{0,47}$' -or $manifest.id -cne $id -or
     !(Test-Path -LiteralPath "plugins\$id\MoyuPlugin.cs" -PathType Leaf)){
    throw "Check plugin directory, manifest id and MoyuPlugin.cs: $id"
  }
}
$spiderResource='/resource:plugins\spider\SpiderPuzzles.dat,spider.dat'
$sdkPath=Join-Path $project 'Moyu.Sdk.dll'
if(!$App -or !(Test-Path -LiteralPath $sdkPath -PathType Leaf)){
  & $compiler /nologo /target:library /optimize+ /codepage:65001 "/out:$sdkPath" 'sdk\*.cs'
  if($LASTEXITCODE){throw 'Moyu SDK build failed'}
}

function Build-Plugins([string[]]$Ids) {
  $staging=(New-Item -ItemType Directory -Path ("build\plugins-"+[Guid]::NewGuid().ToString('N'))).FullName
  $iconTool=Join-Path $staging 'PluginIcon.exe'
  try {
    if($RefreshIcons){
      Copy-Item -LiteralPath $sdkPath -Destination $staging
      & $compiler /nologo /target:exe /optimize+ /codepage:65001 "/out:$iconTool" 'tools\PluginIcon.cs'
      if($LASTEXITCODE){throw 'Plugin icon tool build failed'}
    }
    foreach($id in $Ids){
      # Compile with a distinct assembly name before publishing as app.dll.
      $binary=Join-Path $staging "$id.dll"
      $icon=Join-Path $PSScriptRoot "plugins\$id\icon.png"
      $compileArgs=@('/nologo','/target:library','/optimize+','/codepage:65001',
        "/out:$binary","/r:$sdkPath","plugins\$id\*.cs")
      if($id -in @('spider','landlord')){$compileArgs+='plugins\shared\CardArt.cs'}
      if($id -eq 'spider'){$compileArgs+=$spiderResource}
      & $compiler @compileArgs
      if($LASTEXITCODE){throw "Plugin build failed: $id"}
      if($RefreshIcons){
        & $iconTool $binary $icon
        if($LASTEXITCODE){throw "Plugin icon generation failed: $id"}
      }

      $destination=Join-Path $project "Apps\$id"
      New-Item -ItemType Directory -Force -Path $destination | Out-Null
      Copy-Item -LiteralPath $binary -Destination (Join-Path $destination 'app.dll') -Force
      Copy-Item -LiteralPath $icon -Destination (Join-Path $destination 'icon.png') -Force
      Copy-Item -LiteralPath "plugins\$id\manifest.json" -Destination $destination -Force
      if($Pack){
        Add-Type -AssemblyName System.IO.Compression
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $packages=(New-Item -ItemType Directory -Force -Path 'build\packages').FullName
        $archive=Join-Path $staging "$id.moyu"
        $zip=[System.IO.Compression.ZipFile]::Open($archive,[System.IO.Compression.ZipArchiveMode]::Create)
        try {
          foreach($file in 'manifest.json','icon.png','app.dll'){
            $source=Join-Path $destination $file
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$source,$file) | Out-Null
          }
        } finally { $zip.Dispose() }
        Copy-Item -LiteralPath $archive -Destination $packages -Force
      }
    }
  } finally {
    Get-ChildItem -LiteralPath $staging -File | Remove-Item -Force
    Remove-Item -LiteralPath $staging
  }
}

Build-Plugins $pluginIds
if($App){
  $pluginIds | ForEach-Object { Get-Item -LiteralPath (Join-Path $project "Apps\$_\app.dll") }
  return
}

if(!(Test-Path 'build\webview.zip')){
  curl.exe -fLsS --retry 2 https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2365.46/microsoft.web.webview2.1.0.2365.46.nupkg -o build\webview.zip
  if($LASTEXITCODE){throw 'NuGet download failed'}
}
if((Get-FileHash build\webview.zip).Hash -ne '1B0146D842344B8462520FB38AD8EFF46E52031C19B955376C227BEC619FAEFD'){throw 'WebView2 SDK hash mismatch'}
if(!(Test-Path build\sdk\LICENSE.txt)){Expand-Archive build\webview.zip build\sdk -Force}
Copy-Item build\sdk\lib\net45\Microsoft.Web.WebView2.Core.dll,build\sdk\lib\net45\Microsoft.Web.WebView2.WinForms.dll,build\sdk\runtimes\win-x64\native\WebView2Loader.dll,build\sdk\LICENSE.txt,build\sdk\NOTICE.txt $project -Force
& $compiler /nologo /target:exe /codepage:65001 /out:build\icon.exe sdk\Ui.cs tests\Icon.cs
if($LASTEXITCODE){throw 'Icon build failed'}
& .\build\icon.exe
if($LASTEXITCODE){throw 'Icon generation failed'}
$name=([string][char]0x6478)+[char]0x9c7c+[char]0x52a9+[char]0x624b
$argsList=@('/nologo','/unsafe','/target:winexe','/platform:x64','/optimize+','/codepage:65001',"/out:$project\$name.exe",'/win32icon:build\fish.ico','/resource:src\demo.html,demo.html',"/r:$project\Microsoft.Web.WebView2.Core.dll","/r:$project\Microsoft.Web.WebView2.WinForms.dll","/r:$sdkPath",'/r:System.Security.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Web.Extensions.dll')
$argsList+='src\*.cs'
if($Test){
  # Partial-class test probes need the window sources, without duplicate plugin entry points.
  $argsList+=@('plugins\shared\CardArt.cs',$spiderResource,'/define:TEST','/r:System.Management.dll','tests\Smoke.cs')
  foreach($id in $pluginIds){
    $argsList+=@(Get-ChildItem -LiteralPath "plugins\$id" -Filter '*.cs' -File |
      Where-Object Name -ne 'MoyuPlugin.cs' | Select-Object -ExpandProperty FullName)
  }
  $argsList+=@(Get-ChildItem -LiteralPath tests -Filter '*Tests.cs' -File |
    Where-Object Name -ne 'SpiderPuzzlesTests.cs' | Select-Object -ExpandProperty FullName)
  $spiderTest=Join-Path $project 'CheckSpider.exe'
  & $compiler /nologo /optimize+ /codepage:65001 "/out:$spiderTest" $spiderResource plugins\spider\Spider.cs plugins\spider\SpiderPuzzles.cs tests\SpiderPuzzlesTests.cs
  if($LASTEXITCODE){throw 'Spider puzzle test build failed'}
  & $spiderTest
  if($LASTEXITCODE){throw 'Spider puzzle replay failed'}
}
& $compiler @argsList
if($LASTEXITCODE){throw 'Build failed'}
Get-Item "$project\$name.exe"
