"""Calcule les statistiques des parties extraites par extraire.py et les écrit dans une page HTML.

Usage : python rapport.py <parties.json> <sortie.html> [joueurs minimum, 6 par défaut]

Périmètre : parties hors mode Surprise, avec au moins le nombre de joueurs demandé et un résumé
de fin. Les réunions, signalements, sabotages, réparations et évents ne sont connus que pour les
parties dont le journal Unity de l'hôte a été gardé (clé « reunions » présente).
"""
import html
import json
import re
import sys
from collections import Counter, defaultdict
from pathlib import Path

KILL_CAUSES = ("tué", "bombe", "deviné")
ROLE_FR = {
    "Sheriff": "Shérif", "Deputy": "Adjoint", "Medic": "Médecin", "Mayor": "Maire", "Swapper": "Échangeur",
    "Trapper": "Trappeur", "Tracker": "Traqueur", "Portalmaker": "Faiseur de portails", "Medium": "Médium",
    "Lighter": "Éclaireur", "Engineer": "Ingénieur", "Detective": "Détective", "Nice Guesser": "Devin gentil",
    "Vulture": "Vautour", "Thief": "Voleur", "Jester": "Bouffon", "Arsonist": "Pyromane",
    "Undertaker": "Croque-mort", "Trickster": "Farceur", "Ninja": "Ninja", "Morphling": "Morphling",
    "Evil Guesser": "Devin maléfique", "Bounty Hunter": "Chasseur de primes", "Bomber": "Poseur de bombe",
    "Impostor": "Imposteur", "Crewmate": "Équipier",
}
MOD_FR = {"Chameleon": "Caméléon", "Tie Breaker": "Départage", "♥ Lovers": "Amoureux", "Bloody": "Sanglant", "Bait": "Appât"}
MAP_FR = {"Skeld": "The Skeld", "MiraHQ": "MIRA HQ", "Polus": "Polus", "Fungle": "The Fungle", "Airship": "Airship"}
CAMP_FR = {"équipier": "Équipier", "neutre": "Neutre", "imposteur": "Imposteur"}


# ---------------------------------------------------------------------------------------------
# Lecture d'une partie
# ---------------------------------------------------------------------------------------------

class Game:
    def __init__(self, raw):
        self.raw = raw
        self.numero = raw["numero"]
        self.jour = raw["jour"]
        self.carte = raw.get("carte", "?")
        self.duree = raw.get("duree_min")
        self.version = raw.get("version") or "?"
        self.start = {p["nom"]: p for p in raw["joueurs"]}
        self.end = {line["nom"]: line for line in raw["resume"]}
        self.names = [p["nom"] for p in raw["joueurs"]]
        self.mod = raw.get("mod", [])
        self.has_unity = "reunions" in raw
        self.meetings = raw.get("reunions", [])
        self.sabotages = raw.get("sabotages", [])
        self.vents = raw.get("events_pris", {})
        self.n_meetings = sum(1 for e in self.mod if e["type"] == "reunion_debut")
        self.rounds = self.n_meetings + 1
        self.final_camp = {n: self._final_camp(n) for n in self.names}
        self.camp, self.how, self.source, self.winners = self._outcome()

    def role(self, name):
        return self.start[name]["role"]

    def start_camp(self, name):
        return self.start[name]["camp"]

    def _final_camp(self, name):
        roles = self.end[name]["roles"] if name in self.end else []
        if roles and roles[-1] == "Fallen":
            return "aucun"  # le Voleur lui a pris son rôle
        if roles and roles[0] == "Thief" and len(roles) > 1:
            return "imposteur"
        return self.start_camp(name)

    def alive(self, name):
        return self.end[name]["vivant"]

    def lovers(self):
        return [n for n in self.names if "♥ Lovers" in self.end[n]["modificateurs"]]

    def deaths_in_order(self):
        """(manche, victime, cause du journal du mod, auteur), dans l'ordre de la partie."""
        out, manche = [], 1
        for e in self.mod:
            if e["type"] == "reunion_debut":
                manche += 1
            elif e["type"] == "mort":
                out.append((manche, e["victime"], e["cause"], e.get("par")))
        return out

    def kills_by(self, name):
        return [n for n in self.names if self.end[n]["mort"] in KILL_CAUSES and self.end[n]["par"] == name]

    def _outcome(self):
        solo = [e for e in self.mod if e["type"] == "victoire"]
        if solo:
            e = solo[-1]
            winners = [w for w in (e.get("gagnant"), e.get("gagnant2")) if w]
            return e["camp"], "condition du rôle", "journal", winners
        reason = self.raw.get("fin_unity")
        source = "journal"
        if reason is None or reason.isdigit():
            hints = [e["raison"] for e in self.mod if e["type"] == "fin_raison"]
            reason = hints[-1] if hints else None
        if reason is None:
            reason, source = self._deduce(), "déduit"
        table = {
            "CrewmatesByVote": ("Équipiers", "imposteurs éliminés"), "CrewmatesByTask": ("Équipiers", "tâches"),
            "ImpostorsByKill": ("Imposteurs", "meurtres"), "ImpostorsByVote": ("Imposteurs", "vote"),
            "ImpostorsBySabotage": ("Imposteurs", "sabotage"),
        }
        camp, how = table.get(reason, ("?", reason))
        wanted = "équipier" if camp == "Équipiers" else "imposteur"
        return camp, how, source, [n for n in self.names if self.final_camp[n] == wanted]

    def _deduce(self):
        """Sans journal Unity ni indice du mod : raison de fin déduite du résumé."""
        living = [n for n in self.names if self.alive(n)]
        impostors = [n for n in living if self.final_camp[n] == "imposteur"]
        if not impostors:
            return "CrewmatesByVote"
        crew = [self.end[n]["taches"] for n in self.names if self.final_camp[n] == "équipier" and self.end[n]["taches"]]
        if crew and all(done == total for done, total in crew):
            return "CrewmatesByTask"
        if len(living) - len(impostors) <= len(impostors):
            deaths = self.deaths_in_order()
            return "ImpostorsByVote" if deaths and deaths[-1][2] == "Voted" else "ImpostorsByKill"
        return "ImpostorsBySabotage"

    def won(self, name):
        return name in self.winners


def load(path, min_players):
    data = json.loads(Path(path).read_text(encoding="utf-8"))
    kept, dropped = [], Counter()
    for raw in data["parties"]:
        if raw["surprise"]:
            dropped["mode Surprise"] += 1
        elif len(raw["joueurs"]) < min_players:
            dropped[f"moins de {min_players} joueurs"] += 1
        elif not raw["resume"]:
            dropped["sans résumé de fin (partie interrompue)"] += 1
        else:
            kept.append(Game(raw))
    # Un contrôle qui porte sur une partie écartée (mode Surprise : tout le monde est imposteur) ne concerne pas la page.
    numbers = {g.numero for g in kept}
    checks = []
    for check in data["controles"]:
        m = re.match(r"^Partie (\d+) :", check)
        if m is None or int(m.group(1)) in numbers:
            checks.append(check)
    return kept, dropped, checks


# ---------------------------------------------------------------------------------------------
# Mise en forme
# ---------------------------------------------------------------------------------------------

def esc(value):
    return html.escape(str(value))


def pct(n, d):
    """« 58 % (7/12) » ; un tiret quand il n'y a rien à compter."""
    return "—" if not d else f"{round(100 * n / d)} % <small>({n}/{d})</small>"


def avg(total, count, digits=1):
    return "—" if not count else f"{total / count:.{digits}f}".replace(".", ",")


def table(headers, rows, note=None, first_left=True, text_cols=()):
    """Tableau : nombres à droite ; la première colonne et les colonnes de texte (text_cols) à gauche."""
    out = ["<div class='scroll'><table>", "<thead><tr>"]
    out += [f"<th class='{'t' if i in text_cols else ''}'>{h}</th>" for i, h in enumerate(headers)]
    out.append("</tr></thead><tbody>")
    for row in rows:
        cells = []
        for i, c in enumerate(row):
            kind = "wrap" if i in text_cols else ("l" if i == 0 and first_left else "")
            cells.append(f"<td class='{kind}'>{c}</td>")
        out.append("<tr>" + "".join(cells) + "</tr>")
    out.append("</tbody></table></div>")
    if note:
        out.append(f"<p class='note'>{note}</p>")
    return "\n".join(out)


def role_fr(role):
    return ROLE_FR.get(role, role)


# ---------------------------------------------------------------------------------------------
# Sections
# ---------------------------------------------------------------------------------------------

def players_of(games):
    count = Counter(n for g in games for n in g.names)
    return [n for n, _ in count.most_common()]


def section_overview(games, dropped, unity_games):
    camps = Counter(g.camp for g in games)
    days = sorted({g.jour for g in games})
    rows = [
        ("Parties retenues", len(games)),
        ("Jours", ", ".join(d[8:] + "/" + d[5:7] for d in days)),
        ("Versions du mod", ", ".join(f"{k} : {v} parties" for k, v in sorted(Counter(g.version for g in games).items()))),
        ("Joueurs par partie", ", ".join(f"{k} joueurs : {v}" for k, v in sorted(Counter(len(g.names) for g in games).items()))),
        ("Durée moyenne", avg(sum(g.duree for g in games if g.duree), sum(1 for g in games if g.duree)) + " min"),
        ("Réunions par partie", avg(sum(g.n_meetings for g in games), len(games))),
        ("Morts par partie", avg(sum(1 for g in games for n in g.names if not g.alive(n)), len(games))),
        ("Victoires", ", ".join(f"{camp} {n}" for camp, n in camps.most_common())),
        ("Parties avec le détail des réunions et sabotages", f"{len(unity_games)} (journal Unity de l'hôte gardé)"),
        ("Parties écartées", ", ".join(f"{v} {k}" for k, v in dropped.items()) or "aucune"),
    ]
    lines = "".join(f"<tr><th>{esc(a)}</th><td>{esc(b)}</td></tr>" for a, b in rows)
    return f"<div class='scroll'><table class='fiche'><tbody>{lines}</tbody></table></div>"


def section_players(games, unity_games):
    names = players_of(games)
    out = []

    # Tirage et victoires
    rows = []
    for n in names:
        mine = [g for g in games if n in g.names]
        by = {c: [g for g in mine if g.start_camp(n) == c] for c in ("équipier", "neutre", "imposteur")}
        crew_alive = [g for g in by["équipier"] if g.alive(n)]
        rows.append([
            esc(n), len(mine),
            pct(len(by["équipier"]), len(mine)), pct(len(by["neutre"]), len(mine)), pct(len(by["imposteur"]), len(mine)),
            pct(sum(g.won(n) for g in mine), len(mine)),
            pct(sum(g.won(n) for g in by["équipier"]), len(by["équipier"])),
            pct(sum(g.won(n) for g in crew_alive), len(crew_alive)),
            pct(sum(g.won(n) for g in by["neutre"]), len(by["neutre"])),
            pct(sum(g.won(n) for g in by["imposteur"]), len(by["imposteur"])),
        ])
    out.append("<h3>Tirage et victoires</h3>")
    out.append(table(
        ["Joueur", "Parties", "Tiré équipier", "Tiré neutre", "Tiré imposteur", "Victoires", "… en équipier",
         "… en équipier vivant à la fin", "… en neutre", "… en imposteur"], rows,
        "Le camp est celui du tirage. Un Voleur qui a volé un rôle d'imposteur gagne avec les imposteurs et reste compté « neutre ». "
        "Un équipier mort gagne avec son camp ; un neutre mort ne gagne pas."))

    # Survie, tâches, morts
    rows = []
    for n in names:
        mine = [g for g in games if n in g.names]
        crew = [g for g in mine if g.start_camp(n) == "équipier"]
        tasked = [g for g in mine if g.end[n]["taches"]]
        deaths = [(g, d) for g in mine for d in g.deaths_in_order() if d[1] == n and d[2] not in ("Burned", "Disconnected")]
        first = sum(1 for g in mine if g.deaths_in_order() and g.deaths_in_order()[0][1] == n)
        rows.append([
            esc(n), len(mine),
            pct(sum(g.alive(n) for g in mine), len(mine)),
            pct(sum(g.alive(n) for g in crew), len(crew)),
            pct(sum(1 for g in tasked if g.end[n]["taches"][0] == g.end[n]["taches"][1]), len(tasked)),
            pct(sum(g.end[n]["taches"][0] for g in tasked), sum(g.end[n]["taches"][1] for g in tasked)),
            sum(1 for g, d in deaths if d[0] == 1), first,
            sum(1 for g in mine if g.end[n]["mort"] == "tué"),
            sum(1 for g in mine if g.end[n]["mort"] == "éjecté"),
            sum(1 for g in crew if g.end[n]["mort"] == "éjecté"),
        ])
    out.append("<h3>Survie, tâches et morts</h3>")
    out.append(table(
        ["Joueur", "Parties", "Finit en vie", "Finit en vie en équipier", "Parties avec toutes ses tâches finies",
         "Tâches faites", "Mort au T1", "Premier mort", "Tué", "Éjecté", "Éjecté en équipier"], rows,
        "T1 : mort avant la première réunion. Les tâches ne sont comptées que dans les parties où le joueur en avait de vraies. "
        "Les joueurs brûlés par le Pyromane à la fin ne comptent pas comme morts au T1."))

    # Imposteur
    rows = []
    for n in names:
        mine = [g for g in games if n in g.names and g.start_camp(n) == "imposteur"]
        if not mine:
            continue
        kills = sum(len(g.kills_by(n)) for g in mine)
        timed = [g for g in mine if g.duree]
        rows.append([
            esc(n), len(mine), pct(sum(g.won(n) for g in mine), len(mine)), kills,
            avg(kills, len(mine)), avg(kills, sum(g.rounds for g in mine), 2),
            pct(sum(g.alive(n) for g in mine), len(mine)),
            sum(1 for g in mine if g.end[n]["mort"] == "éjecté"),
            avg(sum(g.duree for g in timed), len(timed)) + " min",
        ])
    out.append("<h3>En imposteur</h3>")
    out.append(table(
        ["Joueur", "Parties en imposteur", "Victoires", "Meurtres", "Meurtres par partie", "Meurtres par manche",
         "Finit en vie", "Éjecté", "Durée moyenne"], rows,
        "Meurtres : bouton Tuer, bombe et devinette juste. Une manche va d'une réunion à la suivante."))

    # Tous rôles : meurtres
    rows = []
    for n in names:
        mine = [g for g in games if n in g.names]
        victims = Counter(v for g in mine for v in g.kills_by(n))
        killers = Counter(g.end[n]["par"] for g in mine if g.end[n]["mort"] in KILL_CAUSES and g.end[n]["par"])
        rows.append([
            esc(n), sum(victims.values()),
            esc(", ".join(f"{v} ({k})" for v, k in victims.most_common(2))) or "—",
            sum(killers.values()),
            esc(", ".join(f"{v} ({k})" for v, k in killers.most_common(2))) or "—",
        ])
    out.append("<h3>Qui tue qui</h3>")
    out.append(table(["Joueur", "Meurtres, tous rôles", "Cibles préférées", "Fois tué", "Bêtes noires"], rows, text_cols=(2, 4)))

    # Réunions, sabotages (parties avec journal Unity)
    if unity_games:
        rows = []
        for n in names:
            mine = [g for g in unity_games if n in g.names]
            if not mine:
                continue
            calls = [m for g in mine for m in g.meetings if m["par"] == n]
            reports = [m for m in calls if m["sorte"] == "signalement"]
            self_reports = [m for m in reports if m.get("par_le_tueur") and not m.get("force_par_appat")]
            forced = [m for m in reports if m.get("force_par_appat")]
            killed = [g for g in mine if g.end[n]["mort"] == "tué"]
            found = sum(1 for g in killed if any(m.get("corps") == n for m in g.meetings))
            sab = Counter(s["sorte"] for g in mine for s in g.sabotages if s["par"] == n)
            repairs = sum(1 for g in mine for s in g.sabotages if n in s["reparateurs"] and s["par"] != n)
            rows.append([
                esc(n), len(mine),
                sum(1 for m in calls if m["sorte"] == "urgence"), len(reports), len(self_reports), len(forced),
                pct(found, len(killed)),
                sab["lumières"] + sab["champignons"], sab["communications"], sab["réacteur"] + sab["oxygène"],
                sum(v for k, v in sab.items() if k != "portes"), repairs,
                sum(g.vents.get(n, 0) for g in mine),
            ])
        out.append(f"<h3>Réunions, sabotages et évents <small>({len(unity_games)} parties du 26 décembre)</small></h3>")
        out.append(table(
            ["Joueur", "Parties", "Buzz", "Signalements", "Dont de son propre meurtre", "Signalements forcés par l'Appât",
             "Son cadavre retrouvé", "Sabotages lumières ou champignons", "Sabotages comms", "Sabotages critiques",
             "Sabotages, total hors portes", "Réparations", "Évents pris"], rows,
            "« Son cadavre retrouvé » : parmi les fois où il a été tué, celles où son corps a été signalé. "
            "« Réparations » : sabotages d'un autre joueur dont il a touché une console de réparation "
            "(le journal ne dit pas qui a fini la réparation). Critiques : réacteur, sismique, oxygène."))
    return "\n".join(out)


def section_maps(games, unity_games):
    rows = []
    for carte in sorted({g.carte for g in games}, key=lambda c: -sum(g.carte == c for g in games)):
        mine = [g for g in games if g.carte == carte]
        how = Counter((g.camp, g.how) for g in mine)
        crew = sum(v for (c, _), v in how.items() if c == "Équipiers")
        imp = sum(v for (c, _), v in how.items() if c == "Imposteurs")
        neutral = len(mine) - crew - imp
        timed = [g for g in mine if g.duree]
        rows.append([
            esc(MAP_FR.get(carte, carte)), len(mine), avg(sum(len(g.names) for g in mine), len(mine)),
            pct(crew, len(mine)), how[("Équipiers", "imposteurs éliminés")], how[("Équipiers", "tâches")],
            pct(imp, len(mine)), how[("Imposteurs", "meurtres")], how[("Imposteurs", "vote")], how[("Imposteurs", "sabotage")],
            pct(neutral, len(mine)),
            esc(", ".join(f"{c} {v}" for c, v in Counter(g.camp for g in mine if g.camp not in ("Équipiers", "Imposteurs")).most_common())) or "—",
            avg(sum(g.duree for g in timed), len(timed)) + " min",
            avg(sum(g.n_meetings for g in mine), len(mine)),
            avg(sum(1 for g in mine for d in g.deaths_in_order() if d[0] == 1 and d[2] != "Burned"), len(mine)),
        ])
    out = ["<h3>Résultats par carte</h3>", table(
        ["Carte", "Parties", "Joueurs en moyenne", "Victoires équipiers", "… imposteurs éliminés", "… aux tâches",
         "Victoires imposteurs", "… aux meurtres", "… au vote", "… au sabotage", "Victoires neutres", "Lesquels",
         "Durée moyenne", "Réunions par partie", "Morts avant la 1re réunion"], rows,
        "« Imposteurs éliminés » : le jeu ne distingue pas le vote du tir du Shérif. Amoureux, Pyromane, Vautour et Bouffon sont comptés avec les neutres.",
        text_cols=(11,))]

    if unity_games:
        rows = []
        for carte in sorted({g.carte for g in unity_games}, key=lambda c: -sum(g.carte == c for g in unity_games)):
            mine = [g for g in unity_games if g.carte == carte]
            meetings = [m for g in mine for m in g.meetings]
            sab = Counter(s["sorte"] for g in mine for s in g.sabotages)
            rows.append([
                esc(MAP_FR.get(carte, carte)), len(mine),
                sum(1 for m in meetings if m["sorte"] == "urgence"),
                sum(1 for m in meetings if m["sorte"] == "signalement"),
                sum(1 for m in meetings if m.get("par_le_tueur") and not m.get("force_par_appat")),
                sum(1 for m in meetings if m.get("force_par_appat")),
                sab["lumières"] + sab["champignons"], sab["communications"], sab["réacteur"] + sab["oxygène"],
                avg(sum(v for k, v in sab.items() if k != "portes"), len(mine)),
            ])
        out.append(f"<h3>Réunions et sabotages par carte <small>({len(unity_games)} parties du 26 décembre)</small></h3>")
        out.append(table(
            ["Carte", "Parties", "Buzz", "Signalements", "Dont par le tueur", "Forcés par l'Appât",
             "Sabotages lumières ou champignons", "Sabotages comms", "Sabotages critiques", "Sabotages par partie"], rows))
    return "\n".join(out)


ROLE_ACTIONS = {
    # rôle : [(libellé, type d'évènement, champ du joueur compté)]
    "Medic": [("boucliers posés", "bouclier", "auteur")],
    "Arsonist": [("joueurs arrosés", "arrosage", None), ("feux allumés", "feu", "auteur")],
    "Vulture": [("corps mangés", "corps_mange", "auteur")],
    "Thief": [("vols réussis", "vol", "auteur")],
    "Deputy": [("menottes posées", "menottes", "auteur"), ("promotions en Shérif", "promotion", "auteur")],
    "Swapper": [("échanges de votes", "echange", "auteur")],
    "Mayor": [("votes doublés", "vote_double", "auteur")],
    "Trapper": [("pièges posés", "piege", "auteur"), ("joueurs pris", "piege_pris", None)],
    "Portalmaker": [("portails posés", "portail", "auteur"), ("passages, tous joueurs", "portail_passage", None)],
    "Undertaker": [("corps traînés", "corps_traine", "auteur"), ("corps cachés dans un évent", "corps_cache_event", "auteur")],
    "Morphling": [("transformations", "transformation", "auteur")],
    "Trickster": [("boîtes posées", "boite", "auteur"), ("coupures de lumières", "lumieres_farceur", "auteur")],
    "Bomber": [("bombes posées", "bombe", "auteur"), ("morts par bombe", "bombe_tue", "auteur")],
}


def section_roles(games, unity_games):
    seats = defaultdict(list)  # rôle -> [(partie, joueur)]
    for g in games:
        for n in g.names:
            seats[g.role(n)].append((g, n))
    out = []
    for camp in ("équipier", "neutre", "imposteur"):
        rows = []
        roles = [r for r in seats if seats[r][0][0].start_camp(seats[r][0][1]) == camp]
        for role in sorted(roles, key=lambda r: -len(seats[r])):
            s = seats[role]
            kills = sum(len(g.kills_by(n)) for g, n in s)
            causes = Counter(g.end[n]["mort"] for g, n in s if g.end[n]["mort"])
            first = sum(1 for g, n in s if g.deaths_in_order() and g.deaths_in_order()[0][1] == n)
            tasked = [(g, n) for g, n in s if g.end[n]["taches"]]
            rows.append([
                esc(role_fr(role)), len(s), pct(sum(g.won(n) for g, n in s), len(s)),
                pct(sum(g.alive(n) for g, n in s), len(s)),
                avg(kills, len(s)) if kills else "—",
                causes["tué"], causes["éjecté"], first,
                pct(sum(g.end[n]["taches"][0] for g, n in tasked), sum(g.end[n]["taches"][1] for g, n in tasked)),
                esc(role_detail(role, s, unity_games)) or "—",
            ])
        out.append(f"<h3>{CAMP_FR[camp]}s</h3>")
        out.append(table(
            ["Rôle", "Parties", "Victoires", "Finit en vie", "Meurtres par partie", "Tué", "Éjecté", "Premier mort",
             "Tâches faites", "Propre au rôle"], rows, text_cols=(9,)))
    out.append("<p class='note'>Avec si peu de parties par rôle, un pourcentage ne dit pas grand-chose : lire d'abord le nombre de parties. "
               "Les actions propres au rôle viennent du journal du mod chez l'hôte ; celles que seul le joueur du rôle connaît "
               "(Traqueur, Médium, Ninja, Chasseur de primes, Détective, Éclaireur) n'y sont pas complètes et ne sont pas comptées.</p>")
    return "\n".join(out)


def role_detail(role, seats, unity_games):
    parts = []
    for label, kind, field in ROLE_ACTIONS.get(role, []):
        total = 0
        for g, n in seats:
            total += sum(1 for e in g.mod if e["type"] == kind and (field is None or e.get(field) == n))
        parts.append(f"{label} : {total}")
    ends = Counter(g.end[n]["mort"] for g, n in seats)
    if role == "Sheriff" or role == "Deputy":
        shots = [(g, v) for g, n in seats for v in g.kills_by(n)]
        if shots or role == "Sheriff":
            good = sum(1 for g, v in shots if g.start_camp(v) != "équipier")
            parts.append(f"tirs mortels : {len(shots)}, dont sur un imposteur ou un neutre : {good}")
        if ends["tir raté"]:
            parts.append(f"tirs sur un innocent (il meurt) : {ends['tir raté']}")
    if role == "Thief":
        parts.append(f"vols ratés (il meurt) : {ends['vol raté']}")
    if role in ("Evil Guesser", "Nice Guesser"):
        right = sum(1 for g, n in seats for v in g.names if g.end[v]["mort"] == "deviné" and g.end[v]["par"] == n)
        parts.append(f"devinettes justes : {right} ; ratées (il meurt) : {ends['devinette ratée']}")
    if role == "Medic":
        blocked = sum(1 for g, n in seats for e in g.mod if e["type"] == "bouclier_arrete")
        parts.append(f"meurtres arrêtés : {blocked}")
    if role in ("Jester", "Arsonist", "Vulture"):
        parts.append(f"victoires seul : {sum(g.won(n) for g, n in seats)}")
    if role in ("Engineer", "Vulture") and unity_games:
        mine = [(g, n) for g, n in seats if g.has_unity]
        if mine:
            parts.append(f"évents pris : {sum(g.vents.get(n, 0) for g, n in mine)} en {len(mine)} parties du 26")
    return " ; ".join(parts)


def section_modifiers(games):
    rows = []
    mods = Counter(m for g in games for n in g.names for m in g.end[n]["modificateurs"])
    for mod, _ in mods.most_common():
        s = [(g, n) for g in games for n in g.names if mod in g.end[n]["modificateurs"]]
        detail = ""
        if mod == "Bait":
            detail = f"Appâts tués : {sum(1 for g, n in s if g.end[n]['mort'] == 'tué')}"
        elif mod == "Tie Breaker":
            detail = f"égalités tranchées : {sum(1 for g in games for e in g.mod if e['type'] == 'egalite_tranchee')}"
        elif mod == "♥ Lovers":
            couples = sum(1 for g in games if g.lovers())
            wins = sum(1 for g in games if g.camp == "Amoureux")
            grief = sum(1 for g, n in s if g.end[n]["mort"] == "chagrin")
            mixed = sum(1 for g in games if g.lovers() and len({g.start_camp(n) for n in g.lovers()}) > 1)
            detail = f"couples : {couples}, dont avec deux camps : {mixed} ; victoires du couple seul : {wins} ; morts de chagrin : {grief}"
        elif mod == "Bloody":
            detail = f"Sanglants tués : {sum(1 for g, n in s if g.end[n]['mort'] == 'tué')}"
        rows.append([esc(MOD_FR.get(mod, mod)), len(s), pct(sum(g.won(n) for g, n in s), len(s)),
                     pct(sum(g.alive(n) for g, n in s), len(s)), esc(detail) or "—"])
    return table(["Modificateur", "Porteurs", "Victoires", "Finit en vie", "Détail"], rows, text_cols=(4,))


def section_balance(games):
    out = []

    def split(key, label):
        rows = []
        for value in sorted({key(g) for g in games}):
            mine = [g for g in games if key(g) == value]
            camps = Counter(g.camp for g in mine)
            neutral = len(mine) - camps["Équipiers"] - camps["Imposteurs"]
            timed = [g for g in mine if g.duree]
            rows.append([esc(value), len(mine), pct(camps["Équipiers"], len(mine)), pct(camps["Imposteurs"], len(mine)),
                         pct(neutral, len(mine)), avg(sum(g.duree for g in timed), len(timed)) + " min"])
        out.append(table([label, "Parties", "Victoires équipiers", "Victoires imposteurs", "Victoires neutres ou Amoureux", "Durée moyenne"], rows))

    out.append("<h3>Selon le nombre de joueurs</h3>")
    split(lambda g: f"{len(g.names)} joueurs", "Joueurs")
    out.append("<h3>Selon la composition</h3>")
    split(lambda g: f"imposteurs : {sum(1 for n in g.names if g.start_camp(n) == 'imposteur')}, "
                    f"neutres : {sum(1 for n in g.names if g.start_camp(n) == 'neutre')}", "Composition")
    out.append("<h3>Selon la présence d'un couple</h3>")
    split(lambda g: "avec Amoureux" if g.lovers() else "sans Amoureux", "Couple")
    return "\n".join(out)


def section_games(games):
    rows = []
    for g in games:
        imp = ", ".join(f"{n} ({role_fr(g.role(n))})" for n in g.names if g.start_camp(n) == "imposteur")
        neutral = ", ".join(f"{n} ({role_fr(g.role(n))})" for n in g.names if g.start_camp(n) == "neutre")
        rows.append([
            g.numero, esc(g.jour[8:] + "/" + g.jour[5:7] + " " + g.raw["t_debut"][11:16]), esc(g.version), esc(MAP_FR.get(g.carte, g.carte)).replace(" ", "&nbsp;"),
            len(g.names), avg(g.duree, 1) if g.duree else "—", g.n_meetings, esc(imp), esc(neutral) or "—",
            esc(g.camp), esc(g.how + (" (déduit)" if g.source == "déduit" else "")), esc(", ".join(g.winners)),
        ])
    return table(["N°", "Début", "Version", "Carte", "Joueurs", "Durée (min)", "Réunions", "Imposteurs", "Neutres", "Vainqueur", "Comment", "Gagnants"],
                 rows, "« Déduit » : la raison de fin n'était pas dans les journaux, elle est déduite du résumé (qui est vivant, tâches finies).",
                 first_left=False, text_cols=(3, 7, 8, 9, 10, 11))


STYLE = """
:root{--bg:#fbfaf7;--fg:#22252b;--muted:#6b7078;--line:#dfdcd4;--head:#f1eee6;--accent:#8a3324}
@media (prefers-color-scheme:dark){:root{--bg:#1b1d21;--fg:#e8e6e1;--muted:#a0a4ab;--line:#3a3d44;--head:#25282e;--accent:#e39a86}}
*{box-sizing:border-box}
body{margin:0;background:var(--bg);color:var(--fg);font:15px/1.5 "Segoe UI",system-ui,sans-serif}
main{max-width:1240px;margin:0 auto;padding:32px 24px 64px}
h1{font-size:28px;margin:0 0 4px}
h2{font-size:21px;margin:44px 0 6px;padding-top:14px;border-top:2px solid var(--accent)}
h3{font-size:16px;margin:26px 0 8px}
h3 small{font-weight:400;color:var(--muted)}
p{max-width:78ch}
.lead{color:var(--muted);margin:0 0 18px}
.note{color:var(--muted);font-size:13px;margin:6px 0 0}
.scroll{overflow-x:auto;border:1px solid var(--line);border-radius:6px}
table{border-collapse:collapse;width:100%;font-variant-numeric:tabular-nums;font-size:14px}
th,td{padding:6px 10px;text-align:right;border-bottom:1px solid var(--line);vertical-align:top}
th{background:var(--head);font-weight:600;font-size:12.5px;line-height:1.25;vertical-align:bottom}
td.l,th:first-child{text-align:left}
td{white-space:nowrap}
td.l{font-weight:600}
td.wrap{white-space:normal;text-align:left}
th.t{text-align:left}
table.fiche th{text-align:left;width:30%;font-size:inherit;vertical-align:top;border-bottom:1px solid var(--line)}
table.fiche td{text-align:left;white-space:normal}
table.fiche tr:last-child th{border-bottom:0}
tbody tr:last-child td{border-bottom:0}
td small{color:var(--muted)}
ul{max-width:78ch;padding-left:20px}
/* Impression et PDF : A4 couché, tableaux entiers dans la largeur, couleurs claires. */
@page{size:A4 landscape;margin:11mm 10mm}
@media print{
:root{--bg:#fff;--fg:#1c1e22;--muted:#5a5f66;--line:#cfccc4;--head:#efece4;--accent:#8a3324}
*{-webkit-print-color-adjust:exact;print-color-adjust:exact}
body{font-size:10.5px}
main{max-width:none;padding:0}
h1{font-size:20px}
h2{font-size:15px;margin:20px 0 4px;padding-top:8px;break-after:avoid}
h2.page{break-before:page;margin-top:0}
h3{font-size:12px;margin:12px 0 5px;break-after:avoid}
p,ul{max-width:none}
.scroll{overflow:visible;border:0;border-radius:0;break-inside:avoid}
table{font-size:9px;border:1px solid var(--line)}
th{font-size:8.5px}
th,td{padding:3px 5px}
td.wrap{min-width:0}
tr{break-inside:avoid}
.note{font-size:8.5px;margin-top:3px}
}
"""


def build(games, dropped, checks):
    unity_games = [g for g in games if g.has_unity]
    days = sorted({g.jour for g in games})
    period = " et ".join(f"{d[8:]}/{d[5:7]}/{d[:4]}" for d in days)
    deduced = sum(1 for g in games if g.source == "déduit")
    parts = [
        "<!DOCTYPE html><html lang='fr'><head><meta charset='utf-8'>",
        "<meta name='viewport' content='width=device-width,initial-scale=1'>",
        "<title>Projet Mogus — statistiques des parties</title>", f"<style>{STYLE}</style></head><body><main>",
        "<h1>Projet Mogus — statistiques des parties</h1>",
        f"<p class='lead'>{len(games)} parties à plusieurs, {period}, hors mode Surprise.</p>",
        "<h2>Vue d'ensemble</h2>", section_overview(games, dropped, unity_games),
        "<h2>À savoir avant de lire</h2><ul>",
        "<li>Peu de parties : chaque pourcentage est suivi de son décompte. En dessous d'une dizaine de parties, c'est une anecdote, pas une tendance.</li>",
        f"<li>Buzz, signalements, sabotages, réparations et évents ne sont connus que pour les {len(unity_games)} parties du 26 décembre : "
        "ils viennent du journal Unity de l'hôte, que le jeu écrase au deuxième lancement suivant.</li>",
        f"<li>Raison de fin : lue dans les journaux pour {len(games) - deduced} parties, déduite du résumé pour {deduced}.</li>",
        "<li>Le mod a changé d'une séance à l'autre (voir les versions ci-dessus) : certaines règles ne sont pas les mêmes dans toutes les parties, "
        "par exemple la victoire des Amoureux.</li>",
        "<li>La durée va du début de la partie à l'écran de fin, introduction et réunions comprises.</li>",
        "<li>Ni les votes ni les heures des évènements ne sont dans les journaux : pas de justesse des votes, pas de délai avant un meurtre ou une découverte.</li>",
        "</ul>",
        "<h2 class='page'>Par joueur</h2>", section_players(games, unity_games),
        "<h2 class='page'>Par carte</h2>", section_maps(games, unity_games),
        "<h2 class='page'>Par rôle</h2>", section_roles(games, unity_games),
        "<h2>Modificateurs</h2>", section_modifiers(games),
        "<h2>Équilibrage</h2>", section_balance(games),
        "<h2 class='page'>Liste des parties</h2>", section_games(games),
    ]
    if checks:
        parts.append("<h2>Contrôles de l'extraction</h2><ul>" + "".join(f"<li>{esc(c)}</li>" for c in checks) + "</ul>")
    parts.append("</main></body></html>")
    return "\n".join(parts)


def main():
    source, output = sys.argv[1], sys.argv[2]
    min_players = int(sys.argv[3]) if len(sys.argv) > 3 else 6
    games, dropped, checks = load(source, min_players)
    Path(output).write_text(build(games, dropped, checks), encoding="utf-8")
    print(f"{len(games)} parties retenues ; écartées : {dict(dropped)}")
    print("Victoires :", dict(Counter((g.camp, g.how, g.source) for g in games)))


if __name__ == "__main__":
    main()
