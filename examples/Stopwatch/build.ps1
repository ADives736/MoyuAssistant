param(
    [string]$SdkPath
)

$ErrorActionPreference = 'Stop'

$compiler64 = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$compiler32 = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$compiler = if (Test-Path $compiler64) { $compiler64 } else { $compiler32 }
if (!(Test-Path $compiler)) { throw '找不到 .NET Framework v4 csc.exe。' }

if ([string]::IsNullOrWhiteSpace($SdkPath)) {
    $sdk = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\dist\Moyu.Sdk.dll'))
} elseif ([System.IO.Path]::IsPathRooted($SdkPath)) {
    $sdk = [System.IO.Path]::GetFullPath($SdkPath)
} else {
    $sdk = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot $SdkPath))
}
if (!(Test-Path -LiteralPath $sdk -PathType Leaf)) { throw "找不到 SDK：$sdk" }

$stage = Join-Path ([System.IO.Path]::GetTempPath()) ('moyu-stopwatch-' + [Guid]::NewGuid().ToString('N'))
$output = Join-Path $PSScriptRoot 'Stopwatch.moyu'
New-Item -ItemType Directory -Path $stage | Out-Null

try {
    $app = Join-Path $stage 'app.dll'
    $argsList = @(
        '/nologo', '/target:library', '/optimize+', '/codepage:65001',
        "/out:$app", '/r:System.dll', '/r:System.Core.dll',
        '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', "/r:$sdk",
        (Join-Path $PSScriptRoot 'MoyuPlugin.cs')
    )
    & $compiler @argsList
    if ($LASTEXITCODE -ne 0) { throw '秒表示例编译失败。' }

    Add-Type -AssemblyName System.Drawing
    $iconPath = Join-Path $stage 'icon.png'
    $bitmap = New-Object System.Drawing.Bitmap 64, 64
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::Transparent)
    $tilePath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $tilePath.AddArc(4, 4, 56, 56, 180, 90)
    $tilePath.AddArc(4, 4, 56, 56, 270, 90)
    $tilePath.AddArc(4, 4, 56, 56, 0, 90)
    $tilePath.AddArc(4, 4, 56, 56, 90, 90)
    $tilePath.CloseFigure()
    $tileBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(7, 126, 109))
    $graphics.FillPath($tileBrush, $tilePath)
    $white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $graphics.FillEllipse($white, 17, 18, 30, 30)
    $graphics.FillRectangle($white, 28, 10, 8, 10)
    $hand = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(7, 126, 109)), 2.7
    $hand.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $hand.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $graphics.DrawLine($hand, 32, 33, 32, 23)
    $graphics.DrawLine($hand, 32, 33, 39, 37)
    $bitmap.Save($iconPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $hand.Dispose()
    $white.Dispose()
    $tileBrush.Dispose()
    $tilePath.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()

    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'manifest.json') -Destination (Join-Path $stage 'manifest.json')
    $zipPath = Join-Path $stage 'Stopwatch.zip'
    Compress-Archive -Path (Join-Path $stage 'app.dll'), (Join-Path $stage 'icon.png'), (Join-Path $stage 'manifest.json') -DestinationPath $zipPath -CompressionLevel Optimal -Force
    Copy-Item -LiteralPath $zipPath -Destination $output -Force
    Get-Item -LiteralPath $output
} finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
