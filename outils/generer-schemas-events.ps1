# Dessine le schéma du réseau d'évents de chaque carte dans docs\events-<carte>.svg.
#
# Les données viennent du journal du jeu (bloc « Évents sur la carte », écrit à l'ouverture
# de la carte quand le réglage « Évents sur la carte » est actif) : nom, position et sorties
# de chaque évent, dans l'ordre des identifiants du jeu. Les couleurs suivent celles du jeu :
# réseau 1 rouge, réseau 2 bleu, réseau 3 vert, réseau 4 jaune.
#
# Le schéma de The Skeld (docs\events-skeld.svg) a été dessiné à la main et n'est pas refait ici.
#
# Usage : powershell -ExecutionPolicy Bypass -File outils\generer-schemas-events.ps1

$ErrorActionPreference = 'Stop'
$racine = Split-Path -Parent $PSScriptRoot
$sortie = Join-Path $racine 'docs'
New-Item -ItemType Directory -Force $sortie | Out-Null

# Chaque évent : nom dans le jeu, x, y, salle. Chaque lien : évent A, évent B, nature
# (origine = lien du jeu, ajout = lien posé par le mod, retrait = lien du jeu supprimé par le mod).
$cartes = @(
    @{
        Fichier = 'events-mirahq.svg'
        Titre   = "MIRA HQ : réseau d'évents du jeu (relevé le 3 décembre 2026)"
        Events  = @(
            @('BalconyVent', 23.8, -1.9, 'Balcon'),
            @('YHallRightVent', 23.9, 7.2, 'Couloir en Y, branche droite'),
            @('ReactorVent', 0.5, 10.7, 'Réacteur'),
            @('LabVent', 11.6, 13.8, 'Laboratoire'),
            @('OfficeVent', 13.3, 20.1, 'Bureau'),
            @('AdminVent', 22.4, 17.2, 'Administration'),
            @('AgriVent', 17.9, 25.2, 'Serre'),
            @('MedVent', 15.4, -1.8, 'Infirmerie'),
            @('DeconVent', 6.8, 3.1, 'Décontamination'),
            @('LockerVent', 4.3, 0.5, 'Vestiaires'),
            @('LaunchVent', -6.2, 3.6, 'Aire de lancement')
        )
        Liens   = @(
            @('BalconyVent', 'MedVent', 'origine'), @('BalconyVent', 'YHallRightVent', 'origine'),
            @('YHallRightVent', 'AdminVent', 'origine'), @('ReactorVent', 'LabVent', 'origine'),
            @('ReactorVent', 'LaunchVent', 'origine'), @('ReactorVent', 'DeconVent', 'origine'),
            @('LabVent', 'OfficeVent', 'origine'), @('LabVent', 'DeconVent', 'origine'),
            @('OfficeVent', 'AgriVent', 'origine'), @('OfficeVent', 'AdminVent', 'origine'),
            @('AdminVent', 'AgriVent', 'origine'), @('MedVent', 'LockerVent', 'origine'),
            @('DeconVent', 'LockerVent', 'origine'), @('LockerVent', 'LaunchVent', 'origine')
        )
    },
    @{
        Fichier = 'events-polus.svg'
        Titre   = "Polus : « Réseau d'évents amélioré » (validé en jeu le 3 décembre 2026)"
        Events  = @(
            @('ElectricalVent', 1.9, -9.6, 'Électricité'),
            @('ElecFenceVent', 6.9, -14.4, 'Clôture électrique (ext.)'),
            @('LifeSuppVent', 3.5, -16.6, 'O2'),
            @('CommsVent', 12.3, -18.9, 'Communications'),
            @('OfficeVent', 16.4, -19.6, 'Bureau'),
            @('AdminVent', 20.1, -25.5, 'Administration'),
            @('BathroomVent', 33.0, -9.5, 'Toilettes'),
            @('SubBathroomVent', 30.9, -11.9, 'Sous les toilettes (ext.)'),
            @('StorageVent', 22.0, -12.2, 'Stockage'),
            @('ScienceBuildingVent', 23.7, -7.8, 'Laboratoire (ext.)'),
            @('ElectricBuildingVent', 9.6, -7.7, 'Bâtiment électrique (ext.)'),
            @('SouthVent', 18.9, -24.9, 'Sud (ext.)')
        )
        Liens   = @(
            @('ElectricalVent', 'LifeSuppVent', 'origine'), @('ElectricalVent', 'ElecFenceVent', 'origine'),
            @('ElecFenceVent', 'LifeSuppVent', 'origine'), @('CommsVent', 'StorageVent', 'origine'),
            @('CommsVent', 'OfficeVent', 'origine'), @('OfficeVent', 'StorageVent', 'origine'),
            @('AdminVent', 'SouthVent', 'origine'), @('AdminVent', 'SubBathroomVent', 'origine'),
            @('SubBathroomVent', 'BathroomVent', 'origine'),
            @('ElectricBuildingVent', 'ScienceBuildingVent', 'retrait'),
            @('ElectricalVent', 'ElectricBuildingVent', 'ajout'), @('StorageVent', 'ScienceBuildingVent', 'ajout')
        )
    },
    @{
        Fichier = 'events-airship.svg'
        Titre   = "The Airship : réseau d'évents du jeu (relevé le 3 décembre 2026)"
        Events  = @(
            @('VaultVent', -12.6, 8.5, 'Coffre'),
            @('CockpitVent', -22.1, -1.5, 'Cockpit'),
            @('EjectionVent', -15.7, -11.7, 'Éjection'),
            @('EngineVent', 0.2, -2.5, 'Salle des moteurs'),
            @('KitchenVent', -2.6, -9.3, 'Cuisine'),
            @('HallwayVent1', 7.0, -3.7, 'Couloir principal, bas'),
            @('HallwayVent2', 9.8, 3.2, 'Couloir principal, haut'),
            @('GaproomVent2', 12.7, 5.9, 'Salle du vide, droite'),
            @('GaproomVent1', 3.6, 6.9, 'Salle du vide, gauche'),
            @('ShowersVent', 24.0, -1.4, 'Douches'),
            @('RecordsVent', 23.3, 8.3, 'Archives'),
            @('StorageVent', 30.4, -3.6, 'Soute')
        )
        Liens   = @(
            @('VaultVent', 'CockpitVent', 'origine'), @('CockpitVent', 'EjectionVent', 'origine'),
            @('EngineVent', 'KitchenVent', 'origine'), @('EngineVent', 'HallwayVent1', 'origine'),
            @('KitchenVent', 'HallwayVent1', 'origine'), @('HallwayVent2', 'GaproomVent1', 'origine'),
            @('HallwayVent2', 'GaproomVent2', 'origine'), @('GaproomVent1', 'GaproomVent2', 'origine'),
            @('ShowersVent', 'RecordsVent', 'origine'), @('ShowersVent', 'StorageVent', 'origine'),
            @('RecordsVent', 'StorageVent', 'origine')
        )
    },
    @{
        Fichier = 'events-fungle.svg'
        Titre   = "The Fungle : réseau d'évents du jeu (relevé le 3 décembre 2026)"
        Events  = @(
            @('CommunicationsVent', 25.2, 11.0, 'Communications'),
            @('KitchenVent', -15.4, -9.8, 'Cuisine'),
            @('LookoutVent', 9.4, 0.6, 'Vigie'),
            @('StorageVent', 2.9, 0.9, 'Stockage'),
            @('NorthWestJungleVent', -2.5, -9.0, 'Jungle, nord-ouest'),
            @('NorthEastJungleVent', 22.7, -8.5, 'Jungle, nord-est'),
            @('SouthWestJungleVent', 1.3, -10.5, 'Jungle, sud-ouest'),
            @('SouthEastJungleVent', 15.2, -16.4, 'Jungle, sud-est'),
            @('RecRoomVent', -16.9, -2.6, 'Salle de loisirs'),
            @('MeetingRoomVent', -12.2, 8.1, 'Salle de réunion')
        )
        Liens   = @(
            @('CommunicationsVent', 'LookoutVent', 'origine'), @('CommunicationsVent', 'NorthEastJungleVent', 'origine'),
            @('LookoutVent', 'NorthEastJungleVent', 'origine'), @('KitchenVent', 'SouthWestJungleVent', 'origine'),
            @('SouthWestJungleVent', 'SouthEastJungleVent', 'origine'), @('StorageVent', 'MeetingRoomVent', 'origine'),
            @('StorageVent', 'NorthWestJungleVent', 'origine'), @('NorthWestJungleVent', 'RecRoomVent', 'origine'),
            @('RecRoomVent', 'MeetingRoomVent', 'origine')
        )
    }
)

# Couleurs des réseaux, dans l'ordre du jeu : fond, contour, texte.
$palette = @(
    @('rouge', '#FCEBEB', '#A32D2D', '#791F1F'),
    @('bleu', '#E6F1FB', '#185FA5', '#0C447C'),
    @('vert', '#EAF3DE', '#3B6D11', '#27500A'),
    @('jaune', '#FAEEDA', '#854F0B', '#633806'),
    @('orange', '#FAECE7', '#993C1D', '#712B13'),
    @('violet', '#EEEDFE', '#534AB7', '#3C3489')
)

function Format-Number([double]$valeur) {
    return $valeur.ToString('0.#', [System.Globalization.CultureInfo]::InvariantCulture)
}

foreach ($carte in $cartes) {
    $events = $carte.Events
    $nombre = $events.Count
    $rang = @{}
    for ($i = 0; $i -lt $nombre; $i++) { $rang[$events[$i][0]] = $i }

    # Réseaux : évents qui communiquent, liens retirés exclus ; numérotés par premier évent.
    $parent = 0..($nombre - 1)
    function Get-Root([int]$i) { while ($parent[$i] -ne $i) { $i = $parent[$i] }; return $i }
    foreach ($lien in $carte.Liens) {
        if ($lien[2] -eq 'retrait') { continue }
        $a = Get-Root $rang[$lien[0]]; $b = Get-Root $rang[$lien[1]]
        if ($a -ne $b) { $parent[[Math]::Max($a, $b)] = [Math]::Min($a, $b) }
    }
    $numero = @{}
    $reseau = @()
    for ($i = 0; $i -lt $nombre; $i++) {
        $r = Get-Root $i
        if (-not $numero.ContainsKey($r)) { $numero[$r] = $numero.Count }
        $reseau += $numero[$r]
    }

    # Position à l'écran : même disposition que sur la carte du jeu (y vers le haut).
    $xs = $events | ForEach-Object { [double]$_[1] }
    $ys = $events | ForEach-Object { [double]$_[2] }
    $minX = ($xs | Measure-Object -Minimum).Minimum; $maxX = ($xs | Measure-Object -Maximum).Maximum
    $minY = ($ys | Measure-Object -Minimum).Minimum; $maxY = ($ys | Measure-Object -Maximum).Maximum
    $echelle = [Math]::Min([Math]::Min(600 / ($maxX - $minX), 330 / ($maxY - $minY)), 16)
    $largeurCarte = ($maxX - $minX) * $echelle
    $hauteurCarte = ($maxY - $minY) * $echelle
    $gauche = (680 - $largeurCarte) / 2
    $haut = 56
    $px = @(); $py = @()
    for ($i = 0; $i -lt $nombre; $i++) {
        $px += $gauche + ($xs[$i] - $minX) * $echelle
        $py += $haut + ($maxY - $ys[$i]) * $echelle
    }

    # Deux évents trop proches sont écartés pour que leurs numéros restent lisibles.
    $ecartMin = 30
    for ($tour = 0; $tour -lt 30; $tour++) {
        for ($i = 0; $i -lt $nombre; $i++) {
            for ($j = $i + 1; $j -lt $nombre; $j++) {
                $dx = $px[$j] - $px[$i]; $dy = $py[$j] - $py[$i]
                $distance = [Math]::Sqrt($dx * $dx + $dy * $dy)
                if ($distance -ge $ecartMin) { continue }
                if ($distance -lt 0.01) { $dx = 1; $dy = 0; $distance = 1 }
                $pousse = ($ecartMin - $distance) / 2
                $px[$i] -= $dx / $distance * $pousse; $py[$i] -= $dy / $distance * $pousse
                $px[$j] += $dx / $distance * $pousse; $py[$j] += $dy / $distance * $pousse
            }
        }
    }

    $lignes = New-Object System.Collections.Generic.List[string]
    $basCarte = $haut + $hauteurCarte + 30
    $rangees = [Math]::Ceiling($nombre / 2)
    $natures = @($carte.Liens | ForEach-Object { $_[2] } | Select-Object -Unique)
    $hauteur = [int]($basCarte + $rangees * 18 + 44)

    $lignes.Add("<svg xmlns=`"http://www.w3.org/2000/svg`" width=`"680`" height=`"$hauteur`" viewBox=`"0 0 680 $hauteur`" font-family=`"Segoe UI, Arial, sans-serif`">")
    $lignes.Add("  <title>$($carte.Titre)</title>")
    $lignes.Add("  <rect width=`"680`" height=`"$hauteur`" fill=`"#ffffff`"/>")
    $lignes.Add("  <text x=`"20`" y=`"24`" font-size=`"14`" font-weight=`"600`" fill=`"#2c2c2a`">$($carte.Titre)</text>")

    # Liens, des plus discrets aux plus marqués.
    foreach ($nature in @('retrait', 'origine', 'ajout')) {
        foreach ($lien in $carte.Liens) {
            if ($lien[2] -ne $nature) { continue }
            $a = $rang[$lien[0]]; $b = $rang[$lien[1]]
            $style = switch ($nature) {
                'origine' { 'stroke="#888780" stroke-width="1.5"' }
                'ajout' { 'stroke="#7F77DD" stroke-width="3"' }
                'retrait' { 'stroke="#E24B4A" stroke-width="1.5" stroke-dasharray="5 4"' }
            }
            $lignes.Add("  <line x1=`"$(Format-Number $px[$a])`" y1=`"$(Format-Number $py[$a])`" x2=`"$(Format-Number $px[$b])`" y2=`"$(Format-Number $py[$b])`" $style fill=`"none`"/>")
        }
    }

    # Évents numérotés, couleur du réseau.
    for ($i = 0; $i -lt $nombre; $i++) {
        $couleur = $palette[$reseau[$i] % $palette.Count]
        $lignes.Add("  <circle cx=`"$(Format-Number $px[$i])`" cy=`"$(Format-Number $py[$i])`" r=`"13`" fill=`"$($couleur[1])`" stroke=`"$($couleur[2])`" stroke-width=`"1.5`"/>")
        $lignes.Add("  <text x=`"$(Format-Number $px[$i])`" y=`"$(Format-Number $py[$i])`" font-size=`"14`" font-weight=`"600`" fill=`"$($couleur[3])`" text-anchor=`"middle`" dominant-baseline=`"central`">$($i + 1)</text>")
    }

    # Légende : numéro, nom dans le jeu, salle ; sur deux colonnes.
    for ($i = 0; $i -lt $nombre; $i++) {
        $colonne = [Math]::Floor($i / $rangees)
        $x = 20 + $colonne * 335
        $y = $basCarte + ($i % $rangees) * 18
        $couleur = $palette[$reseau[$i] % $palette.Count]
        $lignes.Add("  <text x=`"$x`" y=`"$y`" font-size=`"12`" fill=`"#444441`"><tspan font-weight=`"600`" fill=`"$($couleur[3])`">$($i + 1)</tspan>  $($events[$i][0]) : $($events[$i][3])</text>")
    }

    # Légende des liens, seulement pour les natures présentes.
    $y = $basCarte + $rangees * 18 + 14
    $x = 30
    foreach ($nature in @('origine', 'ajout', 'retrait')) {
        if ($natures -notcontains $nature) { continue }
        $style = switch ($nature) {
            'origine' { 'stroke="#888780" stroke-width="1.5"' }
            'ajout' { 'stroke="#7F77DD" stroke-width="3"' }
            'retrait' { 'stroke="#E24B4A" stroke-width="1.5" stroke-dasharray="5 4"' }
        }
        $texte = switch ($nature) {
            'origine' { "Lien d'origine" }
            'ajout' { 'Lien ajouté par le mod' }
            'retrait' { 'Lien retiré par le mod' }
        }
        $lignes.Add("  <line x1=`"$x`" y1=`"$($y - 4)`" x2=`"$($x + 30)`" y2=`"$($y - 4)`" $style fill=`"none`"/>")
        $lignes.Add("  <text x=`"$($x + 38)`" y=`"$y`" font-size=`"12`" fill=`"#444441`">$texte</text>")
        $x += 200
    }

    $lignes.Add('</svg>')
    $chemin = Join-Path $sortie $carte.Fichier
    [System.IO.File]::WriteAllLines($chemin, $lignes, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "$($carte.Fichier) : $nombre évents, $($numero.Count) réseaux, $($carte.Liens.Count) liens."
}
