# Fabrique les deux versions du mod à partir du même code, et contrôle chaque DLL avant de la poser
# dans livrable\versions :
#   - IA       : images et mélodie d'origine (faites par IA), même affichage qu'avant ;
#   - Artistes : images d'artistes et images lues dans le jeu, aucune image ni son fait par IA.
#                C'est celle qu'on donne à Starlight.
# Les deux portent le même nom de fichier (ProjetMogus.dll), le même identifiant et le même numéro :
# elles jouent ensemble dans la même partie. Pour ne pas les confondre, chacune sort dans un dossier
# à son nom, avec un fichier controle.txt ; et la DLL elle-même dit ce qu'elle est (voir -Quelle).
#
#   powershell -ExecutionPolicy Bypass -File .\outils\fabriquer-versions.ps1
#   … -Version Artistes            une seule version (IA, Artistes ; défaut : Toutes)
#   … -ImagesArtistes <dossier>    reprend d'abord, telles quelles, les images de ce dossier dans Resources\Artistes
#   … -Essai                       pose quand même une version artistes à qui il manque des images, dans un
#                                  dossier marqué INCOMPLET, pour les essais en jeu (jamais à donner)
#   … -Android                     vérifie aussi que chaque version compile contre les bibliothèques Android
#   … -SansTests                   saute les tests unitaires
#   … -Quelle <ProjetMogus.dll>    dit seulement de quelle version est cette DLL, sans rien fabriquer
#
# Contrôles de chaque DLL (faits par le projet de tests, qui lit la DLL sans la charger) : toutes les
# images et tous les sons que le code de la version demande y sont, rien d'autre n'y est, chacun est
# identique au fichier du projet ; dans la version artistes, aucune ressource n'a l'empreinte d'une
# image ou d'un son de la version IA. S'il manque quelque chose, le script s'arrête en donnant la liste.
# Aucune image n'est créée ni retouchée ici : les fichiers sont copiés et embarqués tels quels.
param(
    [ValidateSet('IA', 'Artistes', 'Toutes')][string]$Version = 'Toutes',
    [string]$ImagesArtistes,
    [switch]$Essai,
    [switch]$Android,
    [switch]$SansTests,
    [string]$Quelle
)

$ErrorActionPreference = 'Stop'
# Les outils appelés (dotnet, git) écrivent en UTF-8 : sans cela, leurs accents sont abîmés dans controle.txt.
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$projet = Split-Path $PSScriptRoot -Parent
$dotnetExe = 'C:\Program Files\dotnet\dotnet.exe'
$utf8Bom = New-Object System.Text.UTF8Encoding $true
$tests = Join-Path $projet 'tests\ProjetMogus.Tests'

# Version d'une DLL du mod, lue dans ses propriétés (« Nom du produit » : ProjetMogus (IA) ou (Artistes)).
function Get-VersionImages([string]$dll) {
    $produit = (Get-Item $dll).VersionInfo.ProductName
    if ($produit -match '\((IA|Artistes)\)') { return $Matches[1] }
    'inconnue (DLL d''avant les deux versions : images IA)'
}

if ($Quelle) {
    if (-not (Test-Path $Quelle)) { throw "Fichier introuvable : $Quelle" }
    $numero = ((Get-Item $Quelle).VersionInfo.ProductVersion -split '\+')[0]
    Write-Host "$Quelle"
    Write-Host "  ProjetMogus $numero, version des images : $(Get-VersionImages $Quelle)"
    Write-Host "  empreinte SHA-256 : $((Get-FileHash $Quelle -Algorithm SHA256).Hash)"
    return
}

$editions = if ($Version -eq 'Toutes') { @('IA', 'Artistes') } else { @($Version) }

# Le numéro annoncé par le mod est écrit à deux endroits : ils doivent être montés ensemble.
$numero = ([xml](Get-Content (Join-Path $projet 'ProjetMogus.csproj') -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$sourcePlugin = Get-Content (Join-Path $projet 'ProjetMogusPlugin.cs') -Raw -Encoding UTF8
$numeroPlugin = [regex]::Match($sourcePlugin, 'const string Version = "([^"]+)"').Groups[1].Value
if ($numeroPlugin -ne $numero) {
    throw "Numéros différents : $numero dans ProjetMogus.csproj, « $numeroPlugin » dans ProjetMogusPlugin.cs. Mettez les deux à jour."
}

# 1. Images d'artistes reprises d'un autre dossier : copie octet pour octet, rien n'est modifié.
if ($ImagesArtistes) {
    if (-not (Test-Path $ImagesArtistes)) { throw "Dossier d'images introuvable : $ImagesArtistes" }
    $cible = Join-Path $projet 'Resources\Artistes'
    $nouvelles = 0; $changees = 0; $pareilles = 0
    foreach ($fichier in Get-ChildItem $ImagesArtistes -File | Where-Object { $_.Extension -in '.png', '.wav' }) {
        $ici = Join-Path $cible $fichier.Name
        if (-not (Test-Path $ici)) { $nouvelles++; Write-Host "  nouvelle : $($fichier.Name)" }
        elseif ((Get-FileHash $ici -Algorithm SHA256).Hash -ne (Get-FileHash $fichier.FullName -Algorithm SHA256).Hash) { $changees++; Write-Host "  changée  : $($fichier.Name)" }
        else { $pareilles++; continue }
        Copy-Item $fichier.FullName $ici -Force
    }
    Write-Host "Images d'artistes reprises de $ImagesArtistes : $nouvelles nouvelle(s), $changees changée(s), $pareilles inchangée(s)." -ForegroundColor Green
}

# 2. Tests : ils compilent les deux versions et comparent les deux DLL (même réseau, mêmes classes).
if (-not $SansTests) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $projet 'tester.ps1')
    if ($LASTEXITCODE -ne 0) { throw 'Des tests ont échoué : aucune version fabriquée.' }
}

$sortie = Join-Path $projet 'livrable\versions'
$commit = (& git -C $projet log -1 --format='%h %ad %s' '--date=format:%d/%m/%Y %H:%M')
$modifies = @(& git -C $projet status --short).Count
$resultats = @()

foreach ($edition in $editions) {
    Write-Host ''
    Write-Host "=== Version $edition ===" -ForegroundColor Cyan

    # 3. Compilation. La vérification Android passe d'abord : la DLL gardée est celle compilée pour le PC,
    # la même que charge Starlight.
    if ($Android) {
        & $dotnetExe build (Join-Path $projet 'ProjetMogus.csproj') -c Release -nologo -v quiet -clp:NoSummary "-p:Edition=$edition" '-p:GameLibs=Android' "-p:OutputPath=bin\Android\$edition\"
        if ($LASTEXITCODE -ne 0) { throw "La version $edition ne compile pas contre les bibliothèques Android." }
        Write-Host "  compile contre les bibliothèques Android."
    }
    & $dotnetExe build (Join-Path $projet 'ProjetMogus.csproj') -c Release -nologo -v quiet -clp:NoSummary "-p:Edition=$edition"
    if ($LASTEXITCODE -ne 0) { throw "Échec de la compilation de la version $edition." }

    $dll = Join-Path $projet "bin\Release\$edition\ProjetMogus.dll"
    $lue = Get-VersionImages $dll
    if ($lue -ne $edition) { throw "La DLL compilée pour la version $edition se dit « $lue » : compilation à revoir." }

    # 4. Contrôle des ressources réellement dans la DLL.
    $controle = & $dotnetExe run -c Release --project $tests -- --controle-version $edition $dll
    $conforme = ($LASTEXITCODE -eq 0)
    $controle | ForEach-Object { Write-Host $_ }

    if (-not $conforme) {
        if ($edition -eq 'Artistes' -and $Essai) {
            Write-Warning "Version artistes incomplète, posée quand même pour les essais (-Essai) : ne pas la donner."
        }
        else {
            $aide = if ($edition -eq 'Artistes') { ' Ajoutez les fichiers manquants dans Resources\Artistes (ou relancez avec -ImagesArtistes <dossier>), ou passez -Essai pour une DLL d''essai incomplète.' } else { '' }
            throw "La DLL de la version $edition n'est pas conforme (liste ci-dessus) : elle n'est pas livrée.$aide"
        }
    }

    # 5. Pose dans un dossier au nom de la version, avec le compte rendu du contrôle.
    $nom = "ProjetMogus-$numero-$edition" + $(if (-not $conforme) { '-INCOMPLET' } else { '' })
    $dossier = Join-Path $sortie $nom
    foreach ($ancien in Get-ChildItem $sortie -Directory -Filter "ProjetMogus-$numero-$edition*" -ErrorAction SilentlyContinue) {
        Remove-Item $ancien.FullName -Recurse -Force
    }
    New-Item -ItemType Directory -Force -Path $dossier | Out-Null
    Copy-Item $dll $dossier
    $empreinte = (Get-FileHash (Join-Path $dossier 'ProjetMogus.dll') -Algorithm SHA256).Hash
    $compteRendu = @(
        "ProjetMogus $numero, version des images : $edition" + $(if (-not $conforme) { ' (INCOMPLETE : essais seulement, ne pas la donner)' } else { '' })
        "Fabriquée le $(Get-Date -Format 'dd/MM/yyyy HH:mm') à partir de : $commit" + $(if ($modifies -gt 0) { " ($modifies fichier(s) modifié(s) non enregistrés dans Git)" } else { '' })
        "Empreinte SHA-256 de ProjetMogus.dll : $empreinte"
        ''
        'Reconnaître cette DLL : propriétés du fichier, onglet Détails, « Nom du produit » ;'
        'au journal BepInEx, la ligne « Version des images et des sons » ; sur la page d''accueil du jeu, à côté du nom du mod.'
        ''
        'Contrôle des ressources :'
    ) + $controle
    [IO.File]::WriteAllLines((Join-Path $dossier 'controle.txt'), [string[]]$compteRendu, $utf8Bom)
    $resultats += [pscustomobject]@{ Version = $edition; Conforme = $conforme; Dossier = $dossier; Empreinte = $empreinte }
}

Write-Host ''
foreach ($r in $resultats) {
    $couleur = if ($r.Conforme) { 'Green' } else { 'Yellow' }
    $etat = if ($r.Conforme) { 'conforme' } else { 'INCOMPLETE, essais seulement' }
    Write-Host "Version $($r.Version) ($etat) : $(Join-Path $r.Dossier 'ProjetMogus.dll')" -ForegroundColor $couleur
    Write-Host "  SHA-256 $($r.Empreinte)"
}
