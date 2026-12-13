# Image de l'ame du Medium, dessin "Mogus a aureole" (choisi par l'utilisateur le 13 decembre 2026).
# Dessin maison (aucun fichier du jeu), rendu par Edge sans fenetre.
#   powershell -ExecutionPolicy Bypass -File .\docs\propositions\ame-medium.ps1            (planche seule)
#   powershell -ExecutionPolicy Bypass -File .\docs\propositions\ame-medium.ps1 -Installer (ecrit aussi Resources\Ame.png)
# Sorties : docs\propositions\ame-medium.png (l'image, 160 x 232) et ame-medium-planche.png (apercu).
# Mesures reprises dans MediumRules : corps de la ligne 49,6 a 225,6 (176 lignes), milieu de l'image a 116.
# (Script en ASCII pur.)
param([switch]$Installer)

$ErrorActionPreference = 'Stop'
$racine = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$temp = Join-Path $env:TEMP 'ProjetMogus-ame'
New-Item -ItemType Directory -Force -Path $temp | Out-Null

# Volume, a la facon des personnages du jeu (demande de l'utilisateur le 13 decembre 2026 : "un peu plus
# de profondeur") : corps en deux tons avec une ombre courbe en bas, reflet sur le dome, visiere en deux
# tons avec son reflet, sac a dos ombre en bas ; aureole dont le bord proche est plus clair.
$jambes = 'M24 44a30 36 0 0 1 60 0v62a8 8 0 0 1-8 8h-10a6 6 0 0 1-6-6v-8h-12v8a6 6 0 0 1-6 6h-10a8 8 0 0 1-8-8z'
# Ame : pas de pieds, un drap qui flotte, bas ondule (demande de l'utilisateur le 13 decembre 2026).
$drap = 'M24 44a30 36 0 0 1 60 0v58q-5 12-10 0q-5-12-10 0q-5 12-10 0q-5-12-10 0q-5 12-10 0q-5-12-10 0z'
$corps = '<defs><clipPath id="cb{ID}"><path d="{FORME}"/></clipPath>' +
    '<clipPath id="cv{ID}"><ellipse cx="64" cy="44" rx="22" ry="14"/></clipPath>' +
    '<clipPath id="cp{ID}"><rect x="6" y="42" width="26" height="46" rx="10"/></clipPath></defs>' +
    '<rect x="6" y="42" width="26" height="46" rx="10" fill="{C2}"/>' +
    '<rect clip-path="url(#cp{ID})" x="4" y="66" width="30" height="26" fill="{C3}"/>' +
    '<rect x="6" y="42" width="26" height="46" rx="10" fill="none" stroke="{OL}" stroke-width="4"/>' +
    '<path d="{FORME}" fill="{C1}"/>' +
    '<path clip-path="url(#cb{ID})" d="M20 56q4 36 34 40q18 2 34-12v40h-68z" fill="{C2}"/>' +
    '<path clip-path="url(#cb{ID})" d="M33 38q3-17 18-23" fill="none" stroke="#fff" stroke-opacity="{RD}" stroke-width="5" stroke-linecap="round"/>' +
    '<path d="{FORME}" fill="none" stroke="{OL}" stroke-width="4" stroke-linejoin="round"/>' +
    '<ellipse cx="64" cy="44" rx="22" ry="14" fill="{VS}"/>' +
    '<ellipse clip-path="url(#cv{ID})" cx="69" cy="40" rx="19" ry="10" fill="{VI}"/>' +
    '<ellipse cx="72" cy="38" rx="8" ry="3.5" fill="#fff" fill-opacity="{RE}"/>' +
    '<ellipse cx="64" cy="44" rx="22" ry="14" fill="none" stroke="{OL}" stroke-width="4"/>'

function Get-Corps([string]$forme, [string]$c1, [string]$c2, [string]$c3, [string]$ol, [string]$vi, [string]$vs, [string]$re, [string]$rd) {
    $corps.Replace('{FORME}', $forme).Replace('{C1}', $c1).Replace('{C2}', $c2).Replace('{C3}', $c3).Replace('{OL}', $ol).Replace('{VI}', $vi).Replace('{VS}', $vs).Replace('{RE}', $re).Replace('{RD}', $rd)
}

# Le bas du corps s'efface un peu (jusqu'a 65 %) : un fantome, pas un joueur pale.
$ame = '<svg xmlns="http://www.w3.org/2000/svg" width="160" height="232" viewBox="0 0 160 232">' +
    '<defs><linearGradient id="fg{ID}" x1="0" y1="0" x2="0" y2="1"><stop offset=".62" stop-color="#fff"/><stop offset="1" stop-color="#a6a6a6"/></linearGradient>' +
    '<mask id="fm{ID}" maskUnits="userSpaceOnUse" x="0" y="0" width="160" height="232"><rect width="160" height="232" fill="url(#fg{ID})"/></mask></defs>' +
    '<g transform="translate(160,0) scale(-1,1)">' +
    '<ellipse cx="94.4" cy="24" rx="38" ry="10" fill="none" stroke="#d6a827" stroke-width="7"/>' +
    '<path d="M56.4 24a38 10 0 0 0 76 0" fill="none" stroke="#f8dc6a" stroke-width="7"/>' +
    '<path d="M65.3 30.4A38 10 0 0 0 87.8 33.85" fill="none" stroke="#fff7cf" stroke-width="2.5" stroke-linecap="round"/>' +
    '<g mask="url(#fm{ID})"><g transform="translate(8,40) scale(1.6)">' +
    (Get-Corps $drap '#e8efff' '#a9bbe8' '#8497cc' '#4c5f93' '#f6fcff' '#bcd3f0' '1' '.7') + '</g></g></g></svg>'
$joueur = '<svg xmlns="http://www.w3.org/2000/svg" width="126" height="156" viewBox="0 3 100 124">' +
    (Get-Corps $jambes '#c51111' '#7a0838' '#5a062a' '#161616' '#9fd6ea' '#4a7f96' '.75' '0') + '</svg>'

function Get-Dessin([string]$svg, [string]$id) { $svg.Replace('{ID}', $id) }
Set-Content "$temp\ame.html" -Encoding ascii -Value "<body style='margin:0;background:transparent'>$(Get-Dessin $ame 'a')</body>"

# Apercu : l'ame a sa taille en jeu (corps = moitie d'un personnage, opacite 0,8) a cote d'un personnage,
# le tout grossi deux fois, sur un sol sombre puis clair ; a droite, l'image telle quelle.
$petite = $ame.Replace('<svg xmlns="http://www.w3.org/2000/svg" width="160" height="232"', '<svg xmlns="http://www.w3.org/2000/svg" width="71" height="103" style="opacity:.8"')
function Get-Case([string]$id) { "<div style='display:flex;align-items:flex-end;gap:18px;padding:26px 16px 22px'>$(Get-Dessin $joueur "j$id")$(Get-Dessin $petite "p$id")</div>" }
Set-Content "$temp\planche.html" -Encoding ascii -Value @"
<body style='margin:0;width:760px;height:260px;display:flex;font:13px Arial;color:#fff'>
<div style='background:#2c3f66;width:250px;display:flex;align-items:flex-end'>$(Get-Case '1')</div>
<div style='background:#9aa0a8;width:250px;display:flex;align-items:flex-end'>$(Get-Case '2')</div>
<div style='background:#1c2333;width:260px;display:flex;align-items:center;justify-content:center'>$(Get-Dessin $ame 'g')</div>
</body>
"@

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

Save-Page 'ame.html' "$temp\ame-page.png" '600,400' @('--default-background-color=00000000')
Save-Page 'planche.html' "$temp\planche.png" '760,260' @()

Add-Type -AssemblyName System.Drawing
$page = New-Object Drawing.Bitmap "$temp\ame-page.png"
$zone = New-Object Drawing.Rectangle 0, 0, 160, 232
$image = $page.Clone($zone, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
$page.Dispose()

# Controle des mesures ecrites dans MediumRules : premiere et derniere ligne opaque du corps (sous l'aureole).
$haut = -1; $bas = -1
for ($y = 42; $y -lt 232; $y++) {
    for ($x = 0; $x -lt 160; $x++) {
        if ($image.GetPixel($x, $y).A -gt 40) { if ($haut -lt 0) { $haut = $y }; $bas = $y; break }
    }
}
"Corps : lignes $haut a $bas ($($bas - $haut + 1) lignes) ; milieu du corps a $(($haut + $bas + 1) / 2), milieu de l'image a 116."

$sortie = Join-Path $PSScriptRoot 'ame-medium.png'
$image.Save($sortie, [Drawing.Imaging.ImageFormat]::Png)
Copy-Item "$temp\planche.png" (Join-Path $PSScriptRoot 'ame-medium-planche.png') -Force
"Ecrit : docs\propositions\ame-medium.png et ame-medium-planche.png"
if ($Installer) {
    $image.Save((Join-Path $racine 'Resources\Ame.png'), [Drawing.Imaging.ImageFormat]::Png)
    'Ecrit : Resources\Ame.png'
}
$image.Dispose()
