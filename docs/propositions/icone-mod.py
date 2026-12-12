# Planche de proposition : icone du mod pour le catalogue Starlight (11 decembre 2026).
# Dessins maison facon Among Us (aucun fichier du jeu) ; l'eventail reprend des icones de role du mod.
#   python -I docs/propositions/icone-mod.py <dossier de sortie>
# Ecrit planche.html (a capturer avec Edge) et une page par icone (icone-<cle>.html, 512 x 512).
import base64
import pathlib
import sys

RACINE = pathlib.Path(__file__).resolve().parents[2]
SORTIE = pathlib.Path(sys.argv[1])
SORTIE.mkdir(parents=True, exist_ok=True)

O = 'stroke="#16202c" stroke-width="6" stroke-linejoin="round" stroke-linecap="round"'


def png(nom):
    octets = (RACINE / "Resources" / f"{nom}.png").read_bytes()
    return "data:image/png;base64," + base64.b64encode(octets).decode()


def bean(corps, ombre, x, y, s, visiere="#9fd6ea", reflet=True, extra="", corps_fill=None):
    """Un equipier de 112 x 112 unites, place en (x, y) a l'echelle s."""
    fill = corps_fill or corps
    r = ('<rect x="58" y="34" width="22" height="7" rx="3.5" fill="#fff" fill-opacity=".85"/>'
         if reflet else "")
    return (f'<g transform="translate({x} {y}) scale({s})">'
            f'<rect x="12" y="42" width="24" height="42" rx="9" fill="{ombre}" {O}/>'
            f'<path d="M28 102V40a30 30 0 0 1 60 0V102H67V86H49V102Z" fill="{fill}" {O}/>'
            f'<path d="M31 92V80Q46 90 85 80V92" fill="#000" fill-opacity=".18"/>'
            f'<rect x="50" y="30" width="44" height="24" rx="12" fill="{visiere}" {O}/>'
            f'{r}{extra}</g>')


FOND = ('<defs><radialGradient id="ciel" cx=".35" cy=".3" r=".9"><stop offset="0" stop-color="#2a3d6e"/>'
        '<stop offset="1" stop-color="#0b1020"/></radialGradient></defs>'
        '<rect width="512" height="512" rx="104" fill="url(#ciel)"/>'
        '<g fill="#fff"><circle cx="70" cy="80" r="4"/><circle cx="440" cy="120" r="3"/><circle cx="410" cy="430" r="4"/>'
        '<circle cx="96" cy="420" r="3"/><circle cx="250" cy="52" r="2.5"/><circle cx="470" cy="300" r="2.5"/>'
        '<circle cx="40" cy="250" r="2.5"/></g>')

ETOILE = ("<path d='M56 8 L69 38 L102 41 L77 63 L85 96 L56 78 L27 96 L35 63 L10 41 L43 38Z' fill='#f8cd46' "
          + O.replace('"', "'") + "/><circle cx='56' cy='56' r='14' fill='#fbe28c' stroke='#a87912' stroke-width='4'/>")
BONNET = ("<path d='M24 78C18 50 14 40 6 44C10 18 36 16 46 42C48 24 52 14 56 8C60 14 64 24 66 42C76 16 102 18 106 44"
          "C98 40 94 50 88 78Z' fill='#ec62a5' " + O.replace('"', "'") + "/><path d='M46 42C42 54 42 66 44 78H68C70 66 "
          "70 54 66 42C64 24 60 14 56 8C52 14 48 24 46 42Z' fill='#7b4bc4' " + O.replace('"', "'") + "/><path d='M20 76H92V94"
          "H20Z' fill='#f8cd46' " + O.replace('"', "'") + "/>")


def carte(angle, contenu, couleur):
    """Carte de role inclinee, pivot en bas au centre de l'icone."""
    return (f'<g transform="rotate({angle} 256 430)"><rect x="181" y="70" width="150" height="210" rx="18" fill="#f4ecd8" '
            f'stroke="#16202c" stroke-width="10"/><rect x="193" y="82" width="126" height="186" rx="10" fill="none" '
            f'stroke="{couleur}" stroke-width="6"/><g transform="translate(206 120) scale(0.9)">{contenu}</g></g>')


icones = {}

# A. Trois camps : un equipier aux couleurs des equipiers, des neutres et des imposteurs.
icones["camps"] = ("Trois camps", "Un &#233;quipier aux couleurs des trois camps : &#233;quipiers, neutres, imposteurs. "
                   "Le mod ajoute des r&#244;les &#224; chacun.",
                   FOND + '<defs><linearGradient id="tri" x1="0" y1="0" x2="1" y2="0.35">'
                   '<stop offset=".37" stop-color="#3fd0f0"/><stop offset=".37" stop-color="#16202c"/><stop offset=".385" stop-color="#16202c"/>'
                   '<stop offset=".385" stop-color="#8e8aa0"/><stop offset=".615" stop-color="#8e8aa0"/>'
                   '<stop offset=".615" stop-color="#16202c"/><stop offset=".63" stop-color="#16202c"/>'
                   '<stop offset=".63" stop-color="#e8262b"/></linearGradient></defs>'
                   + bean("#3fd0f0", "#1f7fa0", 76, 60, 3.4, corps_fill="url(#tri)"))

# B. Carte mystere : on decouvre son role.
icones["carte"] = ("Carte myst&#232;re", "Un &#233;quipier qui d&#233;couvre sa carte de r&#244;le, un &#171; ? &#187; dor&#233;. "
                   "Le th&#232;me : quel r&#244;le vas-tu avoir ?",
                   FOND + bean("#3fd0f0", "#1f7fa0", 40, 120, 3.1)
                   + '<g transform="rotate(14 380 300)"><rect x="300" y="170" width="160" height="220" rx="18" fill="#2b1b4a" '
                     'stroke="#16202c" stroke-width="10"/><rect x="313" y="183" width="134" height="194" rx="10" fill="none" '
                     'stroke="#f8cd46" stroke-width="6"/><text x="380" y="330" font-family="Arial Black,Arial" font-weight="900" '
                     'font-size="150" fill="#f8cd46" stroke="#16202c" stroke-width="6" paint-order="stroke" '
                     'text-anchor="middle">?</text></g>')

# C. L'intrus : un petit groupe, l'un d'eux dans l'ombre.
intrus_yeux = ('<g fill="#ff2a2a"><ellipse cx="64" cy="42" rx="6" ry="3.5"/><ellipse cx="82" cy="42" rx="6" ry="3.5"/></g>')
icones["intrus"] = ("L&#8217;intrus", "Trois &#233;quipiers ; celui du milieu, dans l&#8217;ombre, a les yeux rouges. "
                    "Le mod est fait pour les petits groupes.",
                    FOND + bean("#5fdc4a", "#2f8a2a", 18, 170, 2.3) + bean("#f6e24a", "#b39a1a", 270, 170, 2.3)
                    + bean("#1c2233", "#121725", 110, 100, 2.9, visiere="#0b0f18", reflet=False, extra=intrus_yeux))

# D. Beret : la touche francaise du « Projet ».
BERET = ('<path d="M24 22Q40 -2 82 6Q104 12 96 22Q70 30 30 30Q18 28 24 22Z" fill="#1d1f2a" stroke="#16202c" stroke-width="6" '
         'stroke-linejoin="round"/><path d="M58 4L62 -6" stroke="#16202c" stroke-width="7" stroke-linecap="round"/>')
icones["beret"] = ("B&#233;ret", "Un &#233;quipier en b&#233;ret, clin d&#8217;&#339;il au nom fran&#231;ais "
                   "(&#171; Projet &#187; Mogus) et au jeu en fran&#231;ais.",
                   FOND + bean("#3fd0f0", "#1f7fa0", 80, 80, 3.2, extra=BERET)
                   + '<g transform="translate(330 330)"><rect width="22" height="44" fill="#1f4fbf" stroke="#16202c" stroke-width="5"/>'
                     '<rect x="22" width="22" height="44" fill="#fff" stroke="#16202c" stroke-width="5"/>'
                     '<rect x="44" width="22" height="44" fill="#e8262b" stroke="#16202c" stroke-width="5"/></g>')

# E. Eventail de roles : des icones du mod sur des cartes, un equipier devant.
NINJA = f'<image href="{png("Ninja")}" x="0" y="0" width="112" height="112"/>'
icones["eventail"] = ("&#201;ventail de r&#244;les", "Trois cartes de r&#244;le du mod (Sh&#233;rif, Bouffon, Ninja) "
                      "derri&#232;re un &#233;quipier. Reprend des ic&#244;nes d&#233;j&#224; dans le mod.",
                      FOND + carte(-28, ETOILE, "#f8cd46") + carte(28, NINJA, "#ff1919") + carte(0, BONNET, "#ec62a5")
                      + bean("#3fd0f0", "#1f7fa0", 150, 250, 2.1))


def svg(cle):
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512">{icones[cle][2]}</svg>'


for cle in icones:
    (SORTIE / f"icone-{cle}.html").write_text(
        '<!DOCTYPE html><meta charset="utf-8"><style>body{margin:0}svg{width:512px;height:512px;display:block}</style>'
        + svg(cle), encoding="utf-8")

cartes = ""
for i, cle in enumerate(icones):
    titre, texte, _ = icones[cle]
    s = svg(cle)
    cartes += (f'<div class="c"><div class="t">{chr(65 + i)}. {titre}</div><div class="r">'
               f'<div class="big">{s}</div><div class="pt"><div class="fd">{s.replace("<svg", "<svg class=m")}'
               f'{s.replace("<svg", "<svg class=s")}</div><div class="fc">{s.replace("<svg", "<svg class=m")}'
               f'{s.replace("<svg", "<svg class=s")}</div></div></div><div class="d">{texte}</div></div>')

(SORTIE / "planche.html").write_text(
    '<!DOCTYPE html><meta charset="utf-8"><style>'
    'body{margin:0;padding:22px 26px;background:#333f46;color:#fff;font:15px Arial;width:1348px}'
    'h1{font-size:24px;margin:0 0 4px}p{margin:0 0 14px;color:#c6d0d6}'
    '.g{display:grid;grid-template-columns:repeat(3,1fr);gap:14px}'
    '.c{background:#46545c;border-radius:12px;padding:12px}.t{font-weight:bold;font-size:18px;margin-bottom:8px;color:#ffd95e}'
    '.r{display:flex;gap:12px;align-items:center}.big{width:240px;height:240px}.big svg{width:240px;height:240px}'
    '.pt{display:flex;flex-direction:column;gap:10px}.fd,.fc{display:flex;gap:10px;align-items:center;padding:8px;border-radius:8px}'
    '.fd{background:#111}.fc{background:#f2f2f2}.m{width:64px;height:64px}.s{width:32px;height:32px}'
    '.d{font-size:13px;color:#d3dce1;margin-top:8px}</style>'
    '<h1>Ic&#244;ne du mod pour Starlight : propositions</h1>'
    '<p>En grand, puis en 64 et 32 points sur fond sombre et clair (taille probable dans une liste de mods). '
    'Dessins maison fa&#231;on Among Us, aucun fichier du jeu.</p>'
    f'<div class="g">{cartes}</div>', encoding="utf-8")
print(SORTIE)
