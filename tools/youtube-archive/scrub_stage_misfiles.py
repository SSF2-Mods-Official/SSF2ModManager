#!/usr/bin/env python3
"""Re-review historical stage rows by the *name* in the title.

Character names (Dr Eggman, Broly, Mephiles, …) that are the mod subject
move to character. Clear stage titles stay. Pure vs/gameplay → other.
"""
from __future__ import annotations

import argparse
import json
import re
from collections import Counter
from datetime import datetime, timezone
from pathlib import Path

RESULTS = Path(__file__).resolve().parents[2] / "work" / "youtube-archive" / "historical_search" / "results.json"
TYPE_KEYS = ["character", "stage", "pack", "tools", "other", "re-upload"]

# Explicit stage language / place replacements
STAGE_EXPLICIT = re.compile(
    r"\b("
    r"stage|stages|stage\s*mod|map\s*mod|omega\s*form|"
    r"battlefield|final\s*destination|\bfd\b|training\s*room|"
    r"break\s+the\s+targets|btt\b|"
    r"dream\s*land|smashville|temple|castle|zone|fortress|shrine|"
    r"sanctuary|plaza|stadium|colosseum|coliseum|dojo|dungeon|"
    r"tower|cave|cavern|jungle|forest|desert|ocean|beach|highway|"
    r"ruins|valley|bridge|station|factory|garden|palace|island|"
    r"planet|village|town|city|maze|square|courtyard|rooftop|"
    r"balcony|corridor|hideout|lab|base|crater|volcano|swamp|"
    r"battlefield|arena(?!\s+mod\b)|hijin[xk]s|phase\s*\d+"
    r")\b|"
    r"\([^)]*\bover\b[^)]*\)|"  # (over Somewhere)
    r"\bover\s+(?!fox\b|ness\b|mario\b|luigi\b|peach\b|bowser\b|yoshi\b|"
    r"link\b|zelda\b|samus\b|pikachu\b|kirby\b|falcon\b|marth\b|ike\b|"
    r"sonic\b|shadow\b|knuckles\b|tails\b|goku\b|vegeta\b|naruto\b|"
    r"sasuke\b|ichigo\b|megaman\b|mega\s*man\b|zero\b|sora\b|cloud\b|"
    r"snake\b|wario\b|ganondorf\b|falco\b|wolf\b|lucario\b|dedede\b|"
    r"meta\s*knight\b|bomberman\b|sans\b|pac-?man\b)",
    re.I,
)

# Fighter replacement only — not "over Shadow Moses Island" / "Yoshi's Island"
_PLACE_AFTER = (
    r"moses|island|fortress|castle|temple|town|city|land|zone|hill|plant|"
    r"ocean|shrine|factory|planet|train|room|stadium|jungle|cave|bridge|"
    r"woods|forest|mountain|valley|plaza|hall|tower|lab|base"
)
OVER_FIGHTER = re.compile(
    r"\bover\s+("
    r"fox|ness|mario|luigi|peach|bowser|yoshi|donkey\s*kong|dk|"
    r"link|zelda|samus|pikachu|jigglypuff|kirby|falcon|captain\s*falcon|"
    r"ice\s*climbers|marth|roy|ike|meta\s*knight|dedede|pit|zero\s*suit|"
    r"snake|sonic|shadow|knuckles|tails|ivysaur|charizard|squirtle|"
    r"pokemon\s*trainer|lucario|toon\s*link|wolf|wario|olimar|rob|sheik|"
    r"ganondorf|falco|diddy|lucas|black\s*mage|lloyd|sora|ichigo|naruto|"
    r"sasuke|goku|vegeta|megaman|mega\s*man|bomberman|chibi|pac-?man|"
    r"sans|zero|bandicoot|kratos|dante|vergil|bandana"
    rf")(?!\s*'s\b)(?!\s+(?:{_PLACE_AFTER})\b)",
    re.I,
)

STAGE_HARD = re.compile(
    r"\b(stages?|stage\s*mod|map\s*mod|omega\s*form|break\s+the\s+targets|"
    r"final\s*destination|\bfd\b|battlefield|training\s*room|"
    r"fourside|onett|mute\s*city|corneria|norfair|brinstar|shadow\s*moses|"
    r"spirit\s*train|yoshi'?s?\s+island|dream\s*land|smashville|"
    r"pokemon\s*stadium|flat\s*zone|hyrule|distant\s*planet|"
    r"wily\s*fortress|chaos\s*shrine|planet\s*namek|sand\s*ocean|"
    r"bomb\s*factory|hueco\s*mundo|tower\s*of\s*salvation|"
    r"green\s*hill|chemical\s*plant|sky\s*sanctuary"
    r")\b|"
    r"\([^)]*\bover\b[^)]+\)",
    re.I,
)

# Character / person names that are mods when they are the subject
CHAR_NAME = re.compile(
    r"(?i)\b("
    # Smash / Nintendo
    r"mario|luigi|peach|daisy|rosalina|bowser|yoshi|wario|waluigi|"
    r"donkey\s*kong|diddy|fox|falco|wolf|pikachu|jigglypuff|pichu|"
    r"samus|zero\s*suit|link|toon\s*link|zelda|sheik|ganondorf|"
    r"kirby|meta\s*knight|king\s*dedede|dedede|pit|palutena|"
    r"marth|ike|roy|lucina|robin|corrin|chrom|snake|sonic|"
    r"megaman|mega\s*man|pac-?man|ro[bB]|olimar|villager|isabelle|"
    r"lucario|greninja|incineroar|joker|hero|banjo|terry|byleth|"
    r"min\s*min|steve|sephiroth|pyra|mythra|kazuya|sora|"
    # Sonic cast (incl. Eggman)
    r"dr\.?\s*eggman|eggman|robotnik|tails|knuckles|amy|shadow|silver|"
    r"blaze|rouge|omega|vector|espio|charmy|cream|big\s+the\s+cat|"
    r"metal\s*sonic|mephiles|nazo|seelkadoom|shadic|infinite|"
    r"sonic\.?\s*exe|exe|fleetway|scourge|lipstick|"
    r"classic\s*sonic|modern\s*sonic|hyper\s*sonic|super\s*sonic|"
    r"jackal|jack\b|lilac|carol|milla|"
    # DBZ
    r"goku|vegeta|gohan|goten|trunks|broly|frieza|freezer|cell|buu|"
    r"jiren|beerus|whis|goku\s*black|black\s*goku|vegito|gogeta|"
    r"bardock|raditz|nappa|piccolo|tien|krillin|yamcha|"
    # Naruto
    r"naruto|sasuke|sakura|kakashi|itachi|gaara|rock\s*lee|lee\b|"
    r"neji|hinata|shikamaru|jiraiya|orochimaru|madara|obito|"
    r"kimimaro|kisame|deidara|pain|sag[ea]\s*naruto|"
    # Bleach / others
    r"ichigo|rukia|aizen|ulquiorra|grimmjow|kenpachi|byakuya|"
    r"urahara|kisuke|orihime|chad|ishida|"
    # One Piece
    r"luffy|zoro|sanji|nami|usopp|chopper|robin|franky|brook|law|"
    r"ace\b|shanks|mihawk|"
    # FF / Kingdom Hearts / anime
    r"cloud|tifa|barret|aerith|sephiroth|zack|vincent|"
    r"sora|roxas|riku|kairi|donald|goofy|"
    r"asriel|frisk|chara|sans|papyrus|undyne|alphys|toriel|asgore|"
    r"jevil|spamton|kris|susie|ralsei|berdly|"
    r"dante|vergil|nero|trish|lady|"
    r"bayonetta|jeanne|"
    r"guts|griffith|casca|"
    r"hiei|yusuke|kuwabara|kurama|sensui|"
    r"kenshin|shishio|"
    r"ben\s*10|ben\s*tennyson|fourarms|heatblast|"
    r"danny\s*phantom|"
    r"hat\s*kid|bow\s*kid|"
    r"peppino|noise\b|fake\s*pep|"
    r"huggy\s*wuggy|poppy|"
    r"shaggy|scooby|"
    r"miku|hatsune|"
    r"blossom|buttercup|bubbles|"
    r"kusanagi|iori|kyo|"
    r"zero\b|x\b|megaman\s*x|megaman\s*zero|axi[ls]|sigma|"
    r"bomberman|black\s*mage|lloyd|crono|frog\b|"
    r"spawn|doomguy|doom\s*slayer|master\s*chief|"
    r"crash|spyro|spyro|cthulhu|shovel\s*knight|shantae|"
    r"cuphead|mugman|hollow\s*knight|knight\b|"
    r"rayman|bandana\s*dee|marx|"
    r"king\s*pridemoor|pridemoor|"
    r"madotsuki|yume\s*nikki|"
    r"green\s*goblin|duende\s*verde|"
    r"jin\b|kazama|"
    r"tanjiro|nezuko|zenitsu|"
    r"katara|aang|zuko|"
    r"chun-?li|ryu\b|ken\b|"
    r"yugi|kaiba|"
    r"gon\b|killua|"
    r"kaneki|tokyo\s*ghoul"
    r")\b",
)

CHAR_STRONG = re.compile(
    r"\b(character|moveset|costume|recolor|echo\s*fighter|"
    r"playable|char\s*mod|custom\s+moveset)\b|"
    r"\blink\s*posts?\s*:|"
    r"\bjoins?\s+(smash|the\s+battle)\b|"
    r"\bin\s+smash\b|"
    r"\bmod\s+reviews?\b|"
    r"\b(download|descarga)\s+(release|link)\b|"
    r"\brelease\b.*\bmod\b|"
    r"\bmod\b.*\brelease\b|"
    r"\b(char(?:a)?)\s+release\b",
    re.I,
)

VS_GAMEPLAY = re.compile(
    r"\bvs\.?\b|\bversus\b|\bgameplay\b|\bbatalla\b|\bmod\s*fight\b|"
    r"\bbest\s+of\b|\bmontage\b|\bonline\s+match\b|"
    r"\bfight!\b|\bbattle\b",
    re.I,
)

TOOLS = re.compile(
    r"\b(music|ost|theme|announcer|sfx|audio|voice|voices|voz|"
    r"how\s+to\s+(mod|install|download)|como\s+(descargar|instalar)|"
    r"tutorial|custom\s+menu|css|framerate|fps)\b",
    re.I,
)

PACK = re.compile(
    r"\b(mod\s*packs?|stage\s*packs?|character\s*packs?|compilation|"
    r"mega\s*packs?|all\s+in\s+one|\d{2,}\s*(chars?|characters|stages|mods))\b",
    re.I,
)


def suggest(title: str) -> str:
    t = title or ""
    if PACK.search(t):
        return "pack"

    # Hard stage cues first (Working stage list only — keep real stages)
    if STAGE_HARD.search(t) and not OVER_FIGHTER.search(t):
        return "stage"
    if STAGE_EXPLICIT.search(t) and not OVER_FIGHTER.search(t):
        if not re.search(r"\b(character|moveset|costume|recolor)\b", t, re.I):
            return "stage"

    # Music / how-to only (not "voices" / "tutorial" on a character release)
    if re.search(r"\b(music\s*mod|mod\s*music|\bost\b|announcer|how\s+to\s+(mod|install|download)|css)\b", t, re.I):
        return "tools"
    if re.search(r"\b(music|theme)\b", t, re.I) and not CHAR_NAME.search(t):
        return "tools"
    # "(Sam Riegal Voice)" credits ≠ tools; bare music/sfx still tools
    if re.search(r"\([^)]*\bvoices?\b[^)]*\)", t, re.I) and re.search(
        r"\b(mod|v\d+|release|update)\b", t, re.I
    ):
        return "character"
    if TOOLS.search(t) and not CHAR_NAME.search(t):
        return "tools"

    if OVER_FIGHTER.search(t):
        return "character"

    has_char = bool(CHAR_NAME.search(t) or CHAR_STRONG.search(t))

    # Character / person name is the subject (Dr Eggman, Broly, Mephiles…)
    if has_char:
        if VS_GAMEPLAY.search(t) and not re.search(
            r"\b(download|descarga|mediafire|drive|release|released|link\s*post)\b", t, re.I
        ):
            # Named fighters but it's a match video
            if re.search(r"\b(joins?\s+(smash|the\s+battle)|mod\s+showcase|release)\b", t, re.I):
                return "character"
            return "other"
        return "character"

    if VS_GAMEPLAY.search(t) and not re.search(
        r"\b(download|descarga|mediafire|drive|release|released)\b", t, re.I
    ):
        return "other"

    return "stage"


def flatten(doc: dict) -> list[dict]:
    rows: list[dict] = []
    for mt, lst in (doc.get("byType") or {}).items():
        for e in lst or []:
            if not e or not e.get("id"):
                continue
            row = dict(e)
            if not row.get("modType"):
                row["modType"] = mt
            rows.append(row)
    return rows


def rebuild(rows: list[dict]) -> dict[str, list]:
    by: dict[str, list] = {k: [] for k in TYPE_KEYS}
    for r in rows:
        mt = str(r.get("modType") or "other").lower().strip()
        if mt not in by:
            mt = "other"
        clean = dict(r)
        clean["modType"] = mt
        by[mt].append(clean)
    return by


def is_working(row: dict) -> bool:
    return str(row.get("linkStatus") or "").lower() == "working"


def apply(rows: list[dict], samples_n: int = 25) -> tuple[list[dict], dict]:
    """Only review stage rows with Working download links."""
    moved: Counter = Counter()
    samples: dict[str, list[str]] = {}
    reviewed = 0
    kept = 0
    for r in rows:
        if str(r.get("modType") or "").lower() != "stage":
            continue
        if not is_working(r):
            continue
        reviewed += 1
        dest = suggest(r.get("title") or "")
        if dest == "stage":
            kept += 1
            continue
        r["originalModType"] = r.get("originalModType") or "stage"
        r["modType"] = dest
        note = str(r.get("notes") or "")
        tag = f"stage-review → {dest}"
        if tag not in note:
            r["notes"] = (note + (" · " if note else "") + tag).strip(" ·")
        moved[dest] += 1
        samples.setdefault(dest, [])
        if len(samples[dest]) < samples_n:
            samples[dest].append((r.get("title") or "")[:100])
    return rows, {
        "working_stages_reviewed": reviewed,
        "kept_stage": kept,
        "moved": dict(moved),
        "samples": samples,
    }


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--results", type=Path, default=RESULTS)
    ap.add_argument("--dry-run", action="store_true")
    args = ap.parse_args()
    if not args.results.exists():
        print(f"[err] missing {args.results}")
        return 1
    doc = json.loads(args.results.read_text(encoding="utf-8"))
    rows, stats = apply(flatten(doc))
    print(
        json.dumps(
            {
                "working_stages_reviewed": stats["working_stages_reviewed"],
                "kept_stage": stats["kept_stage"],
                "moved": stats["moved"],
                "samples": stats["samples"],
            },
            indent=2,
            ensure_ascii=False,
        )
    )
    if args.dry_run:
        print("[dry-run] no write")
        return 0
    doc["byType"] = rebuild(rows)
    doc["counts"] = {k: len(doc["byType"].get(k) or []) for k in TYPE_KEYS}
    doc["updatedAt"] = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    args.results.write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"[ok] wrote {args.results}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
