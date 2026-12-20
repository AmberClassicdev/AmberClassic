#!/usr/bin/env python3
"""Spell by spell: what the Riot server sends for a champion, against what our server sends.

Usage:
  GAME_DATA_ROOT=/tmp/lol150/files python3 spellcompare.py --riot <wire...> [--ours <wire...>] [--champion Elise] [--out report.md]

Wire files: one packet per line, "seconds peer channel opcode132 length hex150" (the format of trace150.wire, of
`match --wire150`, and of towire.py for replays). Lines whose hex is "-" are skipped.

What is read (1.0.0.150 layouts, see ../protocol/PROTOCOL-150.md and wirecheck.py):
  0x49 CreateHero     unit net id @5, character name @0x97       -> which unit is which champion
  0xB2 CastSpellAns   caster = packet net id, spell hash @12      -> a cast
  0x3A MissileReplication spell hash @0x68                        -> missile of a spell
  0x85 FXCreateGroup  per group: package key @0, effect hash @4   -> effect, the package names the emitting character
  0xB4 BuffAdd2       name @9, package @13, duration f32 @21, caster @25
  0xAD PlayAnimation  unit = packet net id, flags u32 @5, f32 @9, name @13 (as seen in Riot traffic)
Package key = hash of "[Character]<name><skin %02d>" (lower case, h*0x1003F + c). Elise's spider form uses EliseSpider's.

Each effect, buff, missile and animation of a champion goes to that champion's latest cast (all casts of the same
50 ms, e.g. EliseSpiderEInitial + EliseSpiderE) if it came less than --window seconds after it, otherwise to "(no cast)" (passives, attacks, auras). For each spell the report gives the
number of casts, then each name with the share of casts that brought it and the median delay after the cast.
With --ours, a name Riot sends in at least --min-share of the casts and ours never sends is flagged MISSING, a name
ours sends and Riot never sends is flagged EXTRA (only for spells both sides cast).
"""
import argparse
import json
import os
import re
import statistics
import struct
import sys
from collections import defaultdict

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'protocol'))
import wirecheck  # noqa: E402  (hash, name lists; needs GAME_DATA_ROOT)

h = wirecheck.client_hash


def name_tables(root):
    data = wirecheck.find(root, ['DATA'])
    spells, buffs, effects, owners = {}, {}, {}, {}
    folders = [(None, wirecheck.find(data, ['Spells']))]
    characters = wirecheck.find(data, ['Characters'])
    names = sorted(os.listdir(characters))
    for c in names:
        folders.append((c, wirecheck.find(characters, [c, 'Spells'])))
    for character, folder in folders:
        if not folder:
            continue
        for n in wirecheck.stems(folder, '.inibin'):
            spells.setdefault(h(n), n)
            if character:
                owners.setdefault(h(n), character)
        for n in wirecheck.listed(folder, 'lua.filelist'):
            buffs.setdefault(h(n), n)
    particle_folders = [wirecheck.find(data, ['Particles'])]
    for c in names:
        skins = wirecheck.find(characters, [c, 'Skins'])
        for s in sorted(os.listdir(skins)) if skins else []:
            particle_folders.append(wirecheck.find(skins, [s, 'Particles']))
    for folder in particle_folders:
        for list_name in ('troy.filelist', 'troybin.filelist'):
            for entry in wirecheck.raw_list(folder, list_name):
                n = entry[:-3] if entry.lower().endswith('bin') else entry
                effects.setdefault(h(n), n)
    packages = {}
    for c in names:
        for s in range(20):
            packages.setdefault(wirecheck.character_package(c, s), (c, s))
    return spells, buffs, effects, packages, owners


def cstring_at(b, at):
    end = b.find(b'\0', at)
    return b[at:end if end >= 0 else len(b)].decode('latin-1')


def animation_name(b):
    # PlayAnimation in Riot traffic: [op][net id][flags u32 @5][f32 @9][name, NUL terminated @13].
    return cstring_at(b, 13) if len(b) > 13 else None


def read_events(paths, tables, base_character):
    """Yields (path, events, conditions) per file. Events: (time, champion, kind, name), casts have kind 'cast'.
    Conditions: champion -> set of (seen as, skin), 'seen as' = 'allié' / 'ennemi' of the viewer (a spectator stream is seen from Order).

    Header lines a wire file may carry (towire.py, Trace150.cs):
      #viewer order|chaos|spectator   the recording client's team (a replay of a player) or a spectator stream
      #hero <net id> <Champion> [team order|chaos] [skin]   a unit the trace knows (our traces start after CreateHero)
    Without #viewer, the file is taken as seen by the team of its first #hero (our traces: the traced champion's seat)."""
    spells, buffs, effects, packages, owners = tables
    for path in paths:
        units, heroes = {}, {}
        events = []
        viewer = None
        default_owner = None  # our traces: effects and buffs sent with package key 0 go to the traced champion
        lines = open(path).read().splitlines()
        # A unit that casts a spell of a character's Spells folder is that character (first pass), unless CreateHero
        # or a #hero line says otherwise.
        for line in lines:
            parts = line.split()
            if len(parts) == 6 and parts[2] == '3' and parts[5].startswith(('B2', 'b2')) and len(parts[5]) >= 32:
                b = bytes.fromhex(parts[5])
                owner = owners.get(struct.unpack_from('<I', b, 12)[0])
                if owner:
                    units.setdefault(struct.unpack_from('<I', b, 1)[0], base_character(owner))
        for line in lines:
            parts = line.split()
            if len(parts) >= 2 and parts[0] == '#viewer':
                viewer = parts[1]
                continue
            if len(parts) >= 3 and parts[0] == '#hero':
                netid = int(parts[1], 0)
                units[netid] = base_character(parts[2])
                default_owner = default_owner or units[netid]
                team = parts[3] if len(parts) > 3 else None
                skin = int(parts[4]) if len(parts) > 4 else None
                heroes[netid] = (units[netid], team, skin)
                if viewer is None and team:
                    viewer = team
                continue
            if len(parts) != 6 or parts[5] == '-' or parts[2] != '3':
                continue
            try:
                t = float(parts[0])
                b = bytes.fromhex(parts[5])
            except ValueError:
                continue
            if not b:
                continue
            op = b[0]
            try:
                if op == 0x49 and len(b) == 200:
                    # CreateHero: unit @5, team u8 @15 (1 order, 0 chaos), skin u32 @19, summoner @23, character @0x97.
                    netid = struct.unpack_from('<I', b, 5)[0]
                    units[netid] = base_character(cstring_at(b, 0x97))
                    heroes[netid] = (units[netid], 'order' if b[15] == 1 else 'chaos', struct.unpack_from('<I', b, 19)[0])
                elif op == 0xB2 and len(b) >= 16:
                    who = units.get(struct.unpack_from('<I', b, 1)[0])
                    if who:
                        sh = struct.unpack_from('<I', b, 12)[0]
                        events.append((t, who, 'cast', spells.get(sh, f'0x{sh:08X}')))
                elif op == 0x3A and len(b) >= 0x6C:
                    # MissileReplication: cast info @0x66, spell hash @0x68, caster net id @0x75 (checked on Riot traffic).
                    sh = struct.unpack_from('<I', b, 0x68)[0]
                    caster = units.get(struct.unpack_from('<I', b, 0x75)[0]) if len(b) >= 0x79 else None
                    events.append((t, caster, 'missile', spells.get(sh, f'0x{sh:08X}')))
                elif op == 0x85 and len(b) >= 6:
                    at = 6
                    for _ in range(b[5]):
                        pkg, eh = struct.unpack_from('<II', b, at)
                        owner = packages.get(pkg)
                        who = base_character(owner[0]) if owner else (default_owner if pkg == 0 else None)
                        events.append((t, who, 'effect', effects.get(eh, f'0x{eh:08X}')))
                        at += 19 + 56 * b[at + 18]
                elif op == 0xB4 and len(b) == 29:
                    nh, pkg = struct.unpack_from('<II', b, 9)
                    owner = packages.get(pkg)
                    caster = units.get(struct.unpack_from('<I', b, 25)[0])
                    who = caster or (base_character(owner[0]) if owner else (default_owner if pkg == 0 else None))
                    events.append((t, who, 'buff', buffs.get(nh, f'0x{nh:08X}')))
                elif op == 0xAD:
                    who = units.get(struct.unpack_from('<I', b, 1)[0])
                    name = animation_name(b)
                    if who and name:
                        events.append((t, who, 'anim', name))
            except (struct.error, IndexError):
                continue
        conditions = defaultdict(set)
        for champion, team, skin in heroes.values():
            # The spectator stream is seen from Order (Galio E: Order gets galio_windTunnel_rune, Chaos the _team_red one).
            if viewer == 'spectator':
                viewer = 'order'
            if viewer and team:
                seen = 'allié' if team == viewer else 'ennemi'
            else:
                seen = '?'
            conditions[champion].add((seen, skin))
        yield path, events, conditions


def profile(paths, tables, champions, window, base_character, seen_as=None, skin=None, games=None):
    """champion -> spell -> {'casts': n, 'names': {(kind, name): [delays]}}. With seen_as / skin, a champion counts in a file
    only when it is there once, seen that way, with that skin. games (dict) collects champion -> condition -> files."""
    out = defaultdict(lambda: defaultdict(lambda: {'casts': 0, 'names': defaultdict(list)}))
    for path, events, conditions in read_events(paths, tables, base_character):
        for champion, conds in conditions.items():
            if games is not None:
                for cond in conds:
                    games.setdefault(champion, defaultdict(int))[cond] += 1
        def kept(who):
            if seen_as is None and skin is None:
                return True
            conds = conditions.get(who)
            if not conds or len(conds) != 1:
                return False
            s, k = next(iter(conds))
            return (seen_as is None or s == seen_as) and (skin is None or k == skin)
        last = {}
        for t, who, kind, name in sorted(events, key=lambda e: e[0]):
            if not who or (champions and who not in champions) or not kept(who):
                continue
            if kind == 'cast':
                # Casts of one champion within 50 ms are one group (EliseSpiderEInitial + EliseSpiderE): what follows goes to each.
                group = last.get(who)
                if group and t - group[-1][0] <= 0.05:
                    group.append((t, name))
                else:
                    last[who] = [(t, name)]
                out[who][name]['casts'] += 1
                continue
            group = last.get(who)
            if group and t - group[0][0] <= window:
                for start, spell in dict.fromkeys(group):
                    out[who][spell]['names'][(kind, name)].append(t - start)
            else:
                out[who]['(no cast)']['names'][(kind, name)].append(0.0)
    return out


def patch151(path):
    """Champion lines of the 1.0.0.151 notes: {letters-only lower name: [lines]}; None when the dump is not there."""
    try:
        text = json.load(open(path))['V1.0.0.151']['text']
    except (OSError, KeyError, ValueError):
        return None
    out, current = defaultdict(list), None
    for line in text.splitlines():
        # New skins of the patch ({{csi|Darius|Bioforge Darius}}): their effects and animations are not in the 150 client.
        for champion, skin in re.findall(r"\{\{csi\|([^|}]+)\|([^|}]+)", line):
            out[re.sub(r'[^a-z]', '', champion.lower())].append(f'Nouveau skin en 151 : {skin} (ses effets et animations ne sont pas du 150)')
        m = re.match(r"\{\{ci\|([^|}]+)", line)
        if m:
            current = re.sub(r'[^a-z]', '', m.group(1).lower())
            continue
        if line.startswith('='):
            current = None
        elif current and line.strip():
            out[current].append(line.strip())
    return out


ALIASES = {'monkeyking': 'wukong'}


def lines_for(who, riot, riot151, ours, min_share, min_show, notes):
    lines = [f'## {who}', '']
    if notes is not None:
        key = re.sub(r'[^a-z]', '', who.lower())
        changed = notes.get(ALIASES.get(key, key))
        if changed:
            lines += ['Notes 1.0.0.151 pour ce champion (ne pas importer) :'] + [f'> {x}' for x in changed] + ['']
        else:
            lines += ['Notes 1.0.0.151 : aucun changement pour ce champion.', '']
    sides = [(label, data) for label, data in (('Riot 150', riot), ('Riot 151', riot151), ('nous', ours)) if data is not None]
    spells = sorted(set().union(*(set(d.get(who, {})) for _, d in sides)))
    for spell in spells:
        rows = {label: d.get(who, {}).get(spell) for label, d in sides}
        casts = {label: (r['casts'] if r else 0) for label, r in rows.items()}
        lines.append(f'### {spell}  (' + ', '.join(f'{label} : {casts[label]} lancements' for label, _ in sides) + ')')
        keys = sorted(set().union(*(set(r['names']) for r in rows.values() if r)))
        for key in keys:
            got = {label: (rows[label]['names'].get(key, []) if rows[label] else []) for label, _ in sides}

            def cell(d, n):
                if not d:
                    return '-'
                share = f'{len(d)}' if spell == '(no cast)' else f'{min(len(d), n)}/{n}'
                return f'{share} à {statistics.median(d):.2f} s'
            r150, r151, o = got.get('Riot 150', []), got.get('Riot 151', []), got.get('nous', [])
            rc, oc = casts.get('Riot 150', 0), casts.get('nous', 0)
            flag = ''
            if r151 and not r150:
                flag += '  *vu seulement en 151*'
            if ours is not None and spell != '(no cast)' and oc:
                if rc and r150 and not o and len(r150) >= min_share * rc:
                    flag += '  **MANQUE chez nous**'
                elif o and not r150 and not r151 and (rc or casts.get('Riot 151', 0)):
                    flag += '  **EN TROP chez nous**'
                elif o and not r150 and r151:
                    flag += '  **chez nous, Riot seulement en 151**'
            if '**' not in flag and spell != '(no cast)' and all(len(got[label]) < min_show * max(casts[label], 1) for label, _ in sides):
                continue
            lines.append(f'- {key[0]} `{key[1]}` : ' + ' ; '.join(f'{label} {cell(got[label], casts[label])}' for label, _ in sides) + flag)
        lines.append('')
    return lines


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('--riot', nargs='+', required=True, help='Riot wire files of 1.0.0.150 (and 1501)')
    ap.add_argument('--riot151', nargs='*', default=[], help='Riot wire files of 1.0.0.151: same protocol, but 151 changed the game')
    ap.add_argument('--patch-notes', default='/mnt/project-files/150/notes/wiki-2012/patches-132-152.json',
                    help='wiki dump of the patch notes; the 1.0.0.151 lines of each champion are printed with it')
    ap.add_argument('--ours', nargs='*')
    ap.add_argument('--champion', action='append')
    ap.add_argument('--seen-as', choices=['allié', 'ennemi'],
                    help='Riot files: keep a champion only where it is seen this way, ally or enemy of the recording player (a spectator '
                         'stream is seen from Order); team-coloured effects (_red, _green, _enemy) depend on it')
    ap.add_argument('--skin', type=int, help='Riot files: keep a champion only where it wears this skin (CreateHero)')
    ap.add_argument('--window', type=float, default=4.0)
    ap.add_argument('--min-share', type=float, default=0.5)
    ap.add_argument('--min-show', type=float, default=0.1, help='hide names seen in fewer casts than this share on both sides')
    ap.add_argument('--out')
    a = ap.parse_args()
    root = os.environ.get('GAME_DATA_ROOT')
    if not root:
        sys.exit('GAME_DATA_ROOT must point to the 150 game files')
    tables = name_tables(root)
    # Forms and pets count as their champion (EliseSpider -> Elise, Nidalee_Cougar -> Nidalee...).
    forms = {'EliseSpider': 'Elise', 'EliseSpiderling': 'Elise', 'Nidalee_Cougar': 'Nidalee', 'OriannaNoBall': 'Orianna',
             'ZyraThornPlant': 'Zyra', 'ZyraGraspingPlant': 'Zyra', 'MalzaharVoidling': 'Malzahar'}
    base = lambda n: forms.get(n, n)
    champions = set(a.champion) if a.champion else None
    games = {}
    riot = profile(a.riot, tables, champions, a.window, base, a.seen_as, a.skin, games)
    riot151 = profile(a.riot151, tables, champions, a.window, base, a.seen_as, a.skin, games) if a.riot151 else None
    ours = profile(a.ours, tables, champions, a.window, base) if a.ours else None
    notes = patch151(a.patch_notes)
    who_list = sorted(champions or set(riot) | set(riot151 or {}) | set(ours or {}))
    lines = ['# Sorts : serveur Riot contre notre serveur', '',
             f'Riot 150 : {len(a.riot)} fichier(s). Riot 151 : {len(a.riot151)} fichier(s). Nous : {len(a.ours) if a.ours else 0} fichier(s). '
             f'Fenêtre {a.window} s après un lancement.', '',
             'Le 151 a changé le jeu (Zed, équilibrage, objets, skins) : ce qui est marqué « vu seulement en 151 » ne vaut pas pour le 150 sans autre preuve '
             '(cela peut aussi venir du peu de parties 150 : 4 replays, dont 3 vus par un joueur).',
             'Un missile (MissileReplication) n\'est pas envoyé au client du lanceur : dans un replay joueur, ses propres missiles manquent.',
             'MANQUE / EN TROP ne se jugent que sur le 150.', '']
    for who in who_list:
        block = lines_for(who, riot, riot151, ours, a.min_share, a.min_show, notes)
        seen = games.get(who, {})
        if seen:
            block[2:2] = ['Parties Riot (vu comme, skin) : ' + ', '.join(
                f'{s} skin {k} : {n}' for (s, k), n in sorted(seen.items(), key=lambda x: (str(x[0][0]), str(x[0][1])))) +
                f'. Filtre : vu comme {a.seen_as or "tous"}, skin {a.skin if a.skin is not None else "tous"}.', '']
        lines += block
    text = '\n'.join(lines) + '\n'
    if a.out:
        open(a.out, 'w').write(text)
    else:
        sys.stdout.write(text)


if __name__ == '__main__':
    main()
