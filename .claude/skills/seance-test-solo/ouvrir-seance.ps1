# Ouvre une seance d'essais : garde l'ancien journal, ouvre le PDF de la procedure, lance le jeu modde SANS recompiler.
# A lancer seulement apres un controle-version.ps1 favorable, jeu ferme.
#   powershell -ExecutionPolicy Bypass -File .claude\skills\seance-test-solo\ouvrir-seance.ps1
#   ... -SansPdf / -SansJeu
# Pourquoi pas lancer.ps1 : il recompile, et le numero du dernier commit est ecrit dans la DLL ;
# l'empreinte ne serait plus celle du livrable publie.
# Chaines sans accents : PowerShell 5.1 lit ce fichier en ANSI.
param(
    [string]$Profil = "$env:APPDATA\Thunderstore Mod Manager\DataFolder\AmongUs\profiles\Default",
    [string]$Testeur = 'Dederlys',
    [switch]$SansPdf,
    [switch]$SansJeu
)

$ErrorActionPreference = 'Stop'
$racine = (Resolve-Path "$PSScriptRoot\..\..\..").Path
$steam = 'C:\Program Files (x86)\Steam\steam.exe'

if (-not $SansJeu -and (Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue)) {
    throw 'Le jeu est deja ouvert : ne pas le fermer, demander a l''utilisateur.'
}

# 1. Le journal BepInEx du profil est efface a chaque demarrage : en garder une copie.
$journal = "$Profil\BepInEx\LogOutput.log"
if (-not $SansJeu -and (Test-Path $journal)) {
    $log = Get-Item $journal
    $ligne = Select-String -Path $journal -Pattern 'Loading \[ProjetMogus ([^\]]+)\]' | Select-Object -Last 1
    $version = if ($ligne) { $ligne.Matches[0].Groups[1].Value } else { 'inconnue' }
    $dossier = "$racine\beta-tests\$Testeur-$($log.LastWriteTime.ToString('yyyy-MM-dd'))"
    New-Item -ItemType Directory -Force $dossier | Out-Null
    $copie = "$dossier\LogOutput-$($log.LastWriteTime.ToString('HH\hmm'))-$version.log"
    if (-not (Test-Path $copie)) { Copy-Item $journal $copie }
    "Ancien journal garde : $($copie.Substring($racine.Length + 1))"
}

# 2. PDF de la procedure : le plus haut numero de version.
if (-not $SansPdf) {
    $pdf = Get-ChildItem "$racine\livrable\ProjetMogus-procedure-de-test-*.pdf" |
        Sort-Object { [version]($_.BaseName -replace '^.*-', '') } | Select-Object -Last 1
    if (-not $pdf) { throw 'Aucun PDF de procedure dans livrable.' }
    $source = Get-Item "$racine\outils\livrable\procedure-de-test.html"
    "PDF ouvert : livrable\$($pdf.Name)"
    if ($source.LastWriteTime -gt $pdf.LastWriteTime) { 'ATTENTION : la source de la procedure est plus recente que ce PDF (etiquettes a jour dans le HTML seulement).' }
    Start-Process $pdf.FullName
}

# 3. Jeu modde par Steam, comme le gestionnaire Thunderstore (Among Us.exe en direct : erreur d'authentification Steam).
if (-not $SansJeu) {
    $cible = ($Profil -replace '\\', '/') + '/BepInEx/core/BepInEx.Unity.IL2CPP.dll'
    Start-Process $steam -ArgumentList @(
        '-applaunch', '945360',
        '--doorstop-enabled', 'true',
        '--doorstop-target-assembly', "`"$cible`""
    )
    "Jeu lance a $((Get-Date).ToString('HH:mm:ss')). Ecran noir une a deux minutes, puis controle-version.ps1 -ApresLancement."
}
