# Photographie une page HTML en PNG, avec Edge sans fenêtre (image à partager, par exemple la tier list).
# Usage : .\faire-image.ps1 <page.html> <sortie.png> [-Largeur 1400] [-Hauteur 900] [-Echelle 2]
param(
    [Parameter(Mandatory = $true)][string]$Html,
    [Parameter(Mandatory = $true)][string]$Png,
    [int]$Largeur = 1400,
    [int]$Hauteur = 900,
    [int]$Echelle = 2
)

$ErrorActionPreference = 'Stop'
$Html = (Resolve-Path $Html).Path
$Png = [IO.Path]::GetFullPath($Png)

$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge introuvable : impossible de faire l''image.' }

if (Test-Path $Png) { Remove-Item $Png -Force }
$profilEdge = Join-Path $env:TEMP "ProjetMogus-edge-$PID"
& $edge --headless=new --disable-gpu --hide-scrollbars "--user-data-dir=$profilEdge" "--window-size=$Largeur,$Hauteur" `
    "--force-device-scale-factor=$Echelle" "--screenshot=$Png" ([Uri]$Html).AbsoluteUri | Out-Null
for ($i = 0; $i -lt 60 -and -not (Test-Path $Png); $i++) { Start-Sleep -Milliseconds 500 }
Start-Sleep -Seconds 1
if (Test-Path $profilEdge) { Remove-Item $profilEdge -Recurse -Force -ErrorAction SilentlyContinue }

if (-not (Test-Path $Png)) { throw "Image non produite : $Png" }
"Image : $Png ($([math]::Round((Get-Item $Png).Length / 1KB)) Ko)"
