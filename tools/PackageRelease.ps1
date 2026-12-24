[CmdletBinding()]
param(
    [ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+$')]
    [string]$Version = '0.1.0',
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if (!$OutputDirectory) {
    $OutputDirectory = Join-Path $repoRoot 'build\release'
}
$outputRoot = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$archiveName = "MoyuAssistant-v$Version-win-x64.zip"
$outputPath = Join-Path $outputRoot $archiveName
$documents = @('LICENSE', 'THIRD_PARTY_NOTICES.md', '使用说明.md')
foreach ($document in $documents) {
    if (!(Test-Path -LiteralPath (Join-Path $repoRoot $document) -PathType Leaf)) {
        throw "Missing release document: $document"
    }
}

$temporaryRoot = [System.IO.Path]::GetFullPath((Join-Path ([System.IO.Path]::GetTempPath()) '.'))
$stagePath = Join-Path $temporaryRoot ('moyu-release-' + [Guid]::NewGuid().ToString('N'))
$stageRoot = (New-Item -ItemType Directory -Path $stagePath).FullName
$releaseRoot = Join-Path $stageRoot 'app'
$archivePath = Join-Path $stageRoot $archiveName

try {
    Push-Location -LiteralPath $repoRoot
    try {
        & (Join-Path $repoRoot 'build.ps1') -OutputDirectory $releaseRoot | Out-Host
    } finally {
        Pop-Location
    }

    foreach ($document in $documents) {
        Copy-Item -LiteralPath (Join-Path $repoRoot $document) -Destination $releaseRoot
    }

    # Only distribute program files. Never pick up profiles, saves or logs.
    $entries = $documents + @(
        '摸鱼助手.exe', 'Moyu.Sdk.dll', 'LICENSE.txt', 'NOTICE.txt',
        'Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll',
        'WebView2Loader.dll'
    )
    foreach ($plugin in (Get-ChildItem -LiteralPath (Join-Path $repoRoot 'plugins') -Directory)) {
        if ($plugin.Name -eq 'shared') { continue }
        foreach ($name in 'manifest.json', 'icon.png', 'app.dll') {
            $entries += "Apps/$($plugin.Name)/$name"
        }
    }
    $actual = Get-ChildItem -LiteralPath $releaseRoot -Force -Recurse -File | ForEach-Object {
        $_.FullName.Substring($releaseRoot.Length + 1).Replace('\', '/')
    }
    if (Compare-Object $entries $actual -CaseSensitive) {
        throw 'Release contains unexpected files or is missing required files.'
    }

    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::Open(
        $archivePath, [System.IO.Compression.ZipArchiveMode]::Create, [System.Text.Encoding]::UTF8)
    try {
        foreach ($entryName in $entries) {
            $file = Get-Item -LiteralPath (Join-Path $releaseRoot $entryName)
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive, $file.FullName, $entryName, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } finally {
        $archive.Dispose()
    }

    New-Item -ItemType Directory -Force -Path $outputRoot | Out-Null
    Copy-Item -LiteralPath $archivePath -Destination $outputPath -Force
    Get-Item -LiteralPath $outputPath
} finally {
    $stage = Get-Item -LiteralPath $stageRoot -Force -ErrorAction SilentlyContinue
    if ($stage -and $stage.FullName -eq $stagePath -and $stage.Parent.FullName -eq $temporaryRoot -and
        !($stage.Attributes -band [System.IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
