"""Reads the 1.0.0.132 spell scripts (building-block tables, dumped by dump.py) and works out, for every champion spell, what it does:
crowd control and its length, slows, damage, heals, shields, dashes, growing costs. Output: kb.json (one record per spell name).

Method: a symbolic walk of the blocks at a fixed rank (5 for basic spells, 3 for ultimates), with variables tracked through
BBSetVarInTable / BBMath, NextBuffVars carried into the buff scripts that BBSpellBuffAdd starts, extra spells followed through
BBSpellCast (ExtraSlots, by the champion's ExtraSpell list), and who each unit is (self, ally, enemy) followed from the variable
names, the iteration flags and the CO_SAME_TEAM / CO_DIFFERENT_TEAM branches. Ability power is evaluated at 0 and at 100 so the
AP ratio of each amount comes out too."""
import json, os, sys, copy

JSON = sys.argv[1] if len(sys.argv) > 1 else 'json'
SCRIPTS = {n[:-5].lower(): os.path.join(JSON, n) for n in os.listdir(JSON)}
# 1.0.0.150 (see README): argv 3 = the dump of the written scripts (150/scripts/Spells), which win over the shipped ones as they do in the
# server; argv 4 = the 150 game's DATA folder, for the numbers the written scripts read from the spell data at run time
# (BBGetSpellEffect, BBGetSpellCoefficient) and the spells' flags. Only the written spells are then put in the output (kb150.json).
WRITTEN = sys.argv[3] if len(sys.argv) > 3 else None
DATA = sys.argv[4] if len(sys.argv) > 4 else None
WRITTEN_NAMES = set()
if WRITTEN:
    for n in os.listdir(WRITTEN):
        SCRIPTS[n[:-5].lower()] = os.path.join(WRITTEN, n); WRITTEN_NAMES.add(n[:-5].lower())
_cache = {}
def script(name):
    key = (name or '').lower()
    if key not in SCRIPTS: return None
    if key not in _cache: _cache[key] = json.load(open(SCRIPTS[key]))
    return _cache[key]

_inibins = {}
if DATA:
    import inibin
    _index = inibin.index(DATA)
def spell_data(name, field):
    """SpellData*<field> of a spell as a number, None when the data has no number there (the compiler pads unused ranks with a boolean)."""
    key = (name or '').lower()
    if not DATA or key not in _index: return None
    if key not in _inibins: _inibins[key] = inibin.load(_index[key])
    v = _inibins[key].get(inibin.h('SpellData*' + field))
    if isinstance(v, bool): return None
    try: return float(v)
    except (TypeError, ValueError): pass
    # A number written with a stray tail in the 150 data (SyndraW's Effect4: "1.5.0000"): its leading number.
    import re
    m = re.match(r'-?\d+(\.\d+)?', str(v))
    return float(m.group(0)) if m else None

HOLD_BUFFS = {'BUFF_Stun': 'stun', 'BUFF_Net': 'root', 'BUFF_Suppression': 'suppress', 'BUFF_Silence': 'silence',
              'BUFF_Taunt': 'taunt', 'BUFF_Fear': 'fear', 'BUFF_Charm': 'charm', 'BUFF_Knockup': 'knockup', 'BUFF_Knockback': 'knockback'}
APPLY = {'BBApplyStun': 'stun', 'BBApplySilence': 'silence', 'BBApplyTaunt': 'taunt', 'BBApplyFear': 'fear', 'BBApplyRoot': 'root'}
TABLES = ('InstanceVars', 'NextBuffVars', 'CharVars', 'SpellVars', 'AvatarVars', 'WorldVars')
SPEED_STATS = ('IncPercentMovementSpeedMod', 'IncPercentMultiplicativeMovementSpeedMod')


class Ctx:
    def __init__(self, rank, ap, rel, tables, depth, champ, chain):
        self.rank, self.ap, self.rel, self.tables, self.depth, self.champ, self.chain = rank, ap, rel, tables, depth, champ, chain
        self._speed = None; self._else_rel = None; self.script = None; self.cond = False; self.counts = set()

    def fork(self):
        c = Ctx(self.rank, self.ap, dict(self.rel), {k: dict(v) for k, v in self.tables.items()}, self.depth, self.champ, self.chain)
        c.script = self.script; c.cond = self.cond; c.counts = set(self.counts)
        return c


def table(ctx, name):
    return ctx.tables.setdefault(name or '_local', {})


def num(v):
    return v if isinstance(v, (int, float)) and not isinstance(v, bool) else None


def value(ctx, p, key, default=None):
    """A parameter: XByLevel at the rank, XVar from its table, else X."""
    by = p.get(key + 'ByLevel')
    if isinstance(by, list) and by:
        return by[min(ctx.rank, len(by)) - 1]
    var = p.get(key + 'Var')
    if isinstance(var, str):
        t = table(ctx, p.get(key + 'VarTable'))
        if var in t: return t[var]
        # A variable named but never set here (InstanceVars of a buff, set by its caster): try every table.
        for tn in TABLES + ('_local',):
            if var in ctx.tables.get(tn, {}): return ctx.tables[tn][var]
        return None
    return p.get(key, default)


def src(ctx, p, prefix):
    var = p.get(prefix + 'Var')
    if isinstance(var, str):
        t = table(ctx, p.get(prefix + 'VarTable'))
        if var in t: return t[var]
        for tn in TABLES + ('_local',):
            if var in ctx.tables.get(tn, {}): return ctx.tables[tn][var]
        return None
    return p.get(prefix + 'Value')


def stat(ctx, name):
    return {'GetFlatMagicDamageMod': ctx.ap, 'GetFlatPhysicalDamageMod': 40.0, 'GetBaseAttackDamage': 80.0, 'GetArmor': 60.0,
            'GetSpellBlock': 50.0, 'GetPercentCooldownMod': 0.0, 'GetMaxHealth': 1800.0, 'GetHealth': 1200.0,
            'GetMovementSpeed': 340.0, 'GetLevel': 11.0, 'GetFlatCritChanceMod': 0.0}.get(name, 0.0)


class Out:
    def __init__(self):
        self.holds = []      # (kind, seconds, rel)
        self.slows = []      # (fraction, seconds, rel)
        self.hastes = []     # (fraction, seconds, rel)
        self.damage = []     # (amount, rel)
        self.heals = []      # (amount, rel)
        self.shields = []    # (amount, rel)
        self.mana = []       # (amount, rel): mana given (positive) or taken
        self.moves = []      # (who, kind): self dash/blink, enemy pulled/knocked
        self.cost_grows = False
        self.stealth = False
        self.channel = False


def rel_of(ctx, var):
    if not isinstance(var, str): return None
    return ctx.rel.get(var)


def run(blocks, ctx, out):
    if not isinstance(blocks, list): return
    branch_taken = False
    for b in blocks:
        if not isinstance(b, dict): continue
        f = b.get('Function'); p = b.get('Params') or {}
        sub = b.get('SubBlocks')
        if f == 'BBSetVarInTable':
            v = src(ctx, p, 'Src') if ('SrcVar' in p or 'SrcValue' in p) else None
            by = p.get('SrcValueByLevel')
            if isinstance(by, list) and by: v = by[min(ctx.rank, len(by)) - 1]
            table(ctx, p.get('DestVarTable'))[p.get('DestVar')] = v
        elif f == 'BBMath':
            a, c = num(src(ctx, p, 'Src1')), num(src(ctx, p, 'Src2'))
            op = p.get('MathOp'); r = None
            if a is not None and c is not None:
                r = {'MO_ADD': a + c, 'MO_SUBTRACT': a - c, 'MO_MULTIPLY': a * c,
                     'MO_DIVIDE': a / c if c else None, 'MO_MIN': min(a, c), 'MO_MAX': max(a, c)}.get(op)
            table(ctx, p.get('DestVarTable'))[p.get('DestVar')] = r
        elif f in ('BBGetBuffCountFromAll', 'BBGetBuffCountFromCaster', 'BBGetBuffRemainingDuration'):
            ctx.counts.add(p.get('DestVar'))
            table(ctx, p.get('DestVarTable'))[p.get('DestVar')] = 1.0
        elif f in ('BBGetStat',):
            table(ctx, p.get('DestVarTable'))[p.get('DestVar')] = stat(ctx, p.get('Stat'))
        elif f == 'BBGetTotalAttackDamage':
            table(ctx, p.get('DestVarTable'))[p.get('DestVar')] = 120.0
        elif f == 'BBGetPAROrHealth':
            fn = p.get('Function')
            table(ctx, p.get('DestVarTable'))[p.get('DestVar')] = {'GetMaxHealth': 1800.0, 'GetHealth': 1200.0, 'GetPAR': 500.0,
                                                                   'GetMaxPAR': 1000.0, 'GetHealthPercent': 0.66, 'GetPARPercent': 0.5}.get(fn, 0.0)
        elif f == 'BBGetSpellEffect':
            # The written scripts' native (BbNativeHandlers.Authored150): an effect amount at the level (the highest rank at or below it
            # that holds a number), or a SpellData field.
            name = p.get('SpellName') or ctx.script
            level = num(value(ctx, p, 'Level')) if ('Level' in p or 'LevelVar' in p) else None
            level = int(level) if level else ctx.rank
            v = None
            if isinstance(p.get('DataField'), str):
                for key in ([p['DataField'] + str(level)] if p.get('DataFieldByLevel') is True else []) + [p['DataField']]:
                    v = spell_data(name, key)
                    if v is not None: break
            else:
                effect = num(value(ctx, p, 'Effect'))
                for r in range(level, 0, -1):
                    v = spell_data(name, 'Effect%dLevel%dAmount' % (int(effect or 0), r))
                    if v is not None: break
            table(ctx, p.get('DestVarTable'))[p.get('DestVar')] = v or 0.0
        elif f == 'BBGetSpellCoefficient':
            name = p.get('SpellName') or ctx.script
            which = num(value(ctx, p, 'Coefficient')) or 1
            table(ctx, p.get('DestVarTable'))[p.get('DestVar')] = spell_data(name, 'Coefficient2' if int(which) == 2 else 'Coefficient') or 0.0
        elif f == 'BBGetLevel':
            table(ctx, p.get('DestVarTable'))[p.get('DestVar')] = 11.0
        elif f == 'BBGetSlotSpellInfo':
            if p.get('Function') == 'GetSlotSpellLevel': table(ctx, p.get('DestVarTable'))[p.get('DestVar')] = float(ctx.rank)
        elif f in ('BBIf', 'BBElseIf', 'BBElse', 'BBIfHasBuff', 'BBIfNotHasBuff', 'BBWhile', 'BBIfHasBuffOfType'):
            c = ctx.fork()
            op = p.get('CompareOp'); s1, s2 = p.get('Src1Var'), p.get('Src2Var')
            # A branch that needs a mark or a stack count on a unit (Kennen's Mark of the Storm, Xerath's Mage Chains) is conditional.
            if f in ('BBIfHasBuff', 'BBIfNotHasBuff') and rel_of(ctx, p.get('OwnerVar')) in ('enemy', 'any'): c.cond = True
            if f in ('BBIf', 'BBElseIf') and (s1 in ctx.counts or s2 in ctx.counts): c.cond = True
            if op in ('CO_SAME_TEAM', 'CO_DIFFERENT_TEAM') and isinstance(s1, str) and isinstance(s2, str):
                other = s1 if rel_of(ctx, s2) == 'self' else s2 if rel_of(ctx, s1) == 'self' else None
                if other:
                    c.rel[other] = 'ally' if op == 'CO_SAME_TEAM' else 'enemy'
                    # The matching else: the opposite side.
                    ctx._else_rel = (other, 'enemy' if op == 'CO_SAME_TEAM' else 'ally')
            elif f == 'BBElse' and getattr(ctx, '_else_rel', None):
                other, side = ctx._else_rel; c.rel[other] = side
            # A stealth check that skips the effect: "IsStealthed == true" branches are the odd case; still walked.
            run(sub, c, out)
            # Variables a branch set stay visible after it (first branch wins).
            for tn, t in c.tables.items():
                for k, v in t.items():
                    ctx.tables.setdefault(tn, {}).setdefault(k, v)
            if f != 'BBElse' and f != 'BBElseIf': pass
        elif f in ('BBForEachUnitInTargetArea', 'BBForEachUnitInTargetAreaRandom', 'BBForNClosestUnitsInTargetArea',
                   'BBForNClosestVisibleUnitsInTargetArea', 'BBForEachUnitInTargetRectangle', 'BBForEachChampion'):
            flags = p.get('Flags') or ''
            it = p.get('IteratorVar')
            c = ctx.fork()
            base = rel_of(ctx, p.get('AttackerVar')) or 'self'
            if 'AffectEnemies' in flags and 'AffectFriends' not in flags: c.rel[it] = 'enemy' if base == 'self' else 'ally'
            elif 'AffectFriends' in flags and 'AffectEnemies' not in flags: c.rel[it] = 'ally' if base == 'self' else 'enemy'
            else: c.rel[it] = 'any'
            run(sub, c, out)
        elif f == 'BBExecutePeriodically':
            run(sub, ctx, out)
        elif f == 'BBApplyDamage':
            r = rel_of(ctx, p.get('TargetVar'))
            amount = num(value(ctx, p, 'Damage', 0.0)) or 0.0
            ratio = num(value(ctx, p, 'SpellDamageRatio', 0.0)) or 0.0
            if p.get('PercentOfAttack') not in (None, 1, 1.0) and num(p.get('PercentOfAttack')):
                amount += 120.0 * num(p.get('PercentOfAttack')) * (num(p.get('PhysicalDamageRatio')) or 0.0)
            amount += ratio * ctx.ap
            out.damage.append((amount, r, p.get('DamageType')))
        elif f in APPLY:
            d = num(value(ctx, p, 'Duration', 0.0)) or 0.0
            out.holds.append((APPLY[f] + ('?' if ctx.cond else ''), d, rel_of(ctx, p.get('TargetVar'))))
        elif f == 'BBIncHealth':
            d = num(value(ctx, p, 'Delta', 0.0)) or 0.0
            if d > 0: out.heals.append((d, rel_of(ctx, p.get('TargetVar'))))
        elif f == 'BBIncPAR':
            d = num(value(ctx, p, 'Delta', 0.0)) or 0.0
            if p.get('PARType') in (None, 'PAR_MANA'): out.mana.append((d, rel_of(ctx, p.get('TargetVar'))))
        elif f == 'BBIncreaseShield':
            d = num(value(ctx, p, 'Amount', 0.0)) or 0.0
            if d > 0: out.shields.append((d, rel_of(ctx, p.get('UnitVar'))))
        elif f in ('BBMove', 'BBMoveAway'):
            who = rel_of(ctx, p.get('UnitVar'))
            out.moves.append((who, 'push' if f == 'BBMoveAway' else 'move'))
        elif f == 'BBTeleportToPosition':
            out.moves.append((rel_of(ctx, p.get('OwnerVar')), 'blink'))
        elif f in ('BBSetPARCostInc', 'BBSetPARMultiplicativeCostInc'):
            out.cost_grows = True
        elif f == 'BBSetStatus':
            pass
        elif f == 'BBIncStat':
            st = p.get('Stat')
            d = num(value(ctx, p, 'Delta', 0.0))
            who = rel_of(ctx, p.get('TargetVar'))
            if st in SPEED_STATS and d:
                ctx._speed = (d, who)
        elif f == 'BBSpellBuffAdd':
            buff_add(p, ctx, out)
        elif f == 'BBSpellCast':
            if p.get('SlotType') == 'ExtraSlots' and ctx.depth < 5:
                # A slot picked at run time (SlotNumberVar: Ziggs's next bounce) is followed only where the walk knows the number.
                n = value(ctx, p, 'SlotNumber') if isinstance(p.get('SlotNumberVar'), str) else p.get('SlotNumber')
                extras = EXTRAS.get(ctx.champ, [])
                if isinstance(n, (int, float)) and 0 <= int(n) < len(extras) and extras[int(n)]:
                    name = extras[int(n)]
                    if name.lower() not in ctx.chain:
                        tgt = rel_of(ctx, p.get('TargetVar'))
                        spell_body(name, ctx, out, tgt if tgt else None)
        if sub and f not in ('BBIf', 'BBElseIf', 'BBElse', 'BBIfHasBuff', 'BBIfNotHasBuff', 'BBWhile', 'BBIfHasBuffOfType',
                             'BBForEachUnitInTargetArea', 'BBForEachUnitInTargetAreaRandom', 'BBForNClosestUnitsInTargetArea',
                             'BBForNClosestVisibleUnitsInTargetArea', 'BBForEachUnitInTargetRectangle', 'BBForEachChampion',
                             'BBExecutePeriodically'):
            run(sub, ctx, out)


def buff_add(p, ctx, out):
    who = rel_of(ctx, p.get('TargetVar'))
    caster = rel_of(ctx, p.get('AttackerVar'))
    btype = p.get('BuffType')
    d = num(value(ctx, p, 'Duration', 0.0)) or 0.0
    name = p.get('BuffName') or ctx.script
    nbv = dict(table(ctx, p.get('BuffVarsTable') or 'NextBuffVars'))
    q = '?' if ctx.cond else ''
    if btype in HOLD_BUFFS:
        out.holds.append((HOLD_BUFFS[btype] + q, d, who))
    if btype == 'BUFF_Slow':
        frac = 0.0
        for k, v in nbv.items():
            if isinstance(k, str) and ('speed' in k.lower() or 'slow' in k.lower()) and num(v) is not None:
                frac = max(frac, abs(v))
        out.slows.append((frac, d, who))
    if btype == 'BUFF_Haste':
        frac = max([abs(v) for k, v in nbv.items() if isinstance(k, str) and 'speed' in k.lower() and num(v) is not None] or [0.0])
        out.hastes.append((frac, d, who))
    if btype == 'BUFF_Invisibility' and who == 'self': out.stealth = True
    # The buff's own script, with Owner = the unit that carries it, Attacker = whoever added it, InstanceVars = the vars it got.
    s = script(name)
    if s is not None and ctx.depth < 6 and 'buff:' + (name or '').lower() not in ctx.chain:
        c = Ctx(ctx.rank, ctx.ap, {'Owner': who, 'Attacker': caster or 'self', 'Caster': caster or 'self', 'Target': who},
                {'InstanceVars': nbv, '_local': {}}, ctx.depth + 1, ctx.champ, ctx.chain | {'buff:' + (name or '').lower()})
        c.script = name
        sub = Out()
        for sec in ('OnBuffActivateBuildingBlocks', 'BuffOnUpdateStatsBuildingBlocks', 'BuffOnUpdateActionsBuildingBlocks',
                    'BuffOnHitUnitBuildingBlocks', 'BuffOnPreAttackBuildingBlocks', 'OnBuffDeactivateBuildingBlocks'):
            c._speed = None
            run(s.get(sec), c, sub)
            if c._speed:
                delta, w = c._speed
                if delta < 0 and w in ('enemy', 'any'): sub.slows.append((abs(delta), d, w))
                elif delta > 0: sub.hastes.append((delta, d, w))
        # A buff that takes away moving and casting is a stun, moving alone a root (SetCanMove/SetCanCast false on its Owner).
        statuses = set()
        def scan(v):
            if isinstance(v, dict):
                if v.get('Function') == 'BBSetStatus':
                    q = v.get('Params') or {}
                    if q.get('SrcValue') is False and q.get('TargetVar') == 'Owner': statuses.add(q.get('Status'))
                    if q.get('SrcValue') is True and q.get('TargetVar') == 'Owner' and q.get('Status') in ('SetStunned', 'SetSilenced', 'SetSuppressed'):
                        statuses.add(q.get('Status'))
                if v.get('Function') == 'BBIssueOrder':
                    q = v.get('Params') or {}
                    if q.get('WhomToOrderVar') == 'Owner' and q.get('Order') in ('AI_MOVETO', 'AI_ATTACKTO') and q.get('TargetOfOrderVar') == 'Attacker':
                        statuses.add('Charm')
                for x in v.values(): scan(x)
            elif isinstance(v, list):
                for x in v: scan(x)
        scan(s.get('OnBuffActivateBuildingBlocks')); scan(s.get('BuffOnUpdateStatsBuildingBlocks'))
        if btype not in HOLD_BUFFS and who in ('enemy', 'any'):
            if 'SetStunned' in statuses or ('SetCanMove' in statuses and 'SetCanCast' in statuses): out.holds.append(('stun' + q, d, who))
            elif 'SetSuppressed' in statuses: out.holds.append(('suppress' + q, d, who))
            elif 'Charm' in statuses: out.holds.append(('charm' + q, d, who))
            elif 'SetCanMove' in statuses: out.holds.append(('root' + q, d, who))
            elif 'SetSilenced' in statuses or 'SetCanCast' in statuses: out.holds.append(('silence' + q, d, who))
        if who == 'self' and ('SetCanMove' in statuses and 'SetCanAttack' in statuses): out.channel = True
        for fld in ('holds', 'slows', 'hastes', 'damage', 'heals', 'shields', 'mana', 'moves'):
            getattr(out, fld).extend(getattr(sub, fld))
        out.cost_grows |= sub.cost_grows
        out.stealth |= sub.stealth


def spell_body(name, ctx, out, target_rel):
    s = script(name)
    if s is None: return
    c = Ctx(ctx.rank, ctx.ap, {'Owner': 'self', 'Attacker': 'self', 'Caster': 'self', 'Target': target_rel or 'enemy'},
            {'_local': {}, 'CharVars': ctx.tables.get('CharVars', {})}, ctx.depth + 1, ctx.champ, ctx.chain | {name.lower()})
    c.script = name
    c._speed = None
    run(s.get('SelfExecuteBuildingBlocks'), c, out)
    c2 = c.fork(); c2._speed = None
    run(s.get('TargetExecuteBuildingBlocks'), c2, out)
    # Missiles and channels: what lands at the missile's end (Galio's Resolute Smite), what a channel does each tick or at its end.
    for sec in ('SpellOnMissileEndBuildingBlocks', 'SpellOnMissileUpdateBuildingBlocks', 'ChannelingStartBuildingBlocks',
                'ChannelingUpdateActionsBuildingBlocks', 'ChannelingSuccessStopBuildingBlocks', 'SpellUpdateBuildingBlocks'):
        if s.get(sec):
            c3 = c.fork(); c3._speed = None
            if sec.startswith('Channeling'): out.channel = True
            run(s.get(sec), c3, out)
    # A missile's script hits through its own TargetExecute too (BBSpellCast of an extra spell already walks it).


EXTRAS = {}
SLOTS = {}
for line in open(sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'champspells8.txt')):
    line = line.rstrip('\n')
    champ, rest = line.split(' ', 1)
    slots, extras = rest.split(' | ', 1) if ' | ' in rest else (rest, '')
    SLOTS[champ] = slots.split(' ')
    EXTRAS[champ] = extras.split(' ')

FLAGS = {}
for line in open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'flags.txt')):
    parts = line.split()
    if len(parts) > 4 and parts[3].startswith('T='):
        FLAGS[parts[2].lower()] = int(parts[4][2:], 16)


def analyse(champ, name, slot):
    rank = 3 if slot == 3 else 5
    res = {}
    for ap in (0.0, 100.0):
        out = Out()
        flags = FLAGS.get(name.lower(), 0x400)
        if DATA and spell_data(name, 'Flags') is not None: flags = int(spell_data(name, 'Flags'))
        target = 'enemy' if flags & 0x400 or not flags & 0x800 else 'ally'
        if flags & 0x400 and flags & 0x800: target = 'any'
        ctx = Ctx(rank, ap, {}, {}, 0, champ, frozenset([name.lower()]))
        spell_body(name, ctx, out, target)
        res[ap] = out
    return res


def summary(champ, name, slot):
    r = analyse(champ, name, slot)
    o, o2 = r[0.0], r[100.0]
    enemy = ('enemy', 'any', None)
    holds = [(k, d) for k, d, w in o.holds if w in enemy and d and 0 < d <= 6.0]
    hold = max([d for k, d in holds if not k.startswith('silence') and not k.endswith('?')] + [0.0])
    silence = max([d for k, d in holds if k == 'silence'] + [0.0])
    marked = max([d for k, d in holds if k.endswith('?')] + [0.0])
    slows = [(f, d) for f, d, w in o.slows if w in enemy and f and f > 0]
    slow = max([f for f, d in slows if f <= 1.0] + [0.0])
    slow_time = max([d for f, d in slows] + [0.0])
    def total(items, rels):
        return sum(a for a, w in items if w in rels)
    def maxi(items, rels):
        return max([a for a, w in items if w in rels] + [0.0])
    # Scripts kill their own helper units with 999 to 10000 damage: not a spell's damage.
    real = lambda a: 0 < a < 999.0
    dmg0 = max([a for a, w, t in o.damage if w in enemy and real(a)] + [0.0])
    dmg1 = max([a for a, w, t in o2.damage if w in enemy and real(a - 100.0) or real(a)] + [0.0])
    types = sorted({t for a, w, t in o.damage if w in enemy and t and real(a)})
    return {
        'champ': champ, 'slot': slot, 'name': name,
        'hold': round(hold, 2), 'holdKinds': sorted({k for k, d in holds}), 'silence': round(silence, 2), 'markedHold': round(marked, 2),
        'slow': round(slow, 3), 'slowTime': round(slow_time, 2),
        'damage': round(dmg0, 1), 'apRatio': round((dmg1 - dmg0) / 100.0, 3), 'damageTypes': types,
        'heal': round(min(maxi(o.heals, ('self',)), 900.0), 1), 'allyHeal': round(min(maxi(o.heals, ('ally', 'any')), 900.0), 1),
        'shield': round(maxi(o.shields, ('self',)), 1), 'allyShield': round(maxi(o.shields, ('ally', 'any')), 1),
        'allyMana': round(maxi(o.mana, ('ally', 'any')), 1),
        'haste': round(max([f for f, d, w in o.hastes if w in ('self',)] + [0.0]), 3),
        'allyHaste': round(max([f for f, d, w in o.hastes if w in ('ally', 'any')] + [0.0]), 3),
        'selfMove': sorted({k for w, k in o.moves if w == 'self'}), 'enemyMove': sorted({k for w, k in o.moves if w in enemy}),
        'costGrows': o.cost_grows, 'stealth': o.stealth,
    }


if __name__ == '__main__':
    kb = {}
    for champ, slots in SLOTS.items():
        for i, n in enumerate(slots[:4]):
            if not n or n in kb or (WRITTEN and n.lower() not in WRITTEN_NAMES): continue
            kb[n] = summary(champ, n, i)
    # Second forms a script swaps in (BBSetSpell): Karma's Mantra spells, Nidalee's cougar, Jayce-like swaps, Elise.
    for champ, slots in SLOTS.items():
        for i, n in enumerate(slots[:4]):
            s = script(n)
            if s is None: continue
            def walk(v):
                if isinstance(v, dict):
                    if v.get('Function') == 'BBSetSpell':
                        q = v.get('Params') or {}
                        nm, sl = q.get('SpellName'), q.get('SlotNumber')
                        if isinstance(nm, str) and nm not in kb and (not WRITTEN or nm.lower() in WRITTEN_NAMES) and isinstance(sl, (int, float)) and q.get('SlotType') in (None, 'SpellSlots'):
                            kb[nm] = summary(champ, nm, int(sl))
                    for x in v.values(): walk(x)
                elif isinstance(v, list):
                    for x in v: walk(x)
            walk(s)
    # 1.0.0.150: a second form set from another script than the slot's own (a buff or the passive: SyndraWCast from SyndraWTooltip,
    # Kha'Zix's evolved spells from KhazixPassive, EliseSpiderEDescent). Its champion is the one whose name starts the spell's.
    if WRITTEN:
        def forms(v):
            if isinstance(v, dict):
                if v.get('Function') == 'BBSetSpell':
                    q = v.get('Params') or {}
                    nm, sl = q.get('SpellName'), q.get('SlotNumber')
                    if isinstance(nm, str) and nm not in kb and nm.lower() in WRITTEN_NAMES and isinstance(sl, (int, float)) and \
                            0 <= int(sl) <= 3 and q.get('SlotType') in (None, 'SpellSlots'):
                        owners = [c for c in SLOTS if nm.lower().startswith(c.lower())]
                        if owners: kb[nm] = summary(max(owners, key=len), nm, int(sl))
                for x in v.values(): forms(x)
            elif isinstance(v, list):
                for x in v: forms(x)
        for key in sorted(WRITTEN_NAMES): forms(script(key))
    json.dump(kb, open('kb150.json' if WRITTEN else 'kb.json', 'w'), indent=1)
    print(len(kb), 'spells')
