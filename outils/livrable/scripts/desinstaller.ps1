# Retire ProjetMogus : supprime la copie moddée du jeu et ses raccourcis. Le jeu Steam n'est pas touché.
param([string]$Racine, [switch]$SansRaccourci)

. "$PSScriptRoot\commun.ps1"

if (-not $Racine) { $Racine = $RacineMod }
$copie = Join-Path $Racine 'Among Us'

Write-Titre 'Désinstallation de ProjetMogus'

if (-not (Test-Path (Join-Path $Racine $FichierInstallation))) {
    Stop-AvecErreur "ProjetMogus n'est pas installé (« $Racine\$FichierInstallation » absent) : rien n'a été touché."
}

Wait-CopieFermee $copie

Write-Attention "La copie moddée ($Racine) et ses journaux vont être supprimés."
Write-Attention 'Si vous ne les avez pas encore envoyés, répondez N et lancez d''abord « Envoyer-journaux.bat ».'
$reponse = Read-Host '  Continuer la désinstallation ? (O/N)'
if ($reponse -notmatch '^[oOyY]') { Write-Info 'Désinstallation annulée.'; exit 0 }

if (-not $SansRaccourci) {
    foreach ($chemin in Get-CheminsRaccourcis) { if (Test-Path $chemin) { Remove-Item $chemin -Force } }
}
Remove-Item $Racine -Recurse -Force
Write-Ok 'Copie moddée et raccourcis supprimés.'
# Les presets créés par le testeur restent ; seuls ceux du livrable partent.
if (-not $SansRaccourci) {
    $dossierPresets = Join-Path $env:USERPROFILE 'AppData\LocalLow\Innersloth\Among Us\mira_presets\fr.projetmogus.mod'
    foreach ($p in 'Essais-solo.cfg', 'Essais-groupe.cfg') {
        $chemin = Join-Path $dossierPresets $p
        if (Test-Path $chemin) { Remove-Item $chemin -Force }
    }
}

Write-Titre 'Terminé'
Write-Info 'Le jeu Steam n''a jamais été modifié : il marche comme avant.'
