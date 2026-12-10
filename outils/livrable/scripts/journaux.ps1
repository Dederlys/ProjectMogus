# Rassemble les journaux de ProjetMogus dans un zip sur le Bureau, à envoyer au développeur.
param([string]$Racine, [string]$Destination)

. "$PSScriptRoot\commun.ps1"

Write-Titre 'Récupération des journaux de ProjetMogus'

if (-not $Racine) { $Racine = $RacineMod }
$installation = Read-Installation $Racine
if (-not $installation) { Stop-AvecErreur "ProjetMogus n'est pas installé (« $Racine\$FichierInstallation » absent)." }
# $Jeu : la copie moddée, où sont BepInEx et ses journaux.
$Jeu = $installation.Copie
if (Test-CopieLancee $Jeu) {
    Write-Attention 'Among Us - ProjetMogus est encore ouvert : la fin du journal peut manquer. Mieux vaut fermer le jeu d''abord.'
}

$horodatage = Get-Date -Format 'yyyy-MM-dd_HH-mm'
$travail = Join-Path $env:TEMP "ProjetMogus-journaux-$horodatage"
if (Test-Path $travail) { Remove-Item $travail -Recurse -Force }
New-Item -ItemType Directory -Path $travail | Out-Null

$sources = @(
    # Journal BepInEx (tous les lancements depuis l'installation, en ajout) et erreurs.
    @{ Dossier = Join-Path $Jeu 'BepInEx'; Filtre = 'LogOutput*.log'; Vers = 'BepInEx' }
    @{ Dossier = Join-Path $Jeu 'BepInEx'; Filtre = 'ErrorLog*.log'; Vers = 'BepInEx' }
    # Historique des décisions du mod (cartes, rôles, résumés de partie) et réglages utilisés.
    @{ Dossier = Join-Path $Jeu 'BepInEx\config'; Filtre = '*.log'; Vers = 'config' }
    @{ Dossier = Join-Path $Jeu 'BepInEx\config'; Filtre = '*.cfg'; Vers = 'config' }
    @{ Dossier = Join-Path $Jeu 'BepInEx\config'; Filtre = 'ProjetMogus-*.png'; Vers = 'config' }
    # Relevés de carte (option « Relevé de la carte dans un fichier », repère C15.3).
    @{ Dossier = Join-Path $Jeu 'BepInEx\config'; Filtre = 'ProjetMogus-carte-*.txt'; Vers = 'config' }
    # Journal Unity : dernier lancement et celui d'avant (partagé avec le jeu Steam normal).
    @{ Dossier = Join-Path $env:USERPROFILE 'AppData\LocalLow\Innersloth\Among Us'; Filtre = 'Player*.log'; Vers = 'Unity' }
)

# Le jeu écrit en clair la date de naissance du compte à chaque lancement : masquée dans la copie envoyée,
# le journal d'origine n'est pas touché. Latin-1 : chaque octet est rendu tel quel, accents UTF-8 compris.
# Jusqu'à la fin de la valeur ou de la ligne : une ligne coupée (jeu arrêté net) est masquée aussi.
$latin1 = [Text.Encoding]::GetEncoding(28591)
function Hide-DateNaissance([string]$Fichier) {
    $texte = $latin1.GetString([IO.File]::ReadAllBytes($Fichier))
    $masque = [regex]::Replace($texte, '(?i)("dateOfBirth"[ \t]*:[ \t]*)[^,}\r\n]*', '$1"***"')
    if ($masque -cne $texte) { [IO.File]::WriteAllBytes($Fichier, $latin1.GetBytes($masque)) }
}

$total = 0
foreach ($s in $sources) {
    if (-not (Test-Path $s.Dossier)) { continue }
    $trouves = Get-ChildItem -Path $s.Dossier -Filter $s.Filtre -File -ErrorAction SilentlyContinue
    if (-not $trouves) { continue }
    $cible = Join-Path $travail $s.Vers
    New-Item -ItemType Directory -Force -Path $cible | Out-Null
    foreach ($f in $trouves) {
        # FileShare.ReadWrite : lisible même si le jeu tient encore le fichier ouvert.
        $flux = [IO.File]::Open($f.FullName, 'Open', 'Read', 'ReadWrite')
        try {
            $sortie = [IO.File]::Create((Join-Path $cible $f.Name))
            try { $flux.CopyTo($sortie) } finally { $sortie.Dispose() }
        } finally { $flux.Dispose() }
        if ($f.Extension -eq '.log') { Hide-DateNaissance (Join-Path $cible $f.Name) }
        Write-Ok "$($s.Vers)\$($f.Name)  ($([math]::Round($f.Length / 1KB)) Ko, modifié le $($f.LastWriteTime.ToString('dd/MM HH:mm')))"
        $total++
    }
}

# Plantages du jeu notés par Windows : le journal du mod s'arrête net, sans rien en dire.
# Champs lus par leur place (1000 : Application Error), pas dans le texte, qui dépend de la langue.
function Get-Plantages([string]$Copie, [int]$Jours = 30) {
    try {
        $evenements = @(Get-WinEvent -FilterHashtable @{
            LogName = 'Application'; ProviderName = 'Application Error'; Id = 1000; StartTime = (Get-Date).AddDays(-$Jours)
        } -ErrorAction Stop | Where-Object { $_.Properties.Count -gt 10 -and $_.Properties[0].Value -eq 'Among Us.exe' })
    } catch {
        # Get-WinEvent échoue aussi quand il n'y a simplement aucun événement.
        if ($_.FullyQualifiedErrorId -notlike 'NoMatchingEventsFound*') { return "Plantages : journal Windows illisible ($($_.Exception.Message))" }
        $evenements = @()
    }
    "Plantages du jeu notés par Windows en $Jours jours : $($evenements.Count)"
    foreach ($e in $evenements) {
        $p = $e.Properties
        $ou = if ("$($p[10].Value)".StartsWith($Copie, [StringComparison]::OrdinalIgnoreCase)) { 'copie moddée' } else { 'autre installation' }
        "  $($e.TimeCreated.ToString('yyyy-MM-dd HH:mm:ss')) : $($p[3].Value) $($p[4].Value), code $($p[6].Value), décalage $($p[7].Value) ($ou)"
    }
}

# Contexte utile pour lire les journaux.
$mod = Join-Path $Jeu 'BepInEx\plugins\ProjetMogus.dll'
$infos = @(
    "Journaux récupérés le $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
    "Windows : $([Environment]::OSVersion.VersionString)"
    "Installation : ProjetMogus $($installation.Version) le $($installation.Installe)"
    "Jeu Steam mis à jour depuis : $(try { if ((Get-EmpreinteJeu $installation.JeuSteam) -ne $installation.Empreinte) { 'oui' } else { 'non' } } catch { 'jeu Steam introuvable' })"
    "ProjetMogus.dll : $(if (Test-Path $mod) { (Get-FileHash $mod -Algorithm SHA256).Hash.Substring(0, 16) + ' du ' + (Get-Item $mod).LastWriteTime.ToString('yyyy-MM-dd HH:mm') } else { 'absente' })"
    "Among Us.exe : $((Get-Item (Join-Path $Jeu 'Among Us.exe')).LastWriteTime.ToString('yyyy-MM-dd'))"
    Get-Plantages $Jeu
)
Set-Content -Path (Join-Path $travail 'infos.txt') -Value $infos -Encoding UTF8

if ($total -eq 0) { Stop-AvecErreur "Aucun journal trouvé. Le jeu a-t-il été lancé au moins une fois avec ProjetMogus ?" }

if (-not $Destination) { $Destination = [Environment]::GetFolderPath('Desktop') }
$zip = Join-Path $Destination "ProjetMogus-journaux-$horodatage.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $travail '*') -DestinationPath $zip
Remove-Item $travail -Recurse -Force

Write-Titre 'Terminé'
Write-Info "Fichier créé : $zip"
Write-Info 'Envoyez ce fichier (Discord, mail…) avec quelques mots sur ce qui s''est passé et vers quelle heure.'
Start-Process explorer.exe -ArgumentList "/select,`"$zip`""
