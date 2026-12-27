"""Extrait les parties jouées des journaux de l'hôte et les écrit en JSON.

Trois journaux sont croisés, parce qu'aucun ne dit tout :
- ProjetMogus-decisions.log (daté) : carte, tirage des rôles, résumé de fin de partie ;
- LogOutput.log de BepInEx (non daté) : ordre des morts et des réunions, actions de rôle ;
- Player.log d'Unity chez l'hôte (non daté, gardé pour les deux derniers lancements seulement) :
  signalements, réunions d'urgence, sabotages, réparations, évents, tâches, raison de fin.

Les journaux non datés sont rattachés aux parties par leur ordre, puis contrôlés (mêmes joueurs,
même nombre de morts). Tout écart est écrit dans la clé « controles » du JSON.

Usage : python extraire.py <dossier des journaux> <sortie.json> [pseudo de l'hôte]
Le dossier contient ProjetMogus-decisions.log, LogOutput.log et, s'ils existent, Player-prev.log
et Player.log (dans cet ordre de jeu).
"""
import json
import re
import sys
from collections import Counter
from datetime import datetime
from pathlib import Path

ENTRY = re.compile(r"^\[(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)\] (.*)$")
CAMPS = {"imposteur": "imposteur", "neutre": "neutre", "équipier": "équipier"}
ARROW = " → "


def read_lines(path):
    return Path(path).read_text(encoding="utf-8", errors="replace").splitlines()


# ---------------------------------------------------------------------------------------------
# 1. Historique des décisions
# ---------------------------------------------------------------------------------------------

def parse_decisions(path):
    entries = []
    for line in read_lines(path):
        m = ENTRY.match(line)
        if m:
            entries.append({"time": m.group(1), "head": m.group(2), "body": []})
        elif entries:
            entries[-1]["body"].append(line)

    games, game = [], None
    for entry in entries:
        head, body = entry["head"], entry["body"]
        if head.startswith("Tirage de la carte"):
            game = {"t_tirage": entry["time"], "surprise": False, "joueurs": [], "resume": None}
            games.append(game)
        if game is None:
            continue
        if head.startswith("Surprise : réglage coché"):
            game["surprise"] = True
        elif head.startswith("Tirage des rôles par camp"):
            game["t_roles"] = entry["time"]
            for line in body:
                m = re.match(r"^\s{4}(.+) : (.+) \((imposteur|neutre|équipier)\)$", line)
                if m:
                    game["joueurs"].append({"nom": m.group(1), "role": m.group(2), "camp": m.group(3)})
                m = re.match(r"^\s+Réglages : (\d+) rôle\(s\) d'équipier, (\d+) rôle\(s\) neutre\(s\), (\d+) rôle", line)
                if m:
                    game["reglage_roles"] = {"equipier": int(m.group(1)), "neutre": int(m.group(2)), "imposteur": int(m.group(3))}
        elif head.startswith("Carte jouée : "):
            game["carte"] = head[len("Carte jouée : "):].rstrip(".")
            game["t_debut"] = entry["time"]
        elif head.startswith("Résumé de fin de partie"):
            if game["resume"] is None:  # écrit deux fois dans certaines versions : le premier suffit
                game["t_fin"] = entry["time"]
                game["resume"] = [parse_summary_line(line) for line in body if line.strip()]
    return games


SUMMARY = re.compile(
    r"^  (?P<nom>.+?) \((?P<etat>vivant|mort)\) : (?P<roles>[^,(]+?)"
    r"(?: \((?P<mods>[^)]*)\))?(?:, tâches (?P<fait>\d+)/(?P<total>\d+))?(?:, (?P<mort>.*))?$"
)


def parse_summary_line(line):
    m = SUMMARY.match(line)
    if not m:
        return {"brut": line}
    death = m.group("mort")
    cause, by = None, None
    if death:
        for pattern, key in (
            (r"^killed by (.+)$", "tué"), (r"^voted out$", "éjecté"), (r"^burned by (.+)$", "brûlé"),
            (r"^burned$", "brûlé"), (r"^tried to rob an innocent$", "vol raté"), (r"^guessed wrong$", "devinette ratée"),
            (r"^guessed by (.+)$", "deviné"), (r"^role stolen by (.+)$", "rôle volé"), (r"^role stolen$", "rôle volé"),
            (r"^did not outlive (.+)$", "chagrin"), (r"^blew up with (.+)'s bomb$", "bombe"), (r"^shot an innocent$", "tir raté"),
            (r"^disconnected$", "déconnecté"),
        ):
            d = re.match(pattern, death)
            if d:
                cause, by = key, (d.group(1) if d.groups() else None)
                break
        else:
            cause = "autre : " + death
    return {
        "nom": m.group("nom"),
        "vivant": m.group("etat") == "vivant",
        "roles": m.group("roles").split(ARROW),
        "modificateurs": [x.strip() for x in m.group("mods").split(",")] if m.group("mods") else [],
        "taches": [int(m.group("fait")), int(m.group("total"))] if m.group("fait") else None,
        "mort": cause,
        "par": by,
    }


# ---------------------------------------------------------------------------------------------
# 2. Journal BepInEx
# ---------------------------------------------------------------------------------------------

MOD_LINE = re.compile(r"^\[\w+\s*:ProjetMogus\] (.*)$")
ANY_PREFIX = re.compile(r"^\[\w+\s*:\s*[^\]]+\] ")


def parse_bepinex(path):
    """Découpe par « Rôles attribués » : un bloc par partie, avec ses lignes du mod dans l'ordre."""
    games, game, in_roles, version = [], None, False, None
    for line in read_lines(path):
        v = re.match(r"^\[\w+\s*:\s*BepInEx\] Loading \[ProjetMogus ([^\]]+)\]", line)
        if v:
            version = v.group(1)
        m = MOD_LINE.match(line)
        if m:
            text = m.group(1)
            in_roles = text.startswith("Rôles attribués")
            if in_roles:
                game = {"joueurs": [], "lignes": [], "fini": False, "version": version}
                games.append(game)
            elif game is not None and not game["fini"]:
                if text.startswith("Résumé de fin de partie"):
                    game["fini"] = True
                else:
                    game["lignes"].append(text)
            elif game is not None and text.startswith("Mort sans camp :"):
                game["lignes"].append(text)  # écrite après le résumé : elle porte la raison de fin
        elif ANY_PREFIX.match(line):
            in_roles = False
        elif in_roles and game is not None:
            r = re.match(r"^  (.+) : (.+) \((imposteur|neutre|équipier)\)$", line)
            if r:
                game["joueurs"].append({"nom": r.group(1), "role": r.group(2), "camp": r.group(3)})
    return games


def name_group(names):
    return "(" + "|".join(re.escape(n) for n in sorted(names, key=len, reverse=True)) + ")"


def mod_events(lines, names):
    """Lignes du mod -> évènements. Seules les actions annoncées à tous les joueurs sont retenues."""
    n = name_group(names)
    table = [
        ("mort", rf"^Résumé : mort de {n} notée : (\w+)(?:, par {n})?\.$", ("victime", "cause", "par")),
        ("reunion_debut", r"^Poseur de bombe : réunion annoncée par le jeu", ()),
        ("reunion_fin", r"^Poseur de bombe : la manche reprend", ()),
        ("arrosage", rf"^Pyromane : {n} est arrosé ;", ("cible",)),
        ("feu", rf"^Pyromane : {n} allume le feu", ("auteur",)),
        ("corps_mange", rf"^Vautour : {n} mange le corps de {n}, qui disparaît", ("auteur", "cible")),
        ("bouclier", rf"^Médecin : {n} pose son bouclier sur {n} ;", ("auteur", "cible")),
        ("bouclier_arrete", rf"^Médecin : le bouclier de {n} arrête un meurtre de {n} ;", ("cible", "auteur")),
        ("menottes", rf"^Adjoint : {n} menotte {n} en secret", ("auteur", "cible")),
        ("promotion", rf"^Adjoint : {n} devient Shérif", ("auteur",)),
        ("echange", rf"^Échangeur : {n} confirme l'échange des votes de {n} et {n}, appliqué", ("auteur", "cible", "cible2")),
        ("vote_double", rf"^Maire : le vote de {n} \((blanc|contre {n})\) compte double", ("auteur", "vote", "cible")),
        ("piege", rf"^Trappeur : piège n° \d+ posé par {n} en", ("auteur",)),
        ("piege_pris", rf"^Trappeur : {n} marche sur le piège", ("cible",)),
        ("portail", rf"^Faiseur de portails : portail \d+ sur \d+ posé par {n} en", ("auteur",)),
        ("portail_passage", rf"^Faiseur de portails : {n} passe par les portails", ("auteur",)),
        ("corps_traine", rf"^Croque-mort : {n} saisit le cadavre de {n} en", ("auteur", "cible")),
        ("corps_cache_event", rf"^Croque-mort : {n} entre dans un évent avec le cadavre de {n}", ("auteur", "cible")),
        ("transformation", rf"^Morphling : {n} prend l'apparence de {n} pour", ("auteur", "cible")),
        ("boite", rf"^Farceur : boîte \d+ sur \d+ posée par {n} en", ("auteur",)),
        ("lumieres_farceur", rf"^Farceur : {n} coupe les lumières", ("auteur",)),
        ("bombe", rf"^Poseur de bombe : bombe n° \d+ posée par {n} en", ("auteur",)),
        ("bombe_tue", rf"^Poseur de bombe : {n} est tué par la bombe n° \d+ de {n} \(", ("cible", "auteur")),
        ("vol", rf"^Voleur : {n} prend le rôle de {n} \((.+?)\) ;", ("auteur", "cible", "role")),
        ("devinette_ratee", rf"^Devin : {n} a visé {n} ; il s'est trompé", ("auteur", "cible")),
        ("egalite_tranchee", rf"^Départage : {n} le porte ; égalité en tête, tranchée", ("auteur",)),
        ("appat_tue", rf"^Appât : {n} \(Appât\) est tué par {n}", ("cible", "auteur")),
        ("sanglant_tue", rf"^Sanglant : {n} \(Sanglant\) est tué par {n}", ("cible", "auteur")),
        ("message_couple", rf"^Amoureux : message du couple, de {n}", ("auteur",)),
        ("victoire", rf"^(Pyromane|Vautour|Bouffon|Amoureux) : victoire annoncée pour {n}(?: et {n})?", ("camp", "gagnant", "gagnant2")),
        ("fin_raison", r"^Mort sans camp : .* \(fin de partie : (\w+)\)\.$", ("raison",)),
    ]
    compiled = [(kind, re.compile(pattern), keys) for kind, pattern, keys in table]
    events = []
    for text in lines:
        for kind, pattern, keys in compiled:
            m = pattern.match(text)
            if m:
                event = {"type": kind}
                event.update({k: v for k, v in zip(keys, m.groups()) if v is not None})
                events.append(event)
                break
    return events


# ---------------------------------------------------------------------------------------------
# 3. Journal Unity de l'hôte
# ---------------------------------------------------------------------------------------------

SABOTAGE_SYSTEMS = {
    "Electrical": "lumières", "Comms": "communications", "Reactor": "réacteur", "Laboratory": "réacteur",
    "HeliSabotage": "réacteur", "LifeSupp": "oxygène", "MushroomMixupSabotage": "champignons",
}


def parse_unity(path):
    """Découpe par « Received game start » ; rend, par partie, les évènements bruts dans l'ordre."""
    games, game = [], None
    pending = None  # ce qui ouvre la prochaine réunion : corps signalé ou bouton d'urgence
    last_vote = False
    for line in read_lines(path):
        if "Received game start" in line:
            game = {"evenements": [], "fin": None}
            games.append(game)
            pending = None
            continue
        if game is None:
            continue
        events = game["evenements"]
        m = re.match(r"^\[Gameplay\] > \[\w+\] > (.*)$", line)
        if m:
            text = m.group(1)
            if r := re.match(r"^Player (\d+) dying for reason (\w+)", text):
                events.append({"type": "mort", "id": int(r.group(1)), "raison": r.group(2)})
            elif r := re.match(r"^Reporting dead body (\d+)", text):
                pending = {"sorte": "signalement", "corps": int(r.group(1))}
            elif text.startswith("Calling emergency meeting"):
                pending = {"sorte": "urgence"}
            elif r := re.match(r"^Player (\d+) modifying system (\w+)(?: by amount (\d+))?", text):
                events.append({"type": "systeme", "id": int(r.group(1)), "systeme": r.group(2),
                               "valeur": int(r.group(3)) if r.group(3) else None})
            elif r := re.match(r"^Player (\d+) entered vent (\d+)", text):
                events.append({"type": "event_entree", "id": int(r.group(1)), "event": int(r.group(2))})
            elif r := re.match(r"^Player (\d+) completed task (\w+)", text):
                events.append({"type": "tache", "id": int(r.group(1)), "tache": r.group(2)})
            elif r := re.match(r"^Closing doors of room (\w+)", text):
                events.append({"type": "portes", "salle": r.group(1)})
            elif r := re.match(r"^Endgame for (\w+)", text):
                if game["fin"] is None:
                    game["fin"] = r.group(1)
                    events.append({"type": "fin", "raison": r.group(1)})
            last_vote = False
        elif r := re.match(r"^Opening meeting room: (.+) \(PlayerControl\)$", line):
            event = {"type": "reunion", "par": r.group(1)}
            event.update(pending or {"sorte": "inconnue"})
            events.append(event)
            pending = None
            last_vote = False
        elif line.startswith("MeetingHud:VotingComplete("):
            if not last_vote:
                events.append({"type": "vote_fini"})
            last_vote = True
    return games


def sabotages_of(events, host):
    """Regroupe les lignes « système » en sabotages, avec leur auteur et ceux qui ont touché la réparation.

    Chez l'hôte, la ligne d'un autre joueur ne porte pas de valeur ; celle de l'hôte en porte une,
    qu'elle vienne de son propre geste ou du jeu lui-même (remise en état à l'ouverture d'une
    réunion : 16). La ligne qui lance le sabotage porte une valeur de 128 ou plus, au numéro du
    saboteur pour un sabotage critique et à celui de l'hôte pour les lumières.
    """
    sabotages, current = [], None
    index = 0
    while index < len(events):
        e = events[index]
        if e["type"] == "systeme" and e["systeme"] == "Sabotage":
            kind = None
            for nxt in events[index + 1:index + 4]:
                if nxt["type"] == "portes":
                    kind = "portes"
                    break
                if nxt["type"] == "systeme" and nxt["systeme"] in SABOTAGE_SYSTEMS and nxt["valeur"] is not None \
                        and (nxt["valeur"] >= 128 or nxt["systeme"] == "MushroomMixupSabotage"):
                    kind = SABOTAGE_SYSTEMS[nxt["systeme"]]
                    current = {"sorte": kind, "systeme": nxt["systeme"], "par_id": e["id"], "reparateurs_id": [], "rang": index}
                    sabotages.append(current)
                    nxt["debut_sabotage"] = True
                    break
                if nxt["type"] in ("reunion", "fin"):
                    break
            if kind is None:
                e["sans_effet"] = True
        elif e["type"] == "systeme" and current is not None and e["systeme"] == current["systeme"] and not e.get("debut_sabotage"):
            host_reset = e["id"] == host and e["valeur"] is not None and (e["valeur"] >= 128 or (e["valeur"] == 16 and current["sorte"] in ("réacteur", "oxygène")))
            if not host_reset and e["id"] not in current["reparateurs_id"]:
                current["reparateurs_id"].append(e["id"])
        index += 1
    return [s for s in sabotages]


# ---------------------------------------------------------------------------------------------
# 3 bis. Qui est le « Player N » du journal Unity ?
# ---------------------------------------------------------------------------------------------
# Le journal Unity ne donne que des numéros de joueur, et l'ordre de la liste des rôles change
# d'une partie à l'autre. On retrouve donc chaque numéro par indices : les morts (même manche,
# même sorte), le nombre de tâches finies comparé au résumé, et les autres parties du même
# lancement (un joueur garde son numéro tant qu'il reste dans le salon).

def host_id_of(events):
    """Numéro du joueur hôte : le seul dont les gestes sur un système portent une valeur.

    Les lignes qui lancent un sabotage sont écartées : elles portent une valeur au numéro du saboteur.
    """
    sabotages_of(events, None)  # marque les lignes de début de sabotage
    valued = Counter(e["id"] for e in events if e["type"] == "systeme" and e["valeur"] is not None and not e.get("debut_sabotage"))
    if valued:
        return valued.most_common(1)[0][0]
    lights = [e["id"] for e in events if e.get("debut_sabotage") and e["systeme"] == "Electrical"]
    return lights[0] if lights else None


def id_evidence(game, host_name):
    unity, mod = game["unity"]["evenements"], game["mod"]
    summary = {line["nom"]: line for line in game["resume"] or [] if "nom" in line}
    names = game["ordre_joueurs"]
    ids = sorted({e["id"] for e in unity if "id" in e} | {e["corps"] for e in unity if "corps" in e})
    score = {i: {n: 0.0 for n in names} for i in ids}

    def segmented(events, death_type, meeting_type):
        out, seg, rank = [], 0, 0
        for e in events:
            if e["type"] == meeting_type:
                seg, rank = seg + 1, 0
            elif e["type"] == death_type:
                out.append((seg, rank, e))
                rank += 1
        return out

    # Morts : même manche et même sorte (éjection ou non) ; le rang dans la manche compte un peu.
    deaths_m = segmented(mod, "mort", "reunion_debut")
    for seg_u, rank_u, du in segmented(unity, "mort", "reunion"):
        for n in names:
            matches = [(seg_m, rank_m) for seg_m, rank_m, dm in deaths_m if dm["victime"] == n
                       and seg_m == seg_u and (du["raison"] == "Exile") == (dm["cause"] in ("Voted", "Guessed", "WrongGuess"))]
            if matches:
                score[du["id"]][n] += 6 if matches[0][1] == rank_u else 4
            else:
                score[du["id"]][n] -= 6

    # Tâches finies : le compte du journal Unity doit être celui du résumé.
    done = {}
    for e in unity:
        if e["type"] == "tache":
            done[e["id"]] = done.get(e["id"], 0) + 1
    for i in ids:
        for n in names:
            tasks = summary.get(n, {}).get("taches")
            if tasks is None:
                score[i][n] += 0.5 if done.get(i, 0) == 0 else -4
            else:
                score[i][n] += 3 if done.get(i, 0) == tasks[0] else -3

    # Camp : seul un imposteur (ou le Voleur devenu imposteur) sabote ; seuls un imposteur,
    # l'Ingénieur, le Vautour et le Voleur (selon leurs réglages) prennent un évent.
    impostors = {p["nom"] for p in game["joueurs"] if p["camp"] == "imposteur"} | {e["auteur"] for e in mod if e["type"] == "vol"}
    engineers = {p["nom"] for p in game["joueurs"] if p["role"] in ("Engineer", "Vulture", "Thief")}
    saboteurs = {e["id"] for e in unity if e["type"] == "systeme" and e["systeme"] == "Sabotage"}
    venters = {e["id"] for e in unity if e["type"] == "event_entree"}
    for i in ids:
        for n in names:
            if i in saboteurs:
                score[i][n] += 5 if n in impostors else -5
            if i in venters:
                score[i][n] += 2 if n in impostors or n in engineers else -4

    host = host_id_of(unity)
    if host is not None and host_name in names:
        for n in names:
            score[host][n] += 12 if n == host_name else -12
    return ids, names, score


def best_assignment(ids, names, score):
    """Meilleure correspondance numéro -> pseudo (chaque pseudo pris une fois), par sous-ensembles."""
    best = {0: (0.0, [])}
    for i in ids:
        nxt = {}
        for mask, (total, chosen) in best.items():
            for k, n in enumerate(names):
                if mask & (1 << k):
                    continue
                key, value = mask | (1 << k), total + score[i][n]
                if key not in nxt or value > nxt[key][0]:
                    nxt[key] = (value, chosen + [n])
        best = nxt
    total, chosen = max(best.values(), key=lambda v: v[0])
    return dict(zip(ids, chosen))


def map_ids(games, host_name):
    for g in games:
        if "unity" in g and g.get("ordre_joueurs"):
            ids, names, score = id_evidence(g, host_name)
            g["unity"]["joueur_de"] = {str(i): n for i, n in best_assignment(ids, names, score).items()}
            g["unity"]["hote_id"] = host_id_of(g["unity"]["evenements"])


def resolve_unity(game, checks):
    """Remplace les numéros par les pseudos et range réunions, sabotages, évents et tâches."""
    who = {int(i): n for i, n in game["unity"]["joueur_de"].items()}
    events = game["unity"]["evenements"]
    camp_final = {}
    for p in game["joueurs"]:
        camp_final[p["nom"]] = p["camp"]
    for e in game.get("mod", []):
        if e["type"] == "vol":
            camp_final[e["auteur"]] = "imposteur"

    bait_killers = {e["cible"]: e["auteur"] for e in game.get("mod", []) if e["type"] == "appat_tue"}
    killer_of = {e["victime"]: e.get("par") for e in game.get("mod", []) if e["type"] == "mort"}
    meetings, manche = [], 1
    for e in events:
        if e["type"] == "reunion":
            meeting = {"manche": manche, "par": e["par"], "sorte": e["sorte"]}
            if e["sorte"] == "signalement":
                body = who.get(e["corps"])
                meeting["corps"] = body
                meeting["tueur"] = killer_of.get(body)
                meeting["par_le_tueur"] = body is not None and killer_of.get(body) == e["par"]
                meeting["force_par_appat"] = body in bait_killers and bait_killers[body] == e["par"]
                if body is None or body == e["par"] or body not in killer_of:
                    checks.append(f"Partie {game['numero']} : corps signalé par {e['par']} mal identifié ({body}).")
            meetings.append(meeting)
            manche += 1

    sabotages = []
    for s in sabotages_of(events, game["unity"]["hote_id"]):
        author = who.get(s["par_id"])
        sabotages.append({"sorte": s["sorte"], "par": author, "reparateurs": [who.get(i) for i in s["reparateurs_id"]]})
        if author is not None and camp_final.get(author) != "imposteur":
            checks.append(f"Partie {game['numero']} : sabotage « {s['sorte']} » attribué à {author}, qui n'est pas imposteur.")

    vents, tasks = {}, {}
    for e in events:
        if e["type"] == "event_entree":
            vents[who.get(e["id"])] = vents.get(who.get(e["id"]), 0) + 1
        elif e["type"] == "tache":
            tasks.setdefault(who.get(e["id"]), []).append(e["tache"])
    game["reunions"] = meetings
    game["sabotages"] = sabotages
    game["events_pris"] = vents
    game["taches_finies"] = tasks
    game["fin_unity"] = game["unity"]["fin"]

    n_mod = sum(1 for e in game.get("mod", []) if e["type"] == "reunion_debut")
    if n_mod != len(meetings):
        checks.append(f"Partie {game['numero']} : {len(meetings)} réunions au journal Unity, {n_mod} au journal du mod.")


# ---------------------------------------------------------------------------------------------
# 4. Assemblage
# ---------------------------------------------------------------------------------------------

def minutes_between(a, b):
    fmt = "%Y-%m-%d %H:%M:%S"
    return round((datetime.strptime(b, fmt) - datetime.strptime(a, fmt)).total_seconds() / 60, 2)


def assemble(folder, host_name):
    folder = Path(folder)
    checks = []
    games = parse_decisions(folder / "ProjetMogus-decisions.log")
    bep = parse_bepinex(folder / "LogOutput.log")
    if len(bep) != len(games):
        checks.append(f"Journal BepInEx : {len(bep)} parties pour {len(games)} dans l'historique des décisions.")

    for index, game in enumerate(games):
        game["numero"] = index + 1
        game["jour"] = game["t_tirage"][:10]
        if "t_debut" in game and "t_fin" in game:
            game["duree_min"] = minutes_between(game["t_debut"], game["t_fin"])
        b = bep[index] if index < len(bep) else None
        if b is None:
            continue
        if not game["surprise"]:
            ours = sorted((p["nom"], p["role"]) for p in game["joueurs"])
            theirs = sorted((p["nom"], p["role"]) for p in b["joueurs"])
            if ours != theirs:
                checks.append(f"Partie {index + 1} : rôles du journal BepInEx différents de ceux de l'historique.")
        game["version"] = b["version"]
        game["ordre_joueurs"] = [p["nom"] for p in b["joueurs"]]
        game["mod"] = mod_events(b["lignes"], game["ordre_joueurs"]) if game["ordre_joueurs"] else []

    # Journal Unity : les parties des deux derniers lancements, rattachées aux dernières de l'historique.
    unity = []
    for name in ("Player-prev.log", "Player.log"):
        if (folder / name).exists():
            for g in parse_unity(folder / name):
                g["fichier"] = name
                unity.append(g)
    offset = len(games) - len(unity)
    if offset < 0:
        checks.append("Journal Unity : plus de parties que dans l'historique, rattachement abandonné.")
        unity = []
    for k, u in enumerate(unity):
        game = games[offset + k]
        deaths_u = [e for e in u["evenements"] if e["type"] == "mort"]
        deaths_m = [e for e in game.get("mod", []) if e["type"] == "mort"]
        if len(deaths_u) != len(deaths_m):
            checks.append(f"Partie {game['numero']} : {len(deaths_u)} morts au journal Unity, {len(deaths_m)} au journal du mod.")
        game["unity"] = u

    map_ids(games, host_name)
    for game in games:
        if "unity" in game and "joueur_de" in game["unity"]:
            resolve_unity(game, checks)
    return games, checks


def main():
    folder, output = sys.argv[1], sys.argv[2]
    host_name = sys.argv[3] if len(sys.argv) > 3 else None
    games, checks = assemble(folder, host_name)
    Path(output).write_text(json.dumps({"parties": games, "controles": checks}, ensure_ascii=False, indent=1), encoding="utf-8")
    print(f"{len(games)} parties écrites dans {output}")
    for check in checks:
        print("CONTRÔLE :", check)


if __name__ == "__main__":
    main()
