# Fonctions communes aux scripts du livrable testeur de ProjetMogus.
# Ce fichier est enregistré en UTF-8 avec BOM par creer-livrable.ps1 (accents sous PowerShell 5.1).
#
# Principe : le jeu Steam n'est jamais modifié. L'installation copie Among Us dans
# %LOCALAPPDATA%\ProjetMogus\Among Us et y pose le mod ; un raccourci lance cette copie.

$ErrorActionPreference = 'Stop'

$script:RacineMod = Join-Path $env:LOCALAPPDATA 'ProjetMogus'
$script:FichierInstallation = 'installation.ini'
$script:NomRaccourci = 'Among Us - ProjetMogus.lnk'
# Fichiers de mod à ne jamais copier depuis le dossier Steam (s'il en contient d'un autre mod).
$script:ElementsMod = @('winhttp.dll', 'doorstop_config.ini', '.doorstop_version', '.thunderstoremm')
$script:DossiersMod = @('BepInEx', 'dotnet', '_avant-ProjetMogus')

function Write-Titre([string]$texte) {
    Write-Host ''
    Write-Host "=== $texte ===" -ForegroundColor Cyan
}

function Write-Ok([string]$texte) { Write-Host "  [OK] $texte" -ForegroundColor Green }
function Write-Info([string]$texte) { Write-Host "  $texte" }
function Write-Attention([string]$texte) { Write-Host "  [!] $texte" -ForegroundColor Yellow }

function Stop-AvecErreur([string]$texte) {
    Write-Host ''
    Write-Host "  [ERREUR] $texte" -ForegroundColor Red
    Write-Host ''
    exit 1
}

# Architecture d'un exécutable Windows : 'x64', 'x86' ou autre.
function Get-ArchitecturePE([string]$chemin) {
    $octets = [IO.File]::ReadAllBytes($chemin)
    $pe = [BitConverter]::ToInt32($octets, 0x3C)
    switch ([BitConverter]::ToUInt16($octets, $pe + 4)) {
        0x8664 { 'x64' }
        0x014C { 'x86' }
        default { 'inconnue' }
    }
}

# Dossiers de bibliothèque Steam : celui de Steam lui-même, puis ceux de libraryfolders.vdf.
function Get-BibliothequesSteam {
    $racines = @()
    foreach ($cle in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam', 'HKLM:\SOFTWARE\Valve\Steam') {
        try {
            $props = Get-ItemProperty -Path $cle -ErrorAction Stop
            foreach ($nom in 'SteamPath', 'InstallPath') {
                if ($props.$nom) { $racines += ($props.$nom -replace '/', '\') }
            }
        } catch {}
    }
    $racines += "${env:ProgramFiles(x86)}\Steam", "$env:ProgramFiles\Steam"

    $bibliotheques = @()
    foreach ($racine in ($racines | Select-Object -Unique)) {
        if (-not (Test-Path $racine)) { continue }
        $bibliotheques += $racine
        $vdf = Join-Path $racine 'steamapps\libraryfolders.vdf'
        if (Test-Path $vdf) {
            foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $bibliotheques += ($m.Groups[1].Value -replace '\\\\', '\')
            }
        }
    }
    $bibliotheques | Select-Object -Unique
}

# Dossier d'Among Us dans Steam (lu seulement), sinon demandé à l'utilisateur.
function Find-DossierAmongUs {
    foreach ($bib in Get-BibliothequesSteam) {
        $candidat = Join-Path $bib 'steamapps\common\Among Us'
        if (Test-Path (Join-Path $candidat 'Among Us.exe')) { return (Resolve-Path $candidat).Path }
    }

    Write-Attention "Among Us n'a pas été trouvé automatiquement dans Steam."
    Write-Info "Une fenêtre va s'ouvrir : choisissez le dossier qui contient « Among Us.exe »."
    Add-Type -AssemblyName System.Windows.Forms
    $dialogue = New-Object System.Windows.Forms.FolderBrowserDialog
    $dialogue.Description = "Choisissez le dossier d'Among Us dans Steam (celui qui contient Among Us.exe)"
    if ($dialogue.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) { return $null }
    if (-not (Test-Path (Join-Path $dialogue.SelectedPath 'Among Us.exe'))) {
        Stop-AvecErreur "Ce dossier ne contient pas « Among Us.exe »."
    }
    $dialogue.SelectedPath
}

# Empreinte du jeu (taille et date de GameAssembly.dll) : change à chaque mise à jour Steam.
function Get-EmpreinteJeu([string]$dossierJeu) {
    $f = Get-Item (Join-Path $dossierJeu 'GameAssembly.dll')
    "$($f.Length)-$($f.LastWriteTimeUtc.ToString('yyyyMMddHHmmss'))"
}

function Read-Installation([string]$racine) {
    $chemin = Join-Path $racine $FichierInstallation
    if (-not (Test-Path $chemin)) { return $null }
    $valeurs = @{}
    foreach ($l in Get-Content $chemin -Encoding UTF8) {
        if ($l -match '^\s*([^=#]+?)\s*=\s*(.*)$') { $valeurs[$Matches[1]] = $Matches[2] }
    }
    $valeurs
}

function Test-CopieLancee([string]$copie) {
    $exe = Join-Path $copie 'Among Us.exe'
    [bool](Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue | Where-Object {
        try { $_.Path -eq $exe } catch { $false }
    })
}

function Wait-CopieFermee([string]$copie) {
    while (Test-CopieLancee $copie) {
        Write-Attention "Among Us - ProjetMogus est ouvert. Fermez le jeu, puis appuyez sur Entrée."
        [void](Read-Host)
    }
}

function Get-CheminsRaccourcis {
    @(
        (Join-Path ([Environment]::GetFolderPath('Desktop')) $NomRaccourci)
        (Join-Path ([Environment]::GetFolderPath('Programs')) $NomRaccourci)
    )
}
