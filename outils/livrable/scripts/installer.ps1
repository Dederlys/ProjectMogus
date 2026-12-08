# Installe ProjetMogus dans une COPIE d'Among Us, sans toucher au jeu Steam.
#   Copie : %LOCALAPPDATA%\ProjetMogus\Among Us (BepInEx + Reactor + MiraAPI + le mod)
#   Raccourcis « Among Us - ProjetMogus » sur le Bureau et dans le menu Démarrer.
# Lancé par « Installer.bat ». -Jeu force le dossier Steam, -Racine le dossier d'installation (essais).
param([string]$Jeu, [string]$Racine, [switch]$SansRaccourci)

. "$PSScriptRoot\commun.ps1"

$livrable = Split-Path $PSScriptRoot -Parent
$fichiers = Join-Path $livrable 'fichiers'
$version = (Get-Content (Join-Path $livrable 'VERSION.txt') -Raw).Trim()
if (-not $Racine) { $Racine = $RacineMod }
$copie = Join-Path $Racine 'Among Us'

Write-Titre "Installation de ProjetMogus $version"
Write-Info 'Le jeu installé par Steam ne sera pas modifié : le mod va dans une copie à part.'

if (-not $Jeu) { $Jeu = Find-DossierAmongUs }
if (-not $Jeu) { Stop-AvecErreur 'Installation annulée : aucun dossier choisi.' }
Write-Ok "Jeu Steam trouvé : $Jeu"

$arch = Get-ArchitecturePE (Join-Path $Jeu 'Among Us.exe')
if ($arch -ne 'x64') {
    Stop-AvecErreur "Cette version d'Among Us est en $arch ; le livrable ne prend en charge que la version Steam 64 bits."
}

Wait-CopieFermee $copie

$taille = (Get-ChildItem $Jeu -Recurse -File | Measure-Object Length -Sum).Sum
$lecteur = Get-PSDrive -Name ($env:LOCALAPPDATA.Substring(0, 1))
if (-not (Test-Path $copie) -and $lecteur.Free -lt $taille * 1.2) {
    Stop-AvecErreur "Pas assez de place sur le disque $($lecteur.Name): ($([math]::Round($taille / 1GB, 1)) Go nécessaires)."
}

$dejaLa = Test-Path (Join-Path $Racine $FichierInstallation)
Write-Info "$(if ($dejaLa) { 'Mise à jour' } else { 'Création' }) de la copie du jeu ($([math]::Round($taille / 1GB, 1)) Go), patientez…"

# Copie miroir du jeu Steam, sans ses éventuels fichiers de mod. Les éléments exclus ne sont
# pas effacés dans la copie : notre BepInEx (réglages, journaux) survit aux mises à jour.
New-Item -ItemType Directory -Force -Path $copie | Out-Null
$exclusFichiers = $ElementsMod + @('ProjetMogus-installe.txt')
& robocopy.exe $Jeu $copie /MIR /R:2 /W:2 /NFL /NDL /NJH /NJS /NP /XF @exclusFichiers /XD @DossiersMod | Out-Null
if ($LASTEXITCODE -ge 8) { Stop-AvecErreur "La copie du jeu a échoué (robocopy, code $LASTEXITCODE)." }
Write-Ok "Copie du jeu à jour : $copie"

# Chargeur (Doorstop) et moteur .NET 64 bits.
foreach ($f in 'winhttp.dll', 'doorstop_config.ini', '.doorstop_version') {
    Copy-Item (Join-Path $fichiers $f) $copie -Force
}
$dotnet = Join-Path $copie 'dotnet'
if (Test-Path $dotnet) { Remove-Item $dotnet -Recurse -Force }
Copy-Item (Join-Path $fichiers 'dotnet') $copie -Recurse

# BepInEx : core et plugins remplacés (pas de vieille DLL qui traîne), réglages du joueur gardés.
$bepinex = Join-Path $copie 'BepInEx'
New-Item -ItemType Directory -Force -Path $bepinex | Out-Null
foreach ($d in 'core', 'plugins', 'patchers') {
    $cible = Join-Path $bepinex $d
    if (Test-Path $cible) { Remove-Item $cible -Recurse -Force }
    Copy-Item (Join-Path $fichiers "BepInEx\$d") $bepinex -Recurse
}
Copy-Item (Join-Path $fichiers 'BepInEx\unity-libs') $bepinex -Recurse -Force
New-Item -ItemType Directory -Force -Path (Join-Path $bepinex 'config') | Out-Null
# BepInEx.cfg du livrable : journal gardé d'un lancement à l'autre, pas de console.
Copy-Item (Join-Path $fichiers 'BepInEx\config\BepInEx.cfg') (Join-Path $bepinex 'config') -Force
Write-Ok 'BepInEx, Reactor, MiraAPI et ProjetMogus installés dans la copie.'

# Presets d'essai (onglet Presets du jeu). Dossier partagé avec le jeu normal, qui ne s'en sert pas.
# Remplacés à chaque installation : un preset modifié en jeu se garde sous un autre nom.
$dossierPresets = Join-Path $env:USERPROFILE 'AppData\LocalLow\Innersloth\Among Us\mira_presets\fr.projetmogus.mod'
New-Item -ItemType Directory -Force -Path $dossierPresets | Out-Null
Copy-Item (Join-Path $livrable 'presets\*.cfg') $dossierPresets -Force
Write-Ok "Presets d'essai installés : $((Get-ChildItem (Join-Path $livrable 'presets\*.cfg')).BaseName -join ', ')."

# Lanceur et fichier d'installation (le lanceur y lit l'empreinte du jeu copié).
Copy-Item (Join-Path $PSScriptRoot 'lanceur.ps1') $Racine -Force
Set-Content -Path (Join-Path $Racine $FichierInstallation) -Encoding UTF8 -Value @(
    "Version=$version"
    "Installe=$(Get-Date -Format 'yyyy-MM-dd HH:mm')"
    "JeuSteam=$Jeu"
    "Copie=$copie"
    "Empreinte=$(Get-EmpreinteJeu $Jeu)"
)

if (-not $SansRaccourci) {
    $shell = New-Object -ComObject WScript.Shell
    foreach ($chemin in Get-CheminsRaccourcis) {
        $lnk = $shell.CreateShortcut($chemin)
        $lnk.TargetPath = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
        $lnk.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$(Join-Path $Racine 'lanceur.ps1')`""
        $lnk.WorkingDirectory = $copie
        $lnk.IconLocation = "$(Join-Path $copie 'Among Us.exe'),0"
        $lnk.Description = "Among Us avec ProjetMogus $version"
        $lnk.Save()
    }
    Write-Ok 'Raccourci « Among Us - ProjetMogus » créé sur le Bureau et dans le menu Démarrer.'
}

Write-Titre 'Terminé'
Write-Info 'Jeu normal : lancez Among Us depuis Steam, comme avant.'
Write-Info 'Jeu moddé : raccourci « Among Us - ProjetMogus » (Steam doit être ouvert, le raccourci s''en charge).'
Write-Info 'Le premier lancement moddé reste une à deux minutes sur un écran noir : c''est normal.'
Write-Info 'Pour envoyer vos journaux : « Envoyer-journaux.bat ». Pour tout retirer : « Desinstaller.bat ».'
