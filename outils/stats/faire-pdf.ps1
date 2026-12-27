# Transforme la page de stats (HTML produit par rapport.py) en PDF, avec Edge sans fenêtre,
# comme outils\creer-livrable.ps1 le fait pour la procédure de test.
# Usage : .\faire-pdf.ps1 <page.html> <sortie.pdf>
param(
    [Parameter(Mandatory = $true)][string]$Html,
    [Parameter(Mandatory = $true)][string]$Pdf
)

$ErrorActionPreference = 'Stop'
$Html = (Resolve-Path $Html).Path
$Pdf = [IO.Path]::GetFullPath($Pdf)

$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge introuvable : impossible de faire le PDF.' }

if (Test-Path $Pdf) { Remove-Item $Pdf -Force }
$profilEdge = Join-Path $env:TEMP "ProjetMogus-edge-$PID"
& $edge --headless=new --disable-gpu --no-pdf-header-footer "--user-data-dir=$profilEdge" "--print-to-pdf=$Pdf" ([Uri]$Html).AbsoluteUri | Out-Null
for ($i = 0; $i -lt 60 -and -not (Test-Path $Pdf); $i++) { Start-Sleep -Milliseconds 500 }
Start-Sleep -Seconds 1
if (Test-Path $profilEdge) { Remove-Item $profilEdge -Recurse -Force -ErrorAction SilentlyContinue }

if (-not (Test-Path $Pdf)) { throw "PDF non produit : $Pdf" }
"PDF écrit : $Pdf ($([math]::Round((Get-Item $Pdf).Length / 1KB)) Ko)"
