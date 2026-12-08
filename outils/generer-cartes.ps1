# Regenere les classes de reglages des cartes a partir de SkeldSettings.cs.
# MiraAPI n'enregistre pas les options heritees : chaque carte doit redeclarer les siennes,
# on les derive donc d'un seul fichier ecrit a la main.
#   powershell -ExecutionPolicy Bypass -File .\outils\generer-cartes.ps1
# (Script en ASCII pur : PowerShell 5.1 lit mal les accents d'un script UTF-8 sans BOM.)
$ErrorActionPreference = 'Stop'

$dossier = Join-Path $PSScriptRoot '..\Features\Maps\Settings'
$utf8 = New-Object System.Text.UTF8Encoding($false)
$modele = [System.IO.File]::ReadAllText((Join-Path $dossier 'SkeldSettings.cs'), $utf8)

$cartes = @(
    @{ Classe = 'MiraSettings';    Nom = 'MIRA HQ';     Enum = 'MiraHQ';  Priorite = 11 },
    @{ Classe = 'PolusSettings';   Nom = 'Polus';       Enum = 'Polus';   Priorite = 12 },
    @{ Classe = 'AirshipSettings'; Nom = 'The Airship'; Enum = 'Airship'; Priorite = 13 },
    @{ Classe = 'FungleSettings';  Nom = 'The Fungle';  Enum = 'Fungle';  Priorite = 14 }
)

foreach ($carte in $cartes) {
    $texte = $modele.
        Replace('MapNames.Skeld;', "MapNames.$($carte.Enum);").
        Replace('class SkeldSettings', "class $($carte.Classe)").
        Replace('GroupPriority => 10;', "GroupPriority => $($carte.Priorite);").
        Replace('ProjetMogus.Map.Skeld', "ProjetMogus.Map.$($carte.Enum)").
        Replace('The Skeld', $carte.Nom)

    if ($texte.Contains('Skeld')) { throw "Remplacement incomplet pour $($carte.Classe)." }

    $entete = "// Fichier genere par outils/generer-cartes.ps1 a partir de SkeldSettings.cs : ne pas modifier a la main.`n"
    [System.IO.File]::WriteAllText((Join-Path $dossier "$($carte.Classe).cs"), $entete + $texte, $utf8)
    "genere : $($carte.Classe).cs"
}
