#!/usr/bin/env python3
"""
The judge of a match: a small network that learns, from the games `match simulate --keep` wrote, how likely each team is to win at any moment.
It learns from the bots' own games only. Nothing uses it yet: it writes a file of numbers and says how far they can be trusted. See README.md beside it.

    judge.py check <folder>...                          what the games hold, and whether they can be used
    judge.py train <folder>... --out judge.json         learns, and measures itself on games it has not seen
    judge.py show judge.json <game.json.gz>             the judge's word on one game, minute by minute

Two views (--view):
    team   (default) only what the team could know at that moment. The one that may serve in a match.
    full   both teams' truth. For training only: a bot that used it would cheat, and its file says so.
"""
import argparse, collections, glob, gzip, hashlib, json, math, os, sys, time
import numpy as np

STEP = 5.0  # seconds between two rows of a game (MatchTrace.Every)
NEVER = 120.0  # an enemy not seen for this long is as unknown as one never seen (seconds)
BOSS_MEMORY = 6.0  # minutes after which a slain Baron or Dragon says nothing more


# ---- A game ----

class Game:
    """One kept game. `format` 1: the files written before 24 December 2026, without items, assists, the boss kills and what a team sees of waves and structures."""

    def __init__(self, path):
        with gzip.open(path, 'rt', encoding='utf-8') as file:
            raw = json.load(file)
        self.path, self.format = path, raw.get('format') or 1
        if self.format not in (1, 2):
            raise ValueError(f'format {self.format} is newer than this tool')
        self.mode, self.seed, self.build, self.minutes, self.winner = raw['mode'], raw['seed'], raw['build'], raw['minutes'], raw['winner']
        # Who played: the settings of each side. The files of format 1 do not say it.
        a, b = raw.get('a'), raw.get('b')
        self.sides = (a, b) if raw['aIsOrder'] else (b, a)
        trace = raw['trace']
        self.columns = trace['Columns']
        self.rows = np.array(trace['Rows'], dtype=float)
        if self.rows.ndim != 2 or self.rows.shape[1] != len(self.columns):
            raise ValueError('no rows, or rows that do not fit their columns')
        self.at = {name: i for i, name in enumerate(self.columns)}
        # What was played, in the columns every format has: two versions that played the same match move for move wrote one game, not two.
        shared = [i for i, name in enumerate(self.columns) if not name.endswith((':assists', ':seen', ':seencount', ':seenx', ':seenz')) and ':item' not in name]
        self.played = hashlib.sha256(json.dumps([self.columns[i] for i in shared]).encode() + self.rows[:, shared].tobytes()).hexdigest()
        self.epics = trace.get('Epics') or []
        # What the teams chose between and why (advise.py): only in games played to learn from.
        self.choices = raw.get('choices')
        self.prices = {int(k): v for k, v in (trace.get('Prices') or {}).items()}

    @property
    def draw(self):
        """The games of one draw (same seed and champions; sides swapped, other settings, another build) are near copies of each other."""
        return f'{self.mode}/{self.seed}'

    def col(self, name):
        return self.rows[:, self.at[name]]

    def heroes(self, team):
        return [name[:-2] for name in self.columns if name.startswith(team + ':') and name.count(':') == 2 and name.endswith(':x') and ':wave' not in name]

    def structures(self, team):
        """(kind, x, z, prefix) of the team's structures."""
        out = []
        for name in self.columns:
            part = name.split(':')
            if len(part) == 5 and part[0] == team and part[4] == 'hp':
                out.append((part[1], float(part[2]), float(part[3]), name[:-3]))
        return out


def files_of(folders):
    """Every game once: a game found in two folders (copied from another machine) has the same name."""
    found = {}
    for folder in folders:
        for path in sorted(glob.glob(os.path.join(folder, '**', '*.json.gz'), recursive=True)) if os.path.isdir(folder) else [folder]:
            found.setdefault(os.path.basename(path), path)
    return [found[name] for name in sorted(found)]


# ---- What the judge is told ----

def last_seen(values, seen, start):
    """Each value as it was when last seen; `start` before the first time."""
    out, now = np.empty_like(values), start
    for i in range(len(values)):
        if seen[i]:
            now = values[i]
        out[i] = now
    return out


def features(game, us, view, rich):
    """
    The numbers of every row from the side of `us`, with their names. In the view `team`, whatever concerns the other side goes through what `us` saw:
    a hero's level, minions, health and place as last seen; a structure's fall (announced to all), never its health out of sight; a wave only where it was seen.
    Kills, deaths and how long a dead enemy stays away are on the scoreboard: the bots are told them too (Observation.EnemyRespawns).
    """
    them = 'Chaos' if us == 'Order' else 'Order'
    full = view == 'full'
    n = len(game.rows)
    minute = game.col('time') / 60.0
    names, cols = [], []

    def put(name, value):
        names.append(name)
        cols.append(np.broadcast_to(np.asarray(value, dtype=float), (n,)))

    def nexus(team):
        return next(((x, z) for kind, x, z, _ in game.structures(team) if kind == 'Nexus'), None)

    home, away = nexus(us), nexus(them)
    if home is None or away is None:
        raise ValueError('a side has no nexus')

    def far(x, z, point):
        return np.hypot(x - point[0], z - point[1])

    def forward(x, z):
        """0 at our nexus, 1 at theirs: the same number for both sides, whatever the map."""
        a, b = far(x, z, home), far(x, z, away)
        return a / np.maximum(a + b, 1.0)

    def hero(prefix, field):
        return game.col(f'{prefix}:{field}')

    def mean(stack, weight):
        weight = np.asarray(weight, dtype=float)
        return (stack * weight).sum(0) / np.maximum(weight.sum(0), 1.0)

    ours, theirs = game.heroes(us), game.heroes(them)
    put('minute', minute)

    # The heroes. A dead one has nowhere to be: his place counts for nothing.
    back_us = np.array([hero(h, 'back') for h in ours])
    back_them = np.array([hero(h, 'back') for h in theirs])
    alive_us, alive_them = back_us <= 0.0, back_them <= 0.0
    put('alive_us', alive_us.sum(0))
    put('alive_them', alive_them.sum(0))
    put('alive_lead', alive_us.sum(0) - alive_them.sum(0))
    put('back_us', back_us.sum(0) / 60.0)
    put('back_them', back_them.sum(0) / 60.0)
    kills_us = sum(hero(h, 'kills') for h in ours)
    kills_them = sum(hero(h, 'kills') for h in theirs)
    put('kill_lead', kills_us - kills_them)
    put('kill_lead_a_minute', (kills_us - kills_them) / minute)
    put('gold_us', sum(hero(h, 'gold') for h in ours) / 1000.0)
    put('gold_us_a_minute', sum(hero(h, 'gold') for h in ours) / 1000.0 / minute)
    put('purse_us', sum(hero(h, 'purse') for h in ours) / 1000.0)

    # The other side's heroes: what each was when last seen, and how old that is.
    seen = [np.ones(n, bool) if full else hero(h, 'seen') > 0.0 for h in theirs]
    ages = []
    for s in seen:
        age, now = np.empty(n), NEVER
        for i in range(n):
            now = 0.0 if s[i] else min(NEVER, now + STEP)
            age[i] = now
        ages.append(age)
    ages = np.array(ages)

    def known(field, start):
        return np.array([last_seen(hero(h, field), s, start) for h, s in zip(theirs, seen)])

    level_us, cs_us = sum(hero(h, 'level') for h in ours), sum(hero(h, 'cs') for h in ours)
    put('level_us', level_us / len(ours))
    put('level_lead', (level_us - known('level', 1.0).sum(0)) / len(ours))
    put('cs_lead', (cs_us - known('cs', 0.0).sum(0)) / 100.0)
    put('hp_us', mean(np.array([hero(h, 'hp') for h in ours]), alive_us))
    put('mana_us', mean(np.array([hero(h, 'mana') for h in ours]), alive_us))
    in_sight = np.array(seen) & alive_them
    put('seen_them', in_sight.sum(0))
    put('hidden_them', (alive_them & ~np.array(seen)).sum(0))
    put('hp_them', np.where(in_sight.any(0), mean(np.array([hero(h, 'hp') for h in theirs]), in_sight), 0.8))
    put('age_them', mean(ages, alive_them) / 60.0)

    x_us, z_us = np.array([hero(h, 'x') for h in ours]), np.array([hero(h, 'z') for h in ours])
    x_them, z_them = known('x', away[0]), known('z', away[1])
    way_us, way_them = forward(x_us, z_us), forward(x_them, z_them)
    put('forward_us', mean(way_us, alive_us))
    put('front_us', np.where(alive_us, way_us, 0.0).max(0))
    put('forward_them', 1.0 - mean(way_them, alive_them))
    fresh = alive_them & (ages <= 15.0)
    put('front_them', np.where(fresh, 1.0 - way_them, 0.0).max(0))
    middle = np.array([mean(x_us, alive_us), mean(z_us, alive_us)])
    put('apart_us', mean(np.hypot(x_us - middle[0], z_us - middle[1]), alive_us) / 1000.0)
    put('at_their_base', (alive_us & (far(x_us, z_us, away) < 4000.0)).sum(0))
    put('at_our_base', (fresh & (far(x_them, z_them, home) < 4000.0)).sum(0))

    # The structures. All hear one fall; its health is ours to know, theirs only in sight.
    standing = {}
    for side, team, base in (('us', us, home), ('them', them, away)):
        turrets = [(math.hypot(x - base[0], z - base[1]), p) for kind, x, z, p in game.structures(team) if kind == 'Turret']
        inhibitors = [p for kind, _, _, p in game.structures(team) if kind == 'Inhibitor']
        up = lambda prefixes: sum((game.col(p + ':hp') > 0.0).astype(float) for p in prefixes) if prefixes else np.zeros(n)
        # The two nearest the nexus are its own.
        near = [p for _, p in sorted(turrets)[:2]]
        rest = [p for _, p in turrets if p not in near]
        standing[side] = (up(rest), up(near), up(inhibitors))
        put(f'turrets_{side}', standing[side][0])
        put(f'nexus_turrets_{side}', standing[side][1])
        put(f'inhibitors_{side}', standing[side][2])
    put('turret_lead', standing['us'][0] + standing['us'][1] - standing['them'][0] - standing['them'][1])
    nexus_us = next(p for kind, _, _, p in game.structures(us) if kind == 'Nexus')
    put('nexus_hp_us', game.col(nexus_us + ':hp'))
    if rich or full:
        hurt = []
        for kind, _, _, p in game.structures(them):
            if kind in ('Turret', 'Nexus'):
                sight = np.ones(n, bool) if full else game.col(p + ':seen') > 0.0
                hp = game.col(p + ':hp')
                hurt.append(np.where(hp > 0.0, 1.0 - np.minimum(last_seen(np.where(hp > 0.0, hp, 1.0), sight, 1.0), 1.0), 0.0))
        put('hurt_them', sum(hurt))

    # The lanes: how far our wave stands, and how near theirs is where we see it.
    heads_us, heads_them = [], []
    for lane in 'LCR':
        count, x, z = (game.col(f'{us}:wave{lane}:{f}') for f in ('count', 'x', 'z'))
        heads_us.append(np.where(count > 0.0, forward(x, z), 0.0))
        if rich and not full:
            count, x, z = (game.col(f'{them}:wave{lane}:seen{f}') for f in ('count', 'x', 'z'))
            sight = count > 0.0
        else:
            count, x, z = (game.col(f'{them}:wave{lane}:{f}') for f in ('count', 'x', 'z'))
            sight = count > 0.0
            if not full:
                # Format 1 does not say whether the wave was seen. Only one that stands near something of ours counts: less than the team knew, never more.
                near = ((np.hypot(x_us - x, z_us - z) < 1000.0) & alive_us).any(0)
                for kind, sx, sz, p in game.structures(us):
                    if kind == 'Turret':
                        near |= (game.col(p + ':hp') > 0.0) & (np.hypot(x - sx, z - sz) < 1000.0)
                c, mx, mz = (game.col(f'{us}:wave{lane}:{f}') for f in ('count', 'x', 'z'))
                near |= (c > 0.0) & (np.hypot(x - mx, z - mz) < 1000.0)
                sight &= near
        heads_them.append(np.where(sight, 1.0 - forward(x, z), 0.0))
    for side, heads in (('us', heads_us), ('them', heads_them)):
        ranked = np.sort(np.array(heads), 0)
        put(f'wave_best_{side}', ranked[2])
        put(f'wave_mean_{side}', ranked.mean(0))

    if rich:
        # The items as last seen on each, by their full cost.
        def worth(prefix):
            price = np.vectorize(lambda item: game.prices.get(int(item), 0.0), otypes=[float])
            return sum(price(hero(prefix, f'item{slot}')) for slot in range(1, 10) if f'{prefix}:item{slot}' in game.at)

        items_us = sum(worth(h) for h in ours)
        items_them = sum(last_seen(worth(h), s, 0.0) for h, s in zip(theirs, seen))
        put('items_us', items_us / 1000.0)
        put('items_lead', (items_us - items_them) / 1000.0)
        put('assist_lead', sum(hero(h, 'assists') for h in ours) - sum(hero(h, 'assists') for h in theirs))
        saw = 'SeenByOrder' if us == 'Order' else 'SeenByChaos'
        for side, team in (('us', us), ('them', them)):
            for boss, monsters in (('dragon', ('Dragon', 'blueDragon')), ('baron', ('Worm', 'TT_Spiderboss'))):
                taken, since = np.zeros(n), np.full(n, BOSS_MEMORY)
                for epic in game.epics:
                    if epic['Team'] != team or epic['Monster'] not in monsters or not (full or side == 'us' or epic[saw]):
                        continue
                    after = minute >= epic['Time'] / 60.0
                    taken += after
                    since = np.where(after, np.minimum(BOSS_MEMORY, minute - epic['Time'] / 60.0), since)
                put(f'{boss}s_{side}', taken)
                put(f'{boss}_fresh_{side}', 1.0 - since / BOSS_MEMORY)
    if full:
        gold = sum(hero(h, 'gold') for h in ours) - sum(hero(h, 'gold') for h in theirs)
        put('gold_lead', gold / 1000.0)
        put('gold_lead_a_minute', gold / 1000.0 / minute)
        put('purse_them', sum(hero(h, 'purse') for h in theirs) / 1000.0)
        put('dragon_up', game.col('dragon') >= 0.0)
        put('baron_up', game.col('baron') >= 0.0)
    return names, np.array(cols).T


def yardsticks(game, us):
    """
    What the judge must beat. "gold": the true gold lead, which no team knows exactly, so it has more than the team's judge has.
    "score": the kills and turrets anyone reads on the scoreboard. Each beside the time, alone and shared out over it.
    """
    them = 'Chaos' if us == 'Order' else 'Order'
    minute = game.col('time') / 60.0
    lead = lambda field: sum(game.col(f'{h}:{field}') for h in game.heroes(us)) - sum(game.col(f'{h}:{field}') for h in game.heroes(them))
    down = lambda team: sum((game.col(p + ':hp') <= 0.0).astype(float) for kind, _, _, p in game.structures(team) if kind != 'Nexus')
    gold, kills, fallen = lead('gold') / 1000.0, lead('kills'), down(them) - down(us)
    return {'gold': np.array([gold, gold / minute, gold * minute]).T, 'score': np.array([kills, kills / minute, fallen, fallen / minute, fallen * minute]).T}


# ---- The network ----

def squash(x):
    return 1.0 / (1.0 + np.exp(-np.clip(x, -40.0, 40.0)))


def loss_of(p, won, weight):
    p = np.clip(p, 1e-6, 1.0 - 1e-6)
    return float(-(weight * (won * np.log(p) + (1.0 - won) * np.log(1.0 - p))).sum() / weight.sum())


class Net:
    """Inputs brought to one scale, hidden layers (none: a plain weighted sum), one number out; the chance is squash(out * temperature)."""

    def __init__(self, mean, scale, layers, temperature=1.0):
        self.mean, self.scale, self.layers, self.temperature = mean, scale, layers, temperature

    @staticmethod
    def fresh(x, hidden, random):
        mean, scale = x.mean(0), x.std(0)
        # What hardly varies in these games would blow up the day it does.
        scale = np.where(scale < 1e-3, 1.0, scale)
        sizes = [x.shape[1], *hidden, 1]
        # The last layer starts at zero: an untaught judge says even chances.
        layers = [[random.normal(0.0, math.sqrt(2.0 / a), (a, b)) if i < len(sizes) - 2 else np.zeros((a, b)), np.zeros(b)] for i, (a, b) in enumerate(zip(sizes, sizes[1:]))]
        return Net(mean, scale, layers)

    def scaled(self, x):
        return np.clip((x - self.mean) / self.scale, -5.0, 5.0)

    def run(self, x):
        """Every layer's output for scaled inputs."""
        out = [x]
        for i, (w, b) in enumerate(self.layers):
            x = x @ w + b
            if i < len(self.layers) - 1:
                x = np.maximum(x, 0.0)
            out.append(x)
        return out

    def raw(self, x):
        return self.run(self.scaled(x))[-1][:, 0]

    def chance(self, x):
        return squash(self.raw(x) * self.temperature)

    def copy(self):
        return Net(self.mean, self.scale, [[w.copy(), b.copy()] for w, b in self.layers], self.temperature)


def learn(train, held, hidden, random, epochs, rate=2e-3, decay=1e-3, patience=6, batch=1024):
    """
    Adam on the log loss, every game weighing the same however long it was. `held`: games kept from it, on which it stops when it gets no better
    (None: exactly `epochs` rounds). Returns the network and the rounds it took.
    """
    x, won, weight = train
    net = Net.fresh(x, hidden, random)
    x, weight = net.scaled(x), weight / weight.mean()
    # A small set of games needs smaller helpings, or a round would hardly teach anything.
    batch = max(64, min(batch, len(x) // 100))
    first, second, step = [[np.zeros_like(p) for p in layer] for layer in net.layers], [[np.zeros_like(p) for p in layer] for layer in net.layers], 0
    best, best_loss, best_round = net.copy(), math.inf, 0
    for epoch in range(1, epochs + 1):
        order = random.permutation(len(x))
        for at in range(0, len(x), batch):
            rows = order[at:at + batch]
            out = net.run(x[rows])
            push = ((squash(out[-1][:, 0]) - won[rows]) * weight[rows] / len(rows))[:, None]
            step += 1
            for i in reversed(range(len(net.layers))):
                w, b = net.layers[i]
                slopes = (out[i].T @ push + decay * w, push.sum(0))
                push = (push @ w.T) * (out[i] > 0.0) if i > 0 else None
                for k, slope in enumerate(slopes):
                    first[i][k] = 0.9 * first[i][k] + 0.1 * slope
                    second[i][k] = 0.999 * second[i][k] + 0.001 * slope * slope
                    net.layers[i][k] = net.layers[i][k] - rate * (first[i][k] / (1.0 - 0.9 ** step)) / (np.sqrt(second[i][k] / (1.0 - 0.999 ** step)) + 1e-8)
        if held is None:
            continue
        now = loss_of(net.chance(held[0]), held[1], held[2])
        if now < best_loss - 1e-5:
            best, best_loss, best_round = net.copy(), now, epoch
        elif epoch - best_round >= patience:
            break
    return (net, epochs) if held is None else (best, max(1, best_round))


def temper(raw, won, weight):
    """The one factor that makes the chances neither too bold nor too shy on the games given."""
    grid = np.exp(np.linspace(math.log(0.1), math.log(3.0), 120))
    return float(min(grid, key=lambda t: loss_of(squash(raw * t), won, weight)))


# ---- Measuring ----

def fold_of(draw, folds):
    """Where a draw goes, for ever: more games never move an old one from the control to the lesson."""
    return int.from_bytes(hashlib.sha256(draw.encode()).digest()[:4], 'big') % folds


def table(p, won, weight, group, minute):
    """Of the times it said about 70 %, how often did that team win? Both sides of a game are judged, so the lower half mirrors the upper."""
    rows = []
    for low in np.arange(0.0, 1.0, 0.1):
        inside = (p >= low) & (p < low + 0.1 if low < 0.85 else p <= 1.0)
        if inside.any():
            w = weight[inside]
            rows.append((low, float((p[inside] * w).sum() / w.sum()), float((won[inside] * w).sum() / w.sum()), float(w.sum() / weight.sum()), len(set(group[inside]))))
    return rows


def gap(rows):
    return sum(share * abs(said - came) for _, said, came, share, _ in rows)


def between(values, group, weight, random, rounds=1000):
    """The 95 % interval of a weighted mean, by drawing the draws again: the moments of one draw say nearly the same thing and count as one."""
    keys, where = np.unique(group, return_inverse=True)
    top, bottom = np.bincount(where, values * weight), np.bincount(where, weight)
    picks = random.integers(0, len(keys), (rounds, len(keys)))
    means = top[picks].sum(1) / bottom[picks].sum(1)
    return tuple(float(v) for v in np.percentile(means, [2.5, 97.5]))


def each_loss(p, won):
    p = np.clip(p, 1e-6, 1.0 - 1e-6)
    return -(won * np.log(p) + (1.0 - won) * np.log(1.0 - p))


# ---- Commands ----

def load(folders, mode, say=print):
    games, broken = [], []
    for path in files_of(folders):
        try:
            games.append(Game(path))
        except (OSError, EOFError, ValueError, KeyError, TypeError) as error:
            broken.append(f'{os.path.basename(path)}: {error}')
    once = {}
    for game in games:
        # Of two alike, the one that holds more.
        if game.played not in once or once[game.played].format < game.format:
            once[game.played] = game
    if len(once) < len(games):
        say(f'{len(games) - len(once)} games played a second time move for move are left out')
    games = list(once.values())
    for line in broken[:10]:
        say(f'left out, unreadable: {line}')
    if len(broken) > 10:
        say(f'... and {len(broken) - 10} more unreadable')
    return [g for g in games if mode is None or g.mode == mode]


def check(args):
    games = load(args.folders, None)
    if not games:
        return print('no game found')
    for (mode, form), some in sorted(collections.Counter((g.mode, g.format) for g in games).items()):
        these = [g for g in games if (g.mode, g.format) == (mode, form)]
        wins = collections.Counter(g.winner for g in these)
        print(f'{mode}, format {form}: {some} games of {len({g.draw for g in these})} draws, {np.mean([g.minutes for g in these]):.1f} min on average; '
              f'Order won {wins["Order"]}, Chaos {wins["Chaos"]}, no winner {wins[None]}')
        for (order, chaos), count in sorted(collections.Counter(tuple(str(s) for s in g.sides) for g in these).items()):
            print(f'    Order {order}, Chaos {chaos}: {count}' if order != 'None' else f'    {count} games do not say which bots played')
        if form == 1:
            print('    format 1: no items, assists or boss kills, and nothing of what a team sees of waves and structures')
        else:
            boss = collections.Counter((e['Monster'], e['SeenByOrder'] if e['Team'] == 'Chaos' else e['SeenByChaos']) for g in these for e in g.epics if e['Team'] != 'Neutral')
            print('    boss kills: ' + (', '.join(f'{m} {c} ({"seen" if s else "not seen"} by the other team)' for (m, s), c in sorted(boss.items())) or 'none'))
        away = [g.col(f'{h}:seen')[g.col(f'{h}:back') <= 0.0].mean() for g in these for t in ('Order', 'Chaos') for h in g.heroes(t)]
        print(f'    a living hero is in the other team\'s sight {100 * np.mean(away):.0f} % of the time')


def build(games, view, rich, every):
    """Every game twice, once from each side."""
    xs, won, weight, minute, draw, name, sticks, names = [], [], [], [], [], [], collections.defaultdict(list), None
    for game in games:
        for us in ('Order', 'Chaos'):
            names, x = features(game, us, view, rich)
            keep = slice(0, None, every)
            x = x[keep]
            xs.append(x.astype(np.float32))
            won.append(np.full(len(x), float(game.winner == us)))
            weight.append(np.full(len(x), 1.0 / len(x)))
            minute.append(game.col('time')[keep] / 60.0)
            draw.append(np.full(len(x), game.draw, dtype=object))
            name.append(np.full(len(x), os.path.basename(game.path), dtype=object))
            for key, value in yardsticks(game, us).items():
                sticks[key].append(value[keep])
    x = np.concatenate(xs)
    if not np.isfinite(x).all():
        raise ValueError('numbers that are not numbers: ' + ', '.join(n for n, bad in zip(names, ~np.isfinite(x).all(0)) if bad))
    return names, x, *(np.concatenate(v) for v in (won, weight, minute, draw, name)), {k: np.concatenate(v) for k, v in sticks.items()}


def train(args):
    started = time.time()
    games = load(args.folders, args.mode)
    without = [g for g in games if g.winner is None]
    games = [g for g in games if g.winner is not None and len(g.rows) >= 12]
    form = args.format or min((g.format for g in games), default=1)
    games = [g for g in games if g.format >= form]
    if args.only:
        games = [g for g in games if set(g.sides) <= set(args.only.split(','))]
    draws = sorted({g.draw for g in games})
    if len(draws) < 2 * args.folds:
        sys.exit(f'{len(games)} finished games of {len(draws)} draws: too few to learn from and be checked on others (at least {2 * args.folds} draws)')
    rich = form >= 2
    names, x, won, weight, minute, group, name, sticks = build(games, args.view, rich, args.every)
    print(f'{len(games)} finished {args.mode} games of {len(draws)} draws ({len(without)} without a winner left out), view {args.view}, format {form}, {len(names)} numbers a moment, {len(x)} moments')
    hidden = tuple(int(v) for v in args.hidden.split(',') if v)
    random = np.random.default_rng(args.seed)
    fold = np.array([fold_of(d, args.folds) for d in group])

    # Every game is judged by a network that never saw it, nor any game of its draw. One more part of the draws says when to stop and sets the temperature.
    said = {key: np.zeros(len(x)) for key in ('judge', 'plain', *sticks)}
    raws, rounds = np.zeros(len(x)), {'judge': [], 'plain': []}
    for k in range(args.folds):
        test, hold = fold == k, fold == (k + 1) % args.folds
        rest = ~test & ~hold
        if not (test.any() and hold.any() and rest.any()):
            if test.any():
                sys.exit(f'part {k} of the draws leaves nothing to learn from: use fewer --folds')
            continue
        for key, inputs, layers in [('judge', x, hidden), ('plain', x, ()), *((s, v, ()) for s, v in sticks.items())]:
            part = lambda rows: (inputs[rows], won[rows], weight[rows])
            net, took = learn(part(rest), part(hold), layers, random, args.epochs)
            net.temperature = temper(net.raw(inputs[hold]), won[hold], weight[hold])
            said[key][test] = net.chance(inputs[test])
            if key in rounds:
                rounds[key].append(took)
            if key == 'judge':
                raws[test] = net.raw(inputs[test])
        print(f'part {k + 1} of {args.folds} judged, {time.time() - started:.0f} s', flush=True)

    even = math.log(2.0)
    result = {}
    print(f'\nOn games never seen (log loss: lower is better, {even:.3f} = knows nothing; the interval is 95 %, over the draws)')
    for key, what in (('judge', 'the judge'), ('plain', 'the same without hidden layers'), ('gold', 'true gold lead and time'), ('score', 'kills, turrets and time')):
        loss = each_loss(said[key], won)
        low, high = between(loss, group, weight, random)
        right = float((weight * ((said[key] > 0.5) == (won > 0.5))).sum() / weight.sum())
        result[key] = {'log_loss': round(float((loss * weight).sum() / weight.sum()), 4), 'interval': [round(low, 4), round(high, 4)], 'right': round(right, 3), 'calibration_gap': round(gap(table(said[key], won, weight, group, minute)), 3)}
        r = result[key]
        print(f'    {what:32} {r["log_loss"]:.3f} ({low:.3f} to {high:.3f}), names the winner {100 * right:.0f} % of the time, mean gap between said and come true {100 * r["calibration_gap"]:.1f} points')
    for key, what in (('gold', 'the true gold lead'), ('score', 'the scoreboard'), ('plain', 'the one without hidden layers')):
        better = each_loss(said[key], won) - each_loss(said['judge'], won)
        low, high = between(better, group, weight, random)
        result[key]['judge_better_by'] = [round(low, 4), round(high, 4)]
        print(f'    judge against {what}: ' + ('better' if low > 0.0 else 'worse' if high < 0.0 else 'no proven difference') + f' ({low:+.3f} to {high:+.3f})')

    print('\nBy the time of the game (names the winner; log loss judge / gold / scoreboard)')
    for low, high in ((0, 5), (5, 10), (10, 15), (15, 20), (20, 25), (25, 30), (30, 40), (40, 99)):
        now = (minute >= low) & (minute < high)
        if now.any():
            w, losses = weight[now], [loss_of(said[k][now], won[now], weight[now]) for k in ('judge', 'gold', 'score')]
            print(f'    {low:2} to {high:2} min: {100 * float((w * ((said["judge"][now] > 0.5) == (won[now] > 0.5))).sum() / w.sum()):3.0f} %   {losses[0]:.3f} / {losses[1]:.3f} / {losses[2]:.3f}   {len(set(name[now]))} games')

    print('\nWhat it said and what came of it (one game counts once in each line it passes through)')
    rows = table(said['judge'], won, weight, group, minute)
    for low, told, came, share, count in rows:
        print(f'    said {100 * told:3.0f} %: won {100 * came:3.0f} %   {100 * share:4.1f} % of the time, {count} draws')

    # The judge that is kept learns from every game, for as many rounds as the ones above needed. Its temperature is that of their words on unseen games.
    final, _ = learn((x, won, weight), None, hidden, random, max(1, int(np.median(rounds['judge']))))
    final.temperature = temper(raws, won, weight)
    size = sum(w.size + b.size for w, b in final.layers)
    begin = time.perf_counter()
    for _ in range(1000):
        final.chance(x[:1])
    each = (time.perf_counter() - begin) / 1000
    kept = {
        'kind': 'amberline match judge', 'version': 1, 'mode': args.mode, 'view': args.view,
        # Whoever puts it in a match must refuse a file that says false.
        'fair_in_a_match': args.view == 'team', 'games_format': form, 'games': len(games), 'draws': len(draws), 'builds': sorted({g.build for g in games}),
        'features': names, 'mean': final.mean.tolist(), 'scale': final.scale.tolist(), 'clip': 5.0, 'temperature': final.temperature,
        'layers': [{'weights': np.round(w, 6).tolist(), 'bias': np.round(b, 6).tolist()} for w, b in final.layers], 'hidden': 'relu', 'out': 'sigmoid(out * temperature)',
        'measured_on_unseen_games': result, 'calibration': [dict(zip(('from', 'said', 'came', 'share', 'draws'), r)) for r in rows],
    }
    with open(args.out, 'w', encoding='utf-8') as file:
        json.dump(kept, file)
    print(f'\n{args.out}: {size} weights, {os.path.getsize(args.out) / 1024:.0f} KB, {1e6 * each:.0f} microseconds a word here (numpy, one at a time), all in {time.time() - started:.0f} s')
    print('The figures above are those of networks taught on part of the games; the one kept is taught the same way on all of them.')


def read(path):
    with open(path, encoding='utf-8') as file:
        kept = json.load(file)
    net = Net(np.array(kept['mean']), np.array(kept['scale']), [[np.array(l['weights']), np.array(l['bias'])] for l in kept['layers']], kept['temperature'])
    return kept, net


def show(args):
    kept, net = read(args.judge)
    game = Game(args.game)
    if game.mode != kept['mode'] or game.format < kept['games_format']:
        sys.exit(f'this judge learned {kept["mode"]} from games of format {kept["games_format"]}; the game is {game.mode}, format {game.format}')
    said = {}
    for us in ('Order', 'Chaos'):
        names, x = features(game, us, kept['view'], kept['games_format'] >= 2)
        if names != kept['features']:
            sys.exit('this judge was taught on other numbers than this tool makes: teach it again')
        said[us] = net.chance(x)
    print(f'{os.path.basename(game.path)}: {game.winner or "nobody"} won at {game.minutes} min. Each team\'s own chance, from what it {"knew" if kept["view"] == "team" else "did and did not know"}:')
    for i in range(0, len(game.rows), args.every):
        print(f'    {game.rows[i, 0] / 60:5.1f} min   Order {100 * said["Order"][i]:3.0f} %   Chaos {100 * said["Chaos"][i]:3.0f} %')


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(required=True)
    one = commands.add_parser('check')
    one.add_argument('folders', nargs='+')
    one.set_defaults(run=check)
    one = commands.add_parser('train')
    one.add_argument('folders', nargs='+')
    one.add_argument('--out', required=True)
    one.add_argument('--view', choices=('team', 'full'), default='team')
    one.add_argument('--mode', default='rift')
    one.add_argument('--format', type=int, choices=(1, 2), help='learn only from games of this format or newer, with all it holds (default: the oldest found)')
    one.add_argument('--only', help='only games where both sides are among these settings, for example hard,normal (format 2)')
    one.add_argument('--hidden', default='48,24')
    one.add_argument('--folds', type=int, default=5)
    one.add_argument('--epochs', type=int, default=60, help='at most')
    one.add_argument('--every', type=int, default=3, help='one row in this many (a row is 5 seconds)')
    one.add_argument('--seed', type=int, default=1)
    one.set_defaults(run=train)
    one = commands.add_parser('show')
    one.add_argument('judge')
    one.add_argument('game')
    one.add_argument('--every', type=int, default=12)
    one.set_defaults(run=show)
    args = parser.parse_args()
    args.run(args)


if __name__ == '__main__':
    main()
