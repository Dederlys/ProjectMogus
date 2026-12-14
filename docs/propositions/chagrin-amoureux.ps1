# Images de l'animation de chagrin des Amoureux (demande de l'utilisateur le 13 decembre 2026) :
# une larme, la bulle, le coeur entier et ses deux moities. Dessins maison (aucun fichier du jeu),
# au trait noir epais et en deux tons, a la maniere des animations de meurtre du jeu (reprise du 14 decembre 2026 ;
# avant : style des icones du mod, contour bleu nuit fin),
# rendus par Edge sans fenetre.
#   powershell -ExecutionPolicy Bypass -File .\docs\propositions\chagrin-amoureux.ps1            (planche seule)
#   powershell -ExecutionPolicy Bypass -File .\docs\propositions\chagrin-amoureux.ps1 -Installer (ecrit aussi Resources\Chagrin*.png)
# Sorties : docs\propositions\chagrin-*.png et chagrin-planche.png (apercu).
# Mesures reprises dans GriefOverlay : coeur de 134 x 126 (dessine a 80 % dans la bulle), pointe du bas a 55 points sous le centre ;
# bulle de 244 x 216, milieu du corps de la bulle a 26 points au-dessus du centre.
# (Script en ASCII pur.)
param([switch]$Installer)

$ErrorActionPreference = 'Stop'
$racine = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$temp = Join-Path $env:TEMP 'ProjetMogus-chagrin'
New-Item -ItemType Directory -Force -Path $temp | Out-Null

$contour = '#0b0b0b'

# Larme, 32 x 44.
$larme = '<svg xmlns="http://www.w3.org/2000/svg" width="32" height="44" viewBox="0 0 32 44">' +
    '<defs><clipPath id="lc{ID}"><path d="M16 3C21 14 28 20 28 28a12 12 0 0 1-24 0C4 20 11 14 16 3z"/></clipPath></defs>' +
    '<path d="M16 3C21 14 28 20 28 28a12 12 0 0 1-24 0C4 20 11 14 16 3z" fill="#8fd6ff"/>' +
    '<path clip-path="url(#lc{ID})" d="M2 30q14 10 28-4v20h-28z" fill="#55b4ee"/>' +
    '<path d="M10 27q0 6 5 8" fill="none" stroke="#e4f5ff" stroke-width="3" stroke-linecap="round"/>' +
    "<path d=`"M16 3C21 14 28 20 28 28a12 12 0 0 1-24 0C4 20 11 14 16 3z`" fill=`"none`" stroke=`"$contour`" stroke-width=`"4`" stroke-linejoin=`"round`"/></svg>"

# Bulle, 244 x 216 : queue en bas a gauche, vers le personnage.
$formeBulle = 'M-46 -44h92a12 12 0 0 1 12 12v52a12 12 0 0 1-12 12h-62l-34 26l10-26h-6a12 12 0 0 1-12-12v-52a12 12 0 0 1 12-12z'
$bulle = '<svg xmlns="http://www.w3.org/2000/svg" width="244" height="216" viewBox="0 0 244 216">' +
    "<defs><clipPath id=`"bc{ID}`"><path d=`"$formeBulle`"/></clipPath></defs>" +
    '<g transform="translate(122,94) scale(1.94)">' +
    "<path d=`"$formeBulle`" fill=`"#ffffff`"/>" +
    "<path clip-path=`"url(#bc{ID})`" d=`"M-60 14q60 16 120-4v50h-120z`" fill=`"#dfe6f3`"/>" +
    "<path d=`"$formeBulle`" fill=`"none`" stroke=`"$contour`" stroke-width=`"5.5`" stroke-linejoin=`"round`"/></g></svg>"

# Coeur, 134 x 126 : entier, puis ses deux moities sur la meme toile (elles se superposent pour le coeur fele).
$formeCoeur = 'M24 42C6 28 0 18 0 11a12 12 0 0 1 24-4a12 12 0 0 1 24 4C48 18 42 28 24 42z'
$felure = '24,-6 20,12 28,20 21,28 24,48'
$dessinCoeur = "<path d=`"$formeCoeur`" fill=`"#e839b9`"/>" +
    "<path clip-path=`"url(#hc{ID})`" d=`"M-4 20q26 20 56-6v34h-56z`" fill=`"#a8207f`"/>" +
    '<path d="M7 13q0-6 6-8" fill="none" stroke="#f9b5e6" stroke-width="3.5" stroke-linecap="round"/>' +
    "<path d=`"$formeCoeur`" fill=`"none`" stroke=`"$contour`" stroke-width=`"4.6`" stroke-linejoin=`"round`"/>"
function Get-Coeur([string]$decoupe) {
    $debut = '<svg xmlns="http://www.w3.org/2000/svg" width="134" height="126" viewBox="0 0 134 126">' +
        "<defs><clipPath id=`"hc{ID}`"><path d=`"$formeCoeur`"/></clipPath>" +
        "<clipPath id=`"hg{ID}`"><polygon points=`"-6,-6 $felure -6,48`"/></clipPath>" +
        "<clipPath id=`"hd{ID}`"><polygon points=`"54,-6 $felure 54,48`"/></clipPath></defs>" +
        '<g transform="translate(9.4,17.2) scale(2.4)">'
    if (-not $decoupe) { return $debut + $dessinCoeur + '</g></svg>' }
    # Moitie : le coeur coupe le long de la felure, bordee du meme contour.
    $debut + "<g clip-path=`"url(#$decoupe{ID})`">$dessinCoeur" +
        "<polyline clip-path=`"url(#hc{ID})`" points=`"$felure`" fill=`"none`" stroke=`"$contour`" stroke-width=`"4.6`" stroke-linejoin=`"round`"/></g></g></svg>"
}
$coeur = Get-Coeur ''
$gauche = Get-Coeur 'hg'
$droite = Get-Coeur 'hd'

function Get-Dessin([string]$svg, [string]$id) { $svg.Replace('{ID}', $id) }
function Get-Place([string]$svg, [string]$id, [int]$x, [int]$y, [string]$plus, [string]$interne) {
    "<div style='position:absolute;left:${x}px;top:${y}px;line-height:0;$plus'><div style='$interne'>$(Get-Dessin $svg $id)</div></div>"
}

# Page des images : chacune a une place connue, sur fond transparent.
Set-Content "$temp\images.html" -Encoding ascii -Value ("<body style='margin:0;background:transparent'>" +
    (Get-Place $larme 'a' 0 0 '') + (Get-Place $bulle 'b' 40 0 '') + (Get-Place $coeur 'c' 300 0 '') +
    (Get-Place $gauche 'd' 444 0 '') + (Get-Place $droite 'e' 588 0 '') + '</body>')

# Apercu, sur une bande aux teintes de celle du jeu (rose pale, bords rouges) : la larme grossie, puis la bulle
# avec le coeur entier, fele (moities jointes) et brise (moities ecartees et penchees).
function Get-Bulle([string]$id, [int]$x, [string]$contenu) {
    (Get-Place $bulle "p$id" $x 22 '') + $contenu
}
$cx = 55; $cy = 41; $petit = 'transform:scale(.8);transform-origin:67px 63px'
$planche = "<body style='margin:0;width:900px;height:270px;background:#14121c;position:relative;overflow:hidden;font:13px Arial;color:#fff'>" +
    "<div style='position:absolute;left:-20px;top:28px;width:940px;height:190px;background:#f2b8c0;border-top:14px solid #b3141b;border-bottom:14px solid #b3141b'></div>" +
    (Get-Place $larme 'p0' 30 70 'transform:scale(2);transform-origin:0 0') +
    (Get-Place $larme 'p9' 110 150 '') +
    (Get-Bulle '1' 170 (Get-Place $coeur 'p2' (170 + $cx) (22 + $cy - 22) '' $petit)) +
    (Get-Bulle '3' 420 ((Get-Place $gauche 'p4' (420 + $cx) (22 + $cy - 22) '' $petit) + (Get-Place $droite 'p5' (420 + $cx) (22 + $cy - 22) '' $petit))) +
    (Get-Bulle '6' 660 ((Get-Place $gauche 'p7' (660 + $cx - 13) (22 + $cy - 14) 'transform:rotate(-14deg);transform-origin:67px 107px' $petit) +
        (Get-Place $droite 'p8' (660 + $cx + 13) (22 + $cy - 14) 'transform:rotate(14deg);transform-origin:67px 107px' $petit))) +
    '</body>'
Set-Content "$temp\planche.html" -Encoding ascii -Value $planche

$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe" |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Edge introuvable.' }

function Save-Page([string]$page, [string]$image, [string]$taille, [string[]]$plus) {
    Remove-Item $image -ErrorAction SilentlyContinue
    Start-Process $edge -Wait -WindowStyle Hidden -ArgumentList (@('--headless=new', '--disable-gpu', '--hide-scrollbars',
        '--force-device-scale-factor=1', "--user-data-dir=`"$temp\edge`"", "--window-size=$taille", "--screenshot=`"$image`"") +
        $plus + "file:///$($temp -replace '\\', '/')/$page")
    if (-not (Test-Path $image)) { throw "Capture manquante : $image" }
}

Save-Page 'images.html' "$temp\images.png" '800,300' @('--default-background-color=00000000')
Save-Page 'planche.html' "$temp\planche.png" '900,270' @()

Add-Type -AssemblyName System.Drawing
$page = New-Object Drawing.Bitmap "$temp\images.png"
$decoupes = @(
    @{ Nom = 'Larme'; X = 0; L = 32; H = 44 },
    @{ Nom = 'Bulle'; X = 40; L = 244; H = 216 },
    @{ Nom = 'Coeur'; X = 300; L = 134; H = 126 },
    @{ Nom = 'CoeurGauche'; X = 444; L = 134; H = 126 },
    @{ Nom = 'CoeurDroit'; X = 588; L = 134; H = 126 })
foreach ($d in $decoupes) {
    $zone = New-Object Drawing.Rectangle $d.X, 0, $d.L, $d.H
    $image = $page.Clone($zone, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    # Controle : rien ne doit toucher le bord de la toile (dessin coupe).
    $bord = 0
    for ($x = 0; $x -lt $d.L; $x++) { if ($image.GetPixel($x, 0).A -gt 20 -or $image.GetPixel($x, $d.H - 1).A -gt 20) { $bord++ } }
    for ($y = 0; $y -lt $d.H; $y++) { if ($image.GetPixel(0, $y).A -gt 20 -or $image.GetPixel($d.L - 1, $y).A -gt 20) { $bord++ } }
    $image.Save((Join-Path $PSScriptRoot "chagrin-$($d.Nom.ToLower()).png"), [Drawing.Imaging.ImageFormat]::Png)
    if ($Installer) { $image.Save((Join-Path $racine "Resources\Chagrin$($d.Nom).png"), [Drawing.Imaging.ImageFormat]::Png) }
    "$($d.Nom) : $($d.L) x $($d.H), points opaques sur le bord : $bord"
    $image.Dispose()
}
$page.Dispose()
Copy-Item "$temp\planche.png" (Join-Path $PSScriptRoot 'chagrin-planche.png') -Force
'Ecrit : docs\propositions\chagrin-*.png et chagrin-planche.png'
if ($Installer) { 'Ecrit : Resources\Chagrin*.png' }
