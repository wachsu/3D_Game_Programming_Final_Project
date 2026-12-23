# Renders logo_B_toiletpaper.svg to a transparent PNG with headless Microsoft Edge.
# Usage: pwsh Design/Logo/export_png.ps1 [-Width 2048] [-Out <path>]
param(
  [int]$Width = 2048,
  [string]$Out = "$PSScriptRoot\..\..\Assets\_Project\Art\UI\Logo\Logo_RestroomRescue.png"
)
$ErrorActionPreference = 'Stop'
$svgPath = Join-Path $PSScriptRoot 'logo_B_toiletpaper.svg'
$svg = Get-Content -Raw -Encoding UTF8 $svgPath
if ($svg -notmatch 'viewBox="([\d.\-]+) ([\d.\-]+) ([\d.]+) ([\d.]+)"') { throw 'viewBox not found' }
$height = [int][math]::Round($Width * [double]$Matches[4] / [double]$Matches[3])

$html = @"
<!DOCTYPE html><html><head><meta charset="utf-8">
<style>html,body{margin:0;padding:0;background:transparent;overflow:hidden}svg{display:block;width:${Width}px;height:${height}px}</style>
</head><body>$svg</body></html>
"@
$tmpDir = Join-Path ([System.IO.Path]::GetTempPath()) "logo_export_$PID"
New-Item -ItemType Directory -Force $tmpDir | Out-Null
$htmlPath = Join-Path $tmpDir 'logo.html'
[System.IO.File]::WriteAllText($htmlPath, $html, [System.Text.UTF8Encoding]::new($false))

$Out = [System.IO.Path]::GetFullPath($Out)
New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
# The Edge launcher returns before rendering finishes, so wait on the process.
Start-Process -FilePath $edge -Wait -RedirectStandardError (Join-Path $tmpDir 'edge.log') -ArgumentList @(
  '--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1',
  '--default-background-color=00000000', '--virtual-time-budget=8000',
  "--user-data-dir=$tmpDir\profile", "--window-size=$Width,$height",
  "--screenshot=$Out", "file:///$($htmlPath -replace '\\','/')")
Remove-Item -Recurse -Force $tmpDir -ErrorAction SilentlyContinue
if (-not (Test-Path $Out)) { throw "Export failed: $Out not written" }
"Wrote $Out (${Width}x$height)"
