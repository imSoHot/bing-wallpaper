param(
    [string]$OutputDirectory = $PSScriptRoot
)

$buildTime = [TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([DateTimeOffset]::UtcNow, 'China Standard Time')
$suffix = $buildTime.ToString('yyyyMMdd-HHmmss', [Globalization.CultureInfo]::InvariantCulture)
$outputPath = Join-Path $OutputDirectory "BingWallpaper-Welleast-${suffix}.exe"
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$icon = Join-Path $PSScriptRoot 'BingWallpaper.ico'
$source = Join-Path $PSScriptRoot 'BingWallpaper.cs'

& $compiler /nologo /target:winexe /codepage:65001 "/win32icon:$icon" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll "/out:$outputPath" $source
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }

Write-Output $outputPath
