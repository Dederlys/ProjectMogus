# Fabrique le livrable testeur : livrable\ProjetMogus-testeur-<version>.zip
# Contenu : BepInEx 64 bits + Reactor + MiraAPI (pris dans le profil qui marche sur ce PC),
# ProjetMogus compilé à neuf, scripts d'installation / désinstallation / envoi des journaux.
#   powershell -ExecutionPolicy Bypass -File .\outils\creer-livrable.ps1
#   … -PdfSeul : seulement la procédure en PDF, dans livrable\ (quelques secondes, sans tests ni compilation).
#   … -Version Artistes : le livrable avec la version aux images d'artistes (défaut : IA, les images d'origine).
#     Son nom finit alors par « -artistes », et il n'est pas créé s'il manque une image à la DLL.
param(
    # « -Version » reste accepté ; la variable s'appelle autrement que le numéro de version lu plus bas
    # (PowerShell ne distingue pas $Version de $version : le script s'arrêtait en lisant le numéro).
    [Alias('Version')][ValidateSet('IA', 'Artistes')][string]$Edition = 'IA',
    [string]$Profil = "$env:APPDATA\Thunderstore Mod Manager\DataFolder\AmongUs\profiles\Default",
    [string]$Jeu = 'C:\Program Files (x86)\Steam\steamapps\common\Among Us',
    [switch]$SansTests,
    [switch]$PdfSeul
)

$ErrorActionPreference = 'Stop'
$projet = Split-Path $PSScriptRoot -Parent
$source = Join-Path $PSScriptRoot 'livrable'
$dotnetExe = 'C:\Program Files\dotnet\dotnet.exe'
$utf8Bom = New-Object System.Text.UTF8Encoding $true

function Get-ArchitecturePE([string]$chemin) {
    $octets = [IO.File]::ReadAllBytes($chemin)
    $pe = [BitConverter]::ToInt32($octets, 0x3C)
    [BitConverter]::ToUInt16($octets, $pe + 4)
}

function Assert-X64([string]$chemin) {
    if ((Get-ArchitecturePE $chemin) -ne 0x8664) { throw "Pas en 64 bits : $chemin (le livrable ne marcherait pas)." }
}

function Get-VersionProduit([string]$dll) {
    ((Get-Item $dll).VersionInfo.ProductVersion -split '\+')[0]
}

# Remplace « cle = valeur » dans une section donnée d'un fichier .cfg BepInEx.
function Set-ValeurCfg([string[]]$lignes, [string]$section, [string]$cle, [string]$valeur) {
    $courante = ''
    $trouve = $false
    $resultat = foreach ($l in $lignes) {
        if ($l -match '^\[(.+)\]\s*$') { $courante = $Matches[1] }
        if ($courante -eq $section -and $l -match "^$([regex]::Escape($cle))\s*=") { $trouve = $true; "$cle = $valeur" }
        else { $l }
    }
    if (-not $trouve) { throw "Clé [$section] $cle absente de BepInEx.cfg." }
    , $resultat
}

# 1. Tests et compilation.
if (-not $SansTests -and -not $PdfSeul) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $projet 'tester.ps1')
    if ($LASTEXITCODE -ne 0) { throw 'Des tests ont échoué : livrable non créé.' }
}
if (-not $PdfSeul) {
    & $dotnetExe build (Join-Path $projet 'ProjetMogus.csproj') -c Release -nologo -v minimal "-p:Edition=$Edition"
    if ($LASTEXITCODE -ne 0) { throw 'Échec de la compilation.' }
    # Ressources de la DLL : celles que le code de cette version demande, toutes, et rien d'autre.
    & $dotnetExe run -c Release --project (Join-Path $projet 'tests\ProjetMogus.Tests') -- --controle-version $Edition
    if ($LASTEXITCODE -ne 0) { throw "La DLL de la version $Edition n'est pas conforme (liste ci-dessus) : livrable non créé." }
}
$dllMod = Join-Path $projet "bin\Release\$Edition\ProjetMogus.dll"

$version = ([xml](Get-Content (Join-Path $projet 'ProjetMogus.csproj') -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
# Le numéro annoncé par le mod (BepInEx, Reactor) est écrit à part dans ProjetMogusPlugin.cs : Reactor
# l'exige identique chez tous les joueurs. Oublié en 0.1.7 : la DLL s'annonçait encore « 0.1.6 ».
$sourcePlugin = Get-Content (Join-Path $projet 'ProjetMogusPlugin.cs') -Raw -Encoding UTF8
$versionPlugin = [regex]::Match($sourcePlugin, 'const string Version = "([^"]+)"').Groups[1].Value
if ($versionPlugin -ne $version) {
    throw "Numéros différents : $version dans ProjetMogus.csproj, « $versionPlugin » dans ProjetMogusPlugin.cs. Mettez les deux à jour."
}
$bepProfil = Join-Path $Profil 'BepInEx'

# 2. Vérifications : tout ce qui part doit être en 64 bits (piège du pack Thunderstore x86).
Assert-X64 (Join-Path $Jeu 'winhttp.dll')
Assert-X64 (Join-Path $Jeu 'dotnet\coreclr.dll')

$versionBepInEx = Get-VersionProduit (Join-Path $bepProfil 'core\BepInEx.Core.dll')
$versionReactor = Get-VersionProduit (Join-Path $bepProfil 'plugins\Reactor.dll')
$versionMira = Get-VersionProduit (Join-Path $bepProfil 'plugins\MiraAPI.dll')

# Version du jeu, lue dans les données Unity (« 2026.12.1 »…).
$versionJeu = 'inconnue'
$ggm = Join-Path $Jeu 'Among Us_Data\globalgamemanagers'
if (Test-Path $ggm) {
    $texte = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($ggm))
    $m = [regex]::Match($texte, '\b(20\d\d\.\d{1,2}\.\d{1,2})\b')
    if ($m.Success) { $versionJeu = $m.Groups[1].Value }
}

# Procédure de test : HTML -> PDF par Edge sans fenêtre.
function New-PdfProcedure([string]$pdf) {
    $html = [IO.File]::ReadAllText("$source\procedure-de-test.html").Replace('{VERSION}', $version).Replace('{JEU}', $versionJeu).
        Replace('{BEPINEX}', $versionBepInEx).Replace('{REACTOR}', $versionReactor).Replace('{MIRAAPI}', $versionMira)
    $htmlTemp = Join-Path $env:TEMP "ProjetMogus-procedure-$PID.html"
    [IO.File]::WriteAllText($htmlTemp, $html, $utf8Bom)
    if (Test-Path $pdf) { Remove-Item $pdf -Force }
    $edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $edge) { throw 'Microsoft Edge introuvable : impossible de faire le PDF.' }
    $profilEdge = Join-Path $env:TEMP "ProjetMogus-edge-$PID"
    & $edge --headless=new --disable-gpu --no-pdf-header-footer "--user-data-dir=$profilEdge" "--print-to-pdf=$pdf" ([Uri]$htmlTemp).AbsoluteUri | Out-Null
    for ($i = 0; $i -lt 60 -and -not (Test-Path $pdf); $i++) { Start-Sleep -Milliseconds 500 }
    Start-Sleep -Seconds 1
    Remove-Item $htmlTemp -Force
    Remove-Item $profilEdge -Recurse -Force -ErrorAction SilentlyContinue
    if (-not (Test-Path $pdf)) { throw 'Le PDF de la procédure n''a pas été créé.' }
}

if ($PdfSeul) {
    $pdf = Join-Path $projet "livrable\ProjetMogus-procedure-de-test-$version.pdf"
    New-PdfProcedure $pdf
    Write-Host "Procédure : $pdf" -ForegroundColor Green
    return
}

# Place à prévoir pour la copie du jeu chez le testeur (jeu + mod, arrondi au demi-Go supérieur).
$octetsJeu = (Get-ChildItem $Jeu -Recurse -File | Measure-Object Length -Sum).Sum + 150MB
$tailleGo = ([math]::Ceiling($octetsJeu / 1GB * 2) / 2).ToString([Globalization.CultureInfo]::GetCultureInfo('fr-FR'))

# 3. Assemblage.
# Le livrable de la version IA garde son nom ; celui de la version artistes dit ce qu'il est.
$nom = "ProjetMogus-testeur-$version" + $(if ($Edition -eq 'Artistes') { '-artistes' } else { '' })
$sortie = Join-Path $projet 'livrable'
$dossier = Join-Path $sortie $nom
if (Test-Path $dossier) { Remove-Item $dossier -Recurse -Force }
$fichiers = Join-Path $dossier 'fichiers'
$bep = Join-Path $fichiers 'BepInEx'
New-Item -ItemType Directory -Force -Path "$dossier\scripts", "$bep\plugins", "$bep\config" | Out-Null

Copy-Item "$source\*.bat" $dossier
foreach ($ps in Get-ChildItem "$source\scripts\*.ps1") {
    [IO.File]::WriteAllText((Join-Path "$dossier\scripts" $ps.Name), [IO.File]::ReadAllText($ps.FullName), $utf8Bom)
}
$lisezmoi = [IO.File]::ReadAllText("$source\LISEZMOI.txt").
    Replace('{VERSION}', $version).Replace('{JEU}', $versionJeu).
    Replace('{EDITION}', $(if ($Edition -eq 'Artistes') { 'Starlight' } else { 'OG' })).
    Replace('{TAILLE}', $tailleGo).
    Replace('{BEPINEX}', $versionBepInEx).Replace('{REACTOR}', $versionReactor).Replace('{MIRAAPI}', $versionMira)
[IO.File]::WriteAllText((Join-Path $dossier 'LISEZMOI.txt'), $lisezmoi, $utf8Bom)
Set-Content -Path (Join-Path $dossier 'VERSION.txt') -Value $version -Encoding ASCII

foreach ($f in 'winhttp.dll', 'doorstop_config.ini', '.doorstop_version') { Copy-Item (Join-Path $Jeu $f) $fichiers }
Copy-Item (Join-Path $Jeu 'dotnet') $fichiers -Recurse
foreach ($d in 'core', 'patchers', 'unity-libs') { Copy-Item (Join-Path $bepProfil $d) $bep -Recurse }
Copy-Item (Join-Path $bepProfil 'plugins\Reactor.dll'), (Join-Path $bepProfil 'plugins\MiraAPI.dll'), $dllMod "$bep\plugins"

# Doorstop : cible relative au dossier du jeu, pour un lancement Steam normal.
$ini = Join-Path $fichiers 'doorstop_config.ini'
$contenuIni = Get-Content $ini
if (-not ($contenuIni -match '^enabled\s*=\s*true') -or -not ($contenuIni -match '^target_assembly\s*=\s*BepInEx\\core\\BepInEx\.Unity\.IL2CPP\.dll')) {
    throw 'doorstop_config.ini du jeu inattendu (enabled / target_assembly) : à vérifier.'
}

# BepInEx.cfg des testeurs : journal gardé d'un lancement à l'autre et écrit au fil de l'eau
# (rien de perdu si le jeu plante), pas de console noire à côté du jeu.
$cfg = Get-Content (Join-Path $bepProfil 'config\BepInEx.cfg')
$cfg = Set-ValeurCfg $cfg 'Logging.Disk' 'AppendLog' 'true'
$cfg = Set-ValeurCfg $cfg 'Logging.Disk' 'InstantFlushing' 'true'
$cfg = Set-ValeurCfg $cfg 'Logging.Console' 'Enabled' 'false'
[IO.File]::WriteAllLines("$bep\config\BepInEx.cfg", $cfg, $utf8Bom)

# Presets d'essai, faits à partir du preset « Default » que MiraAPI réécrit à chaque lancement
# avec les valeurs par défaut de la DLL installée (lancer le jeu une fois après chaque changement de réglages).
$presetDefaut = Join-Path $env:USERPROFILE 'AppData\LocalLow\Innersloth\Among Us\mira_presets\fr.projetmogus.mod\Default.cfg'
if ((Get-Item $presetDefaut).LastWriteTime -lt (Get-Item $dllMod).LastWriteTime) {
    Write-Warning "Preset Default plus ancien que la DLL : lancez le jeu moddé une fois pour le régénérer."
}
$base = Get-Content $presetDefaut -Encoding UTF8
$roles = $base | Where-Object { $_ -match '^Num (\S+) = ' } | ForEach-Object { ($_ -split ' ')[1] }

# Valeurs par défaut changées ou ajoutées en 0.1.3 : le preset « Default » de ce PC vient encore de la 0.1.2.
# Une clé absente est ajoutée à sa section.
function Set-OuAjouteCfg([string[]]$lignes, [string]$section, [string]$cle, [string]$valeur) {
    $debut = [Array]::IndexOf($lignes, "[$section]")
    if ($debut -lt 0) { throw "Section [$section] absente du preset Default." }
    for ($i = $debut + 1; $i -lt $lignes.Count -and $lignes[$i] -notmatch '^\['; $i++) {
        if ($lignes[$i] -match "^$([regex]::Escape($cle))\s*=") { return , (Set-ValeurCfg $lignes $section $cle $valeur) }
    }
    , @($lignes[0..$debut] + '' + "$cle = $valeur" + $lignes[($debut + 1)..($lignes.Count - 1)])
}
$g = 'ProjetMogus.Features'
foreach ($v in @(
        "$g.Roles.Medic.MedicOptions|ShowShield|ShieldedAndMedic"
        "$g.Roles.Medic.MedicOptions|DisplayDelay|15"
        "$g.Roles.Medic.MedicOptions|ShieldLostOnDeath|true"
        "$g.Roles.Deputy.DeputyOptions|Promotion|AfterMeeting"
        "$g.Roles.Deputy.DeputyOptions|KeepCuffs|false"
        "$g.Roles.Lovers.LoversOptions|Chat|true"
        "$g.Maps.Settings.FungleSettings|BinocularsGlintDelay|2"
        # Ajouté en 0.1.10 : absent du preset Default tant que le jeu n'a pas été lancé avec cette version.
        "$g.Roles.Guesser.GuesserOptions|CanGuessImpostors|true"
        # Ajoutés en 0.1.12 : même raison.
        "$g.Misc.MiscOptions|GhostZoom|true"
        "$g.Misc.MiscOptions|FirstShield|Nobody"
        "$g.Misc.MiscOptions|FirstShieldDuration|80")) {
    $section, $cle, $valeur = $v -split '\|'
    $base = Set-OuAjouteCfg $base $section $cle $valeur
}

function New-Preset([hashtable]$valeurs, [hashtable]$rolesValeurs) {
    $p = $base
    foreach ($cle in $valeurs.Keys) {
        $section, $nom = $cle -split '\|'
        $p = Set-ValeurCfg $p $section $nom $valeurs[$cle]
    }
    foreach ($r in $roles) {
        $p = Set-ValeurCfg $p 'Roles' "Num $r" $rolesValeurs.Num
        $p = Set-ValeurCfg $p 'Roles' "Chance $r" $rolesValeurs.Chance
    }
    , $p
}

$f = 'ProjetMogus.Features'
$presets = @{
    # Seul, partie locale avec 9 joueurs de test ; tous les rôles réglés (assez pour faire défiler la liste du Devin).
    'Essais-solo' = New-Preset @{
        "$f.TestPlayers.TestPlayerOptions|Count" = '9'
        "$f.TestPlayers.TestPlayerOptions|HostRole" = 'Random'
        "$f.TestPlayers.TestPlayerOptions|ForceTestRole" = 'false'
        "$f.TestPlayers.TestPlayerOptions|Vote" = 'Skip'
        "$f.Misc.MiscOptions|HideDeadPets" = 'true'
        "$f.Maps.MapRotationOptions|Enabled" = 'false'
        "$f.Roles.Distribution.RoleDistributionOptions|NeutralRoles" = '1'
        "$f.Roles.Vulture.VultureOptions|NumberToWin" = '3'
    } @{ Num = '1'; Chance = '50' }
    # À plusieurs, en ligne : carte tirée au sort, tous les rôles, modificateurs fréquents.
    'Essais-groupe' = New-Preset @{
        "$f.TestPlayers.TestPlayerOptions|Count" = '0'
        "$f.Misc.MiscOptions|HideDeadPets" = 'true'
        "$f.Maps.MapRotationOptions|Enabled" = 'true'
        "$f.Maps.MapRotationOptions|AvoidRepeat" = 'true'
        "$f.Roles.Distribution.RoleDistributionOptions|NeutralRoles" = '1'
        "$f.Roles.Vulture.VultureOptions|NumberToWin" = '3'
        "$f.Roles.Bait.BaitOptions|Chance" = '30'
        "$f.Roles.Bloody.BloodyOptions|Chance" = '30'
        "$f.Roles.Chameleon.ChameleonOptions|Chance" = '30'
        "$f.Roles.TieBreaker.TieBreakerOptions|Chance" = '30'
        "$f.Roles.Lovers.LoversOptions|Chance" = '20'
    } @{ Num = '1'; Chance = '50' }
}
$dossierPresets = Join-Path $dossier 'presets'
New-Item -ItemType Directory -Force -Path $dossierPresets | Out-Null
foreach ($nomPreset in $presets.Keys) {
    [IO.File]::WriteAllLines((Join-Path $dossierPresets "$nomPreset.cfg"), $presets[$nomPreset], (New-Object Text.UTF8Encoding $false))
}

$pdf = Join-Path $dossier "ProjetMogus-procedure-de-test-$version.pdf"
New-PdfProcedure $pdf

# 4. Zip (sous PowerShell 5.1, les noms d'entrées gardent des « \ » : sans souci pour l'Explorateur Windows).
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = Join-Path $sortie "$nom.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
[IO.Compression.ZipFile]::CreateFromDirectory($dossier, $zip, 'Optimal', $true)

# À côté du zip : la procédure et les presets, pour les lire sans décompresser.
Copy-Item $pdf $sortie -Force
$presetsACote = Join-Path $sortie 'presets'
if (Test-Path $presetsACote) { Remove-Item $presetsACote -Recurse -Force }
Copy-Item $dossierPresets $sortie -Recurse

Write-Host ''
Write-Host "Procédure : $(Join-Path $sortie (Split-Path $pdf -Leaf))" -ForegroundColor Green
Write-Host "Livrable : $zip ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) Mo)" -ForegroundColor Green
Write-Host "  ProjetMogus $version (images : $Edition), jeu $versionJeu, BepInEx $versionBepInEx, Reactor $versionReactor, MiraAPI $versionMira"
