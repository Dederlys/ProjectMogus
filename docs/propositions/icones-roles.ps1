# Planche de proposition : une icone par role pour le menu des roles (8 decembre 2026).
# Images existantes de Resources\ quand elles conviennent, dessins SVG sinon.
#   powershell -ExecutionPolicy Bypass -File .\docs\propositions\icones-roles.ps1
# (Script en ASCII pur : les accents sont ecrits en entites HTML.)
$ErrorActionPreference = 'Stop'
$racine = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$temp = Join-Path $env:TEMP 'ProjetMogus-icones'
New-Item -ItemType Directory -Force -Path $temp | Out-Null

$o = 'stroke="#16202c" stroke-width="6" stroke-linejoin="round" stroke-linecap="round"'
$cible = '<circle cx="56" cy="56" r="35" fill="none" stroke="#16202c" stroke-width="17"/><path d="M56 6V28M56 84V106M6 56H28M84 56H106" stroke="#16202c" stroke-width="17" stroke-linecap="round"/><circle cx="56" cy="56" r="35" fill="#16202c" fill-opacity=".55" stroke="COULEUR" stroke-width="8"/><path d="M56 7V27M56 85V105M7 56H27M85 56H105" stroke="COULEUR" stroke-width="8" stroke-linecap="round"/><path d="M45 47a11.500 11.500 0 1 1 16 10.500q-5 2.500-5 8" fill="none" stroke="#fff" stroke-width="7" stroke-linecap="round"/><circle cx="56" cy="77" r="4.500" fill="#fff"/>'

$svg = @{
    Etoile  = "<path d='M56 8 L69 38 L102 41 L77 63 L85 96 L56 78 L27 96 L35 63 L10 41 L43 38Z' fill='#f8cd46' $o/><g fill='#f8cd46' $o><circle cx='56' cy='9' r='6'/><circle cx='102' cy='41' r='6'/><circle cx='85' cy='97' r='6'/><circle cx='27' cy='97' r='6'/><circle cx='10' cy='41' r='6'/></g><circle cx='56' cy='56' r='14' fill='#fbe28c' stroke='#a87912' stroke-width='4'/>"
    Urne    = "<path d='M36 10H76V58H36Z' fill='#fff' $o/><path d='M46 30l8 8 14-16' fill='none' stroke='#2f9e77' stroke-width='7' stroke-linecap='round' stroke-linejoin='round'/><path d='M14 52H98V102H14Z' fill='#2f7d69' $o/><path d='M8 46H104V60H8Z' fill='#49a58d' $o/><path d='M32 53H80' stroke='#16202c' stroke-width='6' stroke-linecap='round'/><text x='56' y='93' font-family='Arial' font-weight='900' font-size='29' fill='#fff' text-anchor='middle'>&#215;2</text>"
    Loupe   = "<path d='M72 72L98 98' stroke='#16202c' stroke-width='22' stroke-linecap='round'/><path d='M74 74L97 97' stroke='#2d6aa5' stroke-width='11' stroke-linecap='round'/><circle cx='46' cy='46' r='34' fill='#d6ecfa' $o/><circle cx='46' cy='46' r='30' fill='none' stroke='#9fb4c4' stroke-width='5'/><g fill='#2d5f8f'><ellipse cx='38' cy='38' rx='6.500' ry='11'/><ellipse cx='38' cy='56' rx='5' ry='4.500'/><ellipse cx='55' cy='43' rx='6.500' ry='11'/><ellipse cx='55' cy='61' rx='5' ry='4.500'/></g>"
    Lampe   = "<path d='M50 44L98 6L108 60L62 62Z' fill='#ffe98a' fill-opacity='.85'/><g transform='rotate(-32 46 64)'><path d='M4 54H44V78H4Z' fill='#55616c' $o/><path d='M42 54L60 42V90L42 78Z' fill='#eee5be' $o/><path d='M18 60H30' stroke='#f2c53d' stroke-width='7' stroke-linecap='round'/></g>"
    Bonnet  = "<path d='M24 78C18 50 14 40 6 44C10 18 36 16 46 42C48 24 52 14 56 8C60 14 64 24 66 42C76 16 102 18 106 44C98 40 94 50 88 78Z' fill='#ec62a5' $o/><path d='M46 42C42 54 42 66 44 78H68C70 66 70 54 66 42C64 24 60 14 56 8C52 14 48 24 46 42Z' fill='#7b4bc4' $o/><path d='M20 76H92V94H20Z' fill='#f8cd46' $o/><g fill='#f8cd46' $o><circle cx='7' cy='47' r='7'/><circle cx='56' cy='10' r='7'/><circle cx='105' cy='47' r='7'/></g>"
    Avis    = "<path d='M18 8H94V104H18Z' fill='#e9cf9b' $o/><path d='M28 20H84' stroke='#7a2d1c' stroke-width='9'/><path d='M40 70V48a16 16 0 0 1 32 0V70H61V62H51V70Z' fill='#c4261d' stroke='#16202c' stroke-width='5' stroke-linejoin='round'/><rect x='54' y='42' width='21' height='12' rx='6' fill='#a9d8ee' stroke='#16202c' stroke-width='4'/><text x='56' y='96' font-family='Arial' font-weight='900' font-size='23' fill='#7a2d1c' text-anchor='middle'>&#36;&#36;&#36;</text>"
    Cercueil = "<path d='M38 6H74L94 36L78 106H34L18 36Z' fill='#7a4a2b' $o/><path d='M42 16H70L83 37L70 96H42L29 37Z' fill='#9a6238' stroke='#5a331b' stroke-width='3'/><path d='M56 28V72M43 43H69' stroke='#f0d9a8' stroke-width='8' stroke-linecap='round'/>"
    DevinGentil = $cible.Replace('COULEUR', '#ffe81a')
    DevinMal    = $cible.Replace('COULEUR', '#ff3030')
    Hamecon = "<path d='M62 20V72a20 20 0 0 1-40 0V60' fill='none' stroke='#16202c' stroke-width='19' stroke-linecap='round' stroke-linejoin='round'/><path d='M14 66L22 46L36 62Z' fill='#cfd8e0' $o/><path d='M62 20V72a20 20 0 0 1-40 0V60' fill='none' stroke='#cfd8e0' stroke-width='8' stroke-linecap='round'/><circle cx='62' cy='14' r='8' fill='none' stroke='#16202c' stroke-width='12'/><circle cx='62' cy='14' r='8' fill='none' stroke='#cfd8e0' stroke-width='5'/><path d='M62 62C74 50 88 60 84 74C81 86 98 84 98 98' fill='none' stroke='#16202c' stroke-width='19' stroke-linecap='round'/><path d='M62 62C74 50 88 60 84 74C81 86 98 84 98 98' fill='none' stroke='#ee8fa0' stroke-width='9' stroke-linecap='round'/>"
    Goutte  = "<path d='M56 6C74 36 90 52 90 72a34 34 0 0 1-68 0C22 52 38 36 56 6Z' fill='#c81e1e' $o/><path d='M38 70a18 18 0 0 0 14 18' fill='none' stroke='#ff9a9a' stroke-width='7' stroke-linecap='round'/>"
    Fondu   = "<defs><linearGradient id='f'><stop offset='.3' stop-color='#fff'/><stop offset='.58' stop-color='#fff' stop-opacity='.4'/><stop offset='.8' stop-color='#fff' stop-opacity='.06'/></linearGradient><mask id='m'><rect width='112' height='112' fill='url(#f)'/></mask></defs><g mask='url(#m)'><rect x='12' y='42' width='24' height='42' rx='9' fill='#3f9a4d' $o/><path d='M28 102V40a30 30 0 0 1 60 0V102H67V86H49V102Z' fill='#56c264' $o/><rect x='50' y='30' width='44' height='24' rx='12' fill='#a9d8ee' $o/></g>"
    Balance = "<path d='M56 14V96M32 100H80' stroke='#16202c' stroke-width='16' stroke-linecap='round'/><path d='M18 38L94 24' stroke='#16202c' stroke-width='16' stroke-linecap='round'/><path d='M56 14V96M32 100H80M18 38L94 24' stroke='#f2c53d' stroke-width='7' stroke-linecap='round'/><path d='M20 38L6 70H34ZM92 24L78 56H106Z' fill='none' stroke='#16202c' stroke-width='5' stroke-linejoin='round'/><path d='M3 70H37a17 15 0 0 1-34 0ZM75 56H109a17 15 0 0 1-34 0Z' fill='#f2c53d' $o/>"
    Coeur   = "<path d='M56 100C20 72 8 54 8 36a24 24 0 0 1 48-8a24 24 0 0 1 48 8C104 54 92 72 56 100Z' fill='#ff6fae' $o/><path d='M22 38a12 12 0 0 1 10-13' fill='none' stroke='#ffd3e6' stroke-width='7' stroke-linecap='round'/>"
}

# Nom ; image (R: Resources, E: Resources eclaircie pour le menu, S: dessin ci-dessus) ; couleur du role ;
# ce que montre l'icone.
$groupes = [ordered]@{
    '&#201;quipiers' = @(
        @('Sh&#233;rif', 'S:Etoile', '#f8cd46', '&#201;toile de sh&#233;rif'), @('Adjoint', 'R:Menottes', '#f7de80', 'Menottes'),
        @('Maire', 'S:Urne', '#204d42', 'Urne, vote double'), @('Ing&#233;nieur', 'R:Reparer', '#0028f5', 'Cl&#233; &#224; molette'),
        @('M&#233;decin', 'R:Bouclier', '#7efbc2', 'Bouclier'), @('M&#233;dium', 'R:Interroger', '#62aaa0', '&#194;me interrog&#233;e'),
        @('D&#233;tective', 'S:Loupe', '#2d6aa5', 'Loupe et empreintes'), @('Traqueur', 'R:Traquer', '#643adc', 'Rep&#232;re de carte'),
        @('Trappeur', 'E:Piege', '#6e9943', 'Pi&#232;ge &#224; loup'), @('&#201;changeur', 'R:Echanger', '#863756', 'Fl&#232;ches crois&#233;es'),
        @('&#201;claireur', 'S:Lampe', '#eee5be', 'Lampe torche'), @('Faiseur de portails', 'R:Portail', '#915ae6', 'Portail violet'),
        @('Devin gentil', 'S:DevinGentil', '#ffff00', 'Viseur &#171; ? &#187; jaune'))
    'Neutres' = @(
        @('Bouffon', 'S:Bonnet', '#ec62a5', 'Bonnet &#224; grelots'), @('Pyromane', 'R:Allumer', '#ee702e', 'Flamme'),
        @('Vautour', 'R:Manger', '#8b4513', 'Bec et os'), @('Voleur', 'E:Voler', '#47632d', 'Masque'))
    'Imposteurs' = @(
        @('Ninja', 'R:Ninja', '#ff1919', '&#201;toile de ninja'), @('Chasseur de primes', 'S:Avis', '#ff1919', 'Avis de recherche'),
        @('Devin mal&#233;fique', 'S:DevinMal', '#ff1919', 'Viseur &#171; ? &#187; rouge'), @('Morphling', 'R:Morph', '#ff1919', 'Changement de forme'),
        @('Farceur', 'R:Boite', '#ff1919', 'Bo&#238;te &#224; ressort'), @('Croque-mort', 'S:Cercueil', '#ff1919', 'Cercueil'),
        @('Poseur de bombe', 'R:Bombe', '#ff1919', 'Bombe'))
    'Modificateurs (en option, pour le nouveau menu)' = @(
        @('App&#226;t', 'S:Hamecon', '#5a6a75', 'Hame&#231;on et ver'), @('Sanglant', 'S:Goutte', '#5a6a75', 'Goutte de sang'),
        @('Cam&#233;l&#233;on', 'S:Fondu', '#5a6a75', 'Joueur qui s&#8217;efface'), @('D&#233;partage', 'S:Balance', '#5a6a75', 'Balance qui penche'),
        @('Amoureux', 'S:Coeur', '#5a6a75', 'C&#339;ur'))
}

function Get-Dessin([string]$cle) {
    $nom = $cle.Substring(2)
    if ($cle[0] -eq 'S') { return "<svg viewBox='0 0 112 112'>$($svg[$nom])</svg>" }
    $octets = [IO.File]::ReadAllBytes((Join-Path $racine "Resources\$nom.png"))
    $clair = if ($cle[0] -eq 'E') { " class='e'" } else { '' }
    "<img$clair src='data:image/png;base64,$([Convert]::ToBase64String($octets))'>"
}

$html = @'
<!DOCTYPE html><meta charset="utf-8"><style>
body{margin:0;padding:22px 26px;background:#333f46;color:#fff;font:15px Arial;width:1348px}
h1{font-size:24px;margin:0 0 4px}h2{font-size:18px;margin:18px 0 8px;color:#bfe9e0}p{margin:0;color:#c6d0d6}
.g{display:grid;grid-template-columns:repeat(4,1fr);gap:10px}
.c{background:#46545c;border-radius:10px;padding:9px;display:flex;gap:12px;align-items:center;position:relative}
.c>svg,.c>img{width:76px;height:76px;object-fit:contain;flex:none}
.l{display:flex;align-items:center;gap:7px;background:#222b30;border-left:6px solid;border-radius:5px;padding:4px 8px;font-weight:bold;font-size:15px;white-space:nowrap}
.l svg,.l img{width:26px;height:26px;object-fit:contain}
.e{filter:brightness(1.7) drop-shadow(0 0 1px #fff)}
.d{font-size:13px;color:#d3dce1;margin-top:6px}.n{color:#ffd95e;font-weight:bold}
</style><h1>Une ic&#244;ne par r&#244;le : proposition</h1>
<p>&#192; gauche, le dessin en grand. &#192; droite, &#224; peu pr&#232;s la taille d&#8217;une ligne du menu. <span class="n">Nouveau</span> = dessin cr&#233;&#233; pour l&#8217;occasion ; les autres sont d&#233;j&#224; dans le mod.</p>
'@
foreach ($g in $groupes.Keys) {
    $html += "<h2>$g</h2><div class='g'>"
    foreach ($r in $groupes[$g]) {
        $dessin = Get-Dessin $r[1]
        $neuf = if ($r[1][0] -eq 'S') { " <span class='n'>Nouveau</span>" } else { '' }
        $html += "<div class='c'>$dessin<div><div class='l' style='border-color:$($r[2])'>$dessin$($r[0])</div><div class='d'>$($r[3])$neuf</div></div></div>"
    }
    $html += '</div>'
}
[IO.File]::WriteAllText("$temp\planche.html", $html, (New-Object Text.UTF8Encoding $false))

$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe" |
    Where-Object { Test-Path $_ } | Select-Object -First 1
$sortie = Join-Path $PSScriptRoot 'icones-roles.png'
function Save-Page([string]$page, [string]$image, [string]$taille, [string[]]$plus) {
    Start-Process $edge -Wait -WindowStyle Hidden -ArgumentList (@('--headless=new', '--disable-gpu', '--hide-scrollbars',
        "--user-data-dir=`"$temp\edge`"", "--window-size=$taille", "--screenshot=`"$image`"") + $plus + "file:///$($temp -replace '\\', '/')/$page")
}
Save-Page 'planche.html' $sortie '1400,1270' @()
"planche : $sortie"

# Images du mod : les dessins et les versions eclaircies, en 112 x 112 sur fond transparent, dans
# Resources\Icone<nom>.png. Une seule page, decoupee ensuite. Les autres icones sont deja dans Resources.
$cles = $groupes.Values | ForEach-Object { $_ | ForEach-Object { $_[1] } } | Where-Object { $_[0] -ne 'R' }
$page = '<!DOCTYPE html><meta charset="utf-8"><style>body{margin:0;width:896px;display:flex;flex-wrap:wrap}svg,img{width:112px;height:112px;display:block}.e{filter:brightness(1.7) drop-shadow(0 0 1.5px #fff)}</style>'
foreach ($c in $cles) { $page += Get-Dessin $c }
[IO.File]::WriteAllText("$temp\images.html", $page, (New-Object Text.UTF8Encoding $false))
Save-Page 'images.html' "$temp\images.png" '1000,700' @('--default-background-color=00000000')

Add-Type -AssemblyName System.Drawing
$feuille = New-Object Drawing.Bitmap "$temp\images.png"
for ($i = 0; $i -lt $cles.Count; $i++) {
    $zone = New-Object Drawing.Rectangle (($i % 8) * 112), ([Math]::Floor($i / 8) * 112), 112, 112
    $icone = $feuille.Clone($zone, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $icone.Save((Join-Path $racine "Resources\Icone$($cles[$i].Substring(2)).png"), [Drawing.Imaging.ImageFormat]::Png)
    $icone.Dispose()
}
$feuille.Dispose()
"images : $($cles.Count) dans Resources"
