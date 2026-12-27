using System.Text.Json;
using System.Text.Json.Nodes;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT SUNDIAL (Amber Classic): the utility brain's fight policy as numbers a server operator can change without a new build. Three
/// profiles are built in (easy: Sundial's own values and a slower reaction; normal: this port's aggressive tuning of 17 December 2026;
/// hard: a bolder one). <c>bots-tuning.json</c>, found in the match's folder or one of its parents (the platform's data folder), or at
/// <c>AMBERLINE_BOT_TUNING</c>, overrides any value of any profile and may add profiles:
/// <code>{ "profiles": { "hard": { "FightOdds": 1.4 }, "test": { "base": "normal", "TradePause": 0.5 } } }</code>
/// A profile named "hard@aram" holds what "hard" changes in one mode (<see cref="Modes"/>), over the profile's own values.
/// </summary>
public sealed record BotTuning
{
    public string Name { get; init; } = "normal";

    /// <summary>Health fraction below which a big threat sends it home.</summary>
    [Tunable(0.2, 0.7)] public double ThreatHealth { get; init; } = 0.45;
    /// <summary>
    /// Health fraction below which it does not go all in for a kill. Amber Classic (owner, 18 December 2026: "a bit more all-in, it's
    /// dull"): normal 0.3 -> 0.25, burst share 0.8 -> 0.75, fight odds 1.1 -> 1.2; hard 0.25 -> 0.2, 0.7 -> 0.65, 1.25 -> 1.35.
    /// Unmeasured; bots-tuning.json puts the old values back.
    /// </summary>
    [Tunable(0.05, 0.5)] public double AllinHealthFloor { get; init; } = 0.25;
    /// <summary>Share of a hero's health its ready burst must reach for an all-in kill.</summary>
    [Tunable(0.4, 1.2)] public double BurstShare { get; init; } = 0.75;
    /// <summary>Team fight: health fraction it needs, reach beyond its attack, and the enemy power it accepts against its side's (0: none).</summary>
    [Tunable(0.15, 0.6)] public double FightHealth { get; init; } = 0.4;
    [Tunable(200.0, 1200.0)] public double FightReach { get; init; } = 700.0;
    [Tunable(0.8, 2.0)] public double FightOdds { get; init; } = 1.2;
    /// <summary>A trade's length and the pause after it (seconds: base and random spread).</summary>
    [Tunable(1.0, 6.0)] public double TradeBurst { get; init; } = 3.0;
    public double TradeBurstSpread { get; init; } = 3.0;
    [Tunable(0.0, 8.0)] public double TradePause { get; init; } = 1.5;
    public double TradePauseSpread { get; init; } = 4.0;
    /// <summary>Share of its health the enemy wave may cost it before a trade is held back.</summary>
    [Tunable(0.1, 0.8)] public double TradeWaveCost { get; init; } = 0.4;
    /// <summary>Mana fraction kept for an all-in; the target's health below which the ultimate goes out of an all-in.</summary>
    [Tunable(0.0, 0.4)] public double ManaReserve { get; init; } = 0.1;
    [Tunable(0.3, 1.0)] public double UltBelow { get; init; } = 0.6;
    /// <summary>Health below which an enemy close sends it back; health below which being outnumbered does; health it needs to poke from afar.</summary>
    [Tunable(0.1, 0.45)] public double RetreatLow { get; init; } = 0.25;
    [Tunable(0.3, 0.9)] public double OutnumberedHealth { get; init; } = 0.6;
    [Tunable(0.15, 0.6)] public double PokeHealth { get; init; } = 0.35;
    /// <summary>Its decisions come this many times the base period apart (slower reactions above 1).</summary>
    public double ThinkEvery { get; init; } = 1.0;
    /// <summary>
    /// Amber Classic (owner, 17 December 2026: side-step skillshots, fallibly by profile): the chance it tries to dodge a line missile
    /// coming at it, and the time it takes to see it (seconds).
    /// </summary>
    public double DodgeChance { get; init; } = 0.7;
    public double DodgeReaction { get; init; } = 0.25;
    /// <summary>
    /// The jungler's first camp: "strong" (a buff for the champions of <see cref="StrongJunglers"/>, a small camp for the others), "all"
    /// (a buff for every jungler) or "none" (a small camp, as before 17 December 2026). Blue for a mana user, red otherwise.
    /// </summary>
    public string BuffFirst { get; init; } = "strong";
    /// <summary>
    /// Amber Classic (owner, 18 December 2026): on Summoner's Rift every jungler opens at its blue and clears its side in order (blue,
    /// wolves, wraiths, red, golems) before choosing its own way. Overrides <see cref="BuffFirst"/> there.
    /// </summary>
    public bool FullClear { get; init; } = true;
    /// <summary>
    /// Amber Classic (owner, 18 December 2026: Sundial's human brain ported): the brain's decisions go through a person's limits (reaction
    /// time to enemy heroes, click intervals and lengths, commitment before turning back, a gap between two keys). False: acts go out at once.
    /// </summary>
    public bool Human { get; init; } = true;
    /// <summary>
    /// 1.0.0.150 (owner, 23 December 2026: "only the information a human player would really have"): a shot in the fog is not known, nor an enemy's
    /// exact gold, nor where a walk of his ends (<c>BrainSeats.Observe</c>).
    /// </summary>
    public bool FairEyes { get; init; }
    /// <summary>
    /// 1.0.0.150 (owner, 23 December 2026: the bots' rework): styles (<see cref="BotStyle"/>), a person's attention (UtilityBrain.Person.cs) and one
    /// team aim at a time, held (TeamMind.Aim.cs). On for the built-in profiles on Summoner's Rift; false: the bots before it.
    /// </summary>
    public bool Rework { get; init; }
    /// <summary>With <see cref="Rework"/>, a bot's style: empty, one drawn each match; one of <see cref="BotStyle.All"/> by name; "none". And how far it leans (0 to 2).</summary>
    public string Style { get; init; } = "";
    public double StyleStrength { get; init; } = 1.0;
    /// <summary>Seconds between two looks at the minimap, and at most what a new call from the team takes to be followed.</summary>
    public double Glance { get; init; } = 1.0;
    public double Hesitate { get; init; } = 0.6;
    /// <summary>Seconds a bot's reaction takes beyond a quick player's 0.2 (drawn up to this much for each bot).</summary>
    public double Slower { get; init; }
    /// <summary>How much an opponent who has killed it, and its own last kills and deaths, change its judgement (0: not at all).</summary>
    public double Adapt { get; init; } = 1.0;
    /// <summary>
    /// With <see cref="Rework"/>, the team holds the aim it has chosen (TeamMind.Aim.cs). Off, it weighs all of them again each second: with it the reworked bots won
    /// 94 games of 252 against the bots before them, without it 79 of 170 (24 December 2026; the gap is not proven).
    /// </summary>
    public bool HoldsAim { get; init; }
    /// <summary>
    /// Seconds something else has to look better, second after second, before the team turns from its aim to it; 0: it does not turn while the aim can be had.
    /// Held so, the reworked bots killed more, died less and still lost 81 games of 125 (24 December 2026): they stood at an outer turret, or went for Dragon,
    /// while the other team, which weighed all of it again, took an inhibitor.
    /// </summary>
    [Tunable(1.0, 8.0)] public double AimPatience { get; init; } = 3.0;
    /// <summary>The team leaves its aim when the fight there looks worse than this for a few seconds, in heroes' worth.</summary>
    [Tunable(-1.2, 0.0)] public double AimGiveUp { get; init; } = -0.4;
    /// <summary>
    /// NOT RETAIL (owner, 24 December 2026): a file of what was learned from the bots' own games about the team's decisions (<see cref="TeamAdvice"/>); empty: none.
    /// </summary>
    public string Advice { get; init; } = "";
    /// <summary>For games played to learn from, never for a match with people: the share of the team's decisions that a draw takes in place of its rules
    /// (TeamMind.Choices.cs), so that what each is worth can be told from who was winning.</summary>
    public double Lots { get; init; }
    /// <summary>NOT RETAIL (Amber Classic): the bots' team chat calls, "en" (default, owner 17 December 2026), "fr" or "off".</summary>
    public string Chat { get; init; } = "en";
    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "each difficulty brings its mistakes: moving, calculating, judging", and teamwork):
    /// the chance it plays a team rule (chains, follow-ups, peel, leash, gank help, trap setups); its own damage misread by up to this
    /// share either way (8 s at a time); the chance it misjudges danger for 8 s (too bold or too careful); a skillshot's point off by up
    /// to this; its walking goal off by up to this; the share of last hits it gets wrong. The mistakes apply with <see cref="Human"/> on.
    /// </summary>
    public double Teamwork { get; init; } = 0.75;
    public double CalcError { get; init; } = 0.15;
    public double Misjudge { get; init; } = 0.06;
    public double AimError { get; init; } = 40.0;
    public double MoveSlop { get; init; } = 40.0;
    public double LastHitSlip { get; init; } = 0.3;
    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "the bots are rather passive, even in hard"): a person's combo counted this many times a bot's
    /// in the danger it reads (1.4 since 17 December, unmeasured), and the kill margin it wants on a person (1.25). Hard 1.15 / 1.1, easy
    /// 1.5 / 1.35. The learned threat (BotMemory) corrects it further once it has 20 fights.
    /// </summary>
    public double PersonThreat { get; init; } = 1.4;
    public double PersonBurst { get; init; } = 1.25;
    /// <summary>
    /// 1.0.0.150 (owner, 22 December 2026: the bots' overhaul): it plays with its team's mind (<see cref="Brains.TeamMind"/>), and how far off,
    /// in heroes' worth either way, it reads the team's estimate of a fight.
    /// </summary>
    public bool TeamMind { get; init; } = true;
    public double FightRead { get; init; } = 0.4;
    /// <summary>1.0.0.150 (owner, 22 December 2026): it shoots into the brush a hero went into, and goes in after it (UtilityBrain.Brush.cs).</summary>
    public bool Brushes { get; init; } = true;
    /// <summary>
    /// ARAM's stance (<c>TeamMind.Abyss.cs</c>), in heroes' worth the fight is expected to win: the team goes in at Engage, stays in down to Keep
    /// and falls back to its turret at Leave. Spend: the gold with which a bot nearly dead goes down fighting (0: never).
    /// </summary>
    [Tunable(-0.5, 1.2)] public double AbyssEngage { get; init; } = 0.2;
    [Tunable(-1.2, 0.4)] public double AbyssKeep { get; init; } = -0.5;
    [Tunable(-2.5, -0.2)] public double AbyssLeave { get; init; } = -1.2;
    [Tunable(0.0, 2500.0)] public double AbyssSpend { get; init; } = 900.0;
    /// <summary>1.0.0.150 (22 December 2026): the team shares its bots out over the lanes' waves (TeamMind.Waves.cs); false: it walks as one group.</summary>
    public bool Waves { get; init; } = true;
    /// <summary>1.0.0.150 (22 December 2026): it goes into the open base with its team (UtilityBrain.Base150.cs); false, for the bench: it waits at the door.</summary>
    public bool Breaches { get; init; } = true;
    /// <summary>1.0.0.150 (owner, 22 December 2026: "even 37 minutes is long"): on the Rift a won fight is used, by Baron, by the base, by all who live (TeamMind.Rout).</summary>
    public bool Closes { get; init; } = true;
    /// <summary>
    /// 1.0.0.150 (23 December 2026): no man up, a team that has opened the base takes the other lanes' turrets before it goes for the nexus's
    /// (TeamMind.Later). It opened the middle at 16 minutes, mostly with all six turrets of the side lanes standing, and went in 100 times in 16 games for
    /// about four turrets. With this the 16 games last 27.5 minutes instead of 32.2.
    /// </summary>
    public bool Widens { get; init; } = true;
    /// <summary>
    /// 1.0.0.150 (23 December 2026): on the Rift a team with Baron goes for structures it would otherwise leave (TeamMind.Emboldened). Off: it spent the buff on
    /// the way from one siege it could not hold to the next.
    /// </summary>
    public bool Emboldens { get; init; }
    /// <summary>
    /// 1.0.0.150 (24 December 2026): plays as the robots of the 0.1.31 release did, to measure the later ones against: their purchases, their spells
    /// without the check of 23 December, turrets that pierce no armor in their eyes. With <see cref="Emboldens"/>, on a "hard" that is not one of the
    /// built-in names, Summoner's Rift only (tools/selfplay/old.json, "gen1"). Never for a player's match.
    /// </summary>
    public bool Gen1 { get; init; }
    /// <summary>
    /// 1.0.0.150 (24 December 2026): a crowd of minions, which the team's judgement of a fight counts like a turret (TeamMind.Swarm), pierces no armor, as
    /// in the game; only turrets do. Off: it pierces the turrets' share. Being measured.
    /// </summary>
    public bool WholeSwarm { get; init; }
    /// <summary>
    /// 1.0.0.150 (24 December 2026): on the Rift after the lane phase a team that has set out for Dragon or Baron ends it (TeamMind.Boss): one look at an enemy,
    /// one of its own who had to go or a turret about as good no longer turns it back. In 256 games 57 of 711 calls for Baron ended with him dead, half of
    /// them with nobody there yet. Off: as before. Being measured.
    /// </summary>
    public bool Finishes { get; init; }
    /// <summary>
    /// 1.0.0.150 (24 December 2026): on the Rift after the lane phase no more go to Dragon than it takes (TeamMind.Party): the nearest who kill it in time and
    /// hold it against those who may come; the others stay with their waves. Off: all who can be there go, four or five of them. Being measured.
    /// </summary>
    public bool SmallParty { get; init; }
    /// <summary>
    /// 1.0.0.150 (27 December 2026): on the Rift after the lane phase, with nothing to take or hold, the whole team goes out along the group's lane at once,
    /// nobody kept for the side waves nor waited for, when its men up, and a share of one more for the time until the first of theirs is back (one for a minute),
    /// come to this. In 1,198 games played to learn from, 58 of 100 fights won outright were won in a team's own third of the map, and 6 of 100 of those cost the enemy a structure
    /// within a minute. 7: never. Being measured.
    /// </summary>
    [Tunable(1.0, 7.0)] public double SallyLead { get; init; } = 7.0;
    /// <summary>
    /// 1.0.0.150 (27 December 2026): the team's lines that stood in the code, as they were, for self-play to move together. With what was learned
    /// (<see cref="Advice"/>): the odds short of the rules' at which it may still take an option, and how much its word weighs between two options.
    /// </summary>
    [Tunable(0.0, 1.0)] public double AdviceBolder { get; init; } = 0.4;
    [Tunable(0.0, 25.0)] public double AdviceWeight { get; init; } = 10.0;
    /// <summary>A siege: seconds of walk from which one is still sent to it, the part of a structure's worth its fight may be expected to lose by, the odds four
    /// want without a wave, how long after ours one of theirs may come and still be of the same fight, and how long a plan stands that no longer looks good.</summary>
    [Tunable(10.0, 45.0)] public double PressWalk { get; init; } = 20.0;
    [Tunable(0.0, 1.0)] public double PressStake { get; init; } = 0.45;
    [Tunable(0.0, 1.2)] public double PressOpen { get; init; } = 0.5;
    [Tunable(0.0, 20.0)] public double PressSoon { get; init; } = 8.0;
    [Tunable(2.0, 25.0)] public double PressGrace { get; init; } = 10.0;
    /// <summary>A defence on the Rift: the odds from which those sent are enough.</summary>
    [Tunable(-0.2, 0.8)] public double GuardOdds { get; init; } = 0.25;
    /// <summary>The group on the Rift: how far along its lane it goes before it stands together, how far one of it goes for a side wave with none, one or more of theirs out of
    /// sight (this much farther or less far than 0.75, 0.6 and 0.48), and what a wave may be expected to cost each of those who take it, in heroes' worth.</summary>
    [Tunable(0.25, 0.7)] public double GroupApart { get; init; } = 0.45;
    [Tunable(-0.2, 0.2)] public double SideDepth { get; init; }
    [Tunable(0.0, 0.6)] public double WaveRisk { get; init; } = 0.22;
    /// <summary>The gold with which it goes home to spend it, where nothing keeps it, and, the lane phase over, the health under which it goes home to heal.</summary>
    [Tunable(600.0, 3000.0)] public double HomeGold { get; init; } = 1300.0;
    [Tunable(0.2, 0.6)] public double HomeHealth { get; init; } = 0.4;
    /// <summary>1.0.0.150 (23 December 2026): the same for a team of three on the Twisted Treeline, where it has its own numbers (TeamMind.Treeline.cs).</summary>
    public bool TreelineWins { get; init; } = true;
    /// <summary>
    /// 1.0.0.150 (23 December 2026): there, a team keeps to the structure it has begun, as on the Rift (TeamMind's Grace and Soon). It gave up half its attacks
    /// within six seconds, and more than eight in ten took nothing off the structure. Hard bots on the old map only: the same 32 games went from 47.0 minutes
    /// to 39.3 on average, and it won 18 and lost 14 against the bots without it. On the new map the games were shorter too, but it won 10 and lost 21.
    /// </summary>
    public bool TreelineHolds { get; init; }
    /// <summary>
    /// 1.0.0.150 (22 December 2026): the team's lines on a fight (<see cref="Brains.TeamMind"/>), in heroes' worth it expects to win by. It goes
    /// in at <see cref="TeamEngage"/> and stays in down to <see cref="TeamKeep"/>; it leaves at <see cref="TeamLeave"/> and keeps leaving up to
    /// <see cref="TeamStay"/>. <see cref="TeamJoin"/>: how far off, in seconds of walk, a teammate or an unseen enemy still counts in it.
    /// <see cref="TeamSpent"/>: the health fraction under which a struck bot steps out of a fight its side is winning. The first seat of the
    /// team that has a brain sets the first five, so that the whole team holds to one word.
    /// </summary>
    [Tunable(0.0, 1.2)] public double TeamEngage { get; init; } = 0.3;
    [Tunable(-0.8, 0.4)] public double TeamKeep { get; init; } = -0.05;
    [Tunable(-1.5, 0.0)] public double TeamLeave { get; init; } = -0.3;
    [Tunable(-0.8, 0.4)] public double TeamStay { get; init; } = -0.1;
    [Tunable(2.0, 12.0)] public double TeamJoin { get; init; } = 6.0;
    [Tunable(0.15, 0.5)] public double TeamSpent { get; init; } = 0.3;
    /// <summary>
    /// 1.0.0.150 (owner, 22 December 2026): dashes land on ground they can stand on, and the ultimates and channels of UtilityBrain.Casts150.cs go
    /// out where they are worth it; false: as before. <see cref="RageOut"/>: the seconds Tryndamere keeps in hand to leave before Undying Rage ends.
    /// </summary>
    public bool CastSense { get; init; } = true;
    [Tunable(0.0, 2.0)] public double RageOut { get; init; } = 1.0;
    // ---- What the rules go by on Summoner's Rift, to be learned from the results of games (owner, 27 December 2026; tools/selfplay/judge/evolve.py).
    // Each stood in the code as a number; the values here are those numbers. ----

    /// <summary>Seconds at which the lane phase ends for the team at the latest.</summary>
    [Tunable(600.0, 1200.0)] public double LaneEnd { get; init; } = 840.0;
    /// <summary>How many times its worth a structure counts for a team that stands at it already.</summary>
    [Tunable(1.0, 6.0)] public double PressStay { get; init; } = 3.0;
    /// <summary>The same for a team still on its way to it.</summary>
    [Tunable(1.0, 5.0)] public double PressKeep { get; init; } = 2.5;
    /// <summary>The same for the next structure of the lane where one has just fallen.</summary>
    [Tunable(1.0, 4.0)] public double PressNext { get; init; } = 2.0;
    /// <summary>Heroes' worth a fight may look lost by before a siege begun is given up.</summary>
    [Tunable(0.0, 1.0)] public double PressHold { get; init; } = 0.35;
    /// <summary>Heroes' worth a fight at a structure must be won by with more of ours alive.</summary>
    [Tunable(-0.2, 1.0)] public double PressAhead { get; init; } = 0.3;
    /// <summary>Heroes' worth a fight at a structure must be won by with fewer than four of ours and no wave.</summary>
    [Tunable(0.2, 1.5)] public double PressFew { get; init; } = 0.9;
    /// <summary>How much the enemies out of sight count against a siege behind a wave.</summary>
    [Tunable(0.0, 0.8)] public double FearCovered { get; init; } = 0.2;
    /// <summary>And against one without.</summary>
    [Tunable(0.0, 1.0)] public double FearBare { get; init; } = 0.5;
    /// <summary>Seconds of walk from which a bot still comes to defend an outer turret.</summary>
    [Tunable(8.0, 35.0)] public double DefendWalk { get; init; } = 18.0;
    /// <summary>How near our base, as a share of the lane, a wave has to be for one bot to be sent at once.</summary>
    [Tunable(0.05, 0.3)] public double SweepFrom { get; init; } = 0.12;
    /// <summary>Heroes' worth the fight for Baron must be won by with more of ours alive.</summary>
    [Tunable(-0.2, 1.0)] public double BaronAhead { get; init; } = 0.3;
    /// <summary>The same on even terms.</summary>
    [Tunable(0.0, 1.5)] public double BaronEven { get; init; } = 0.8;
    /// <summary>Heroes' worth the fight for Dragon must be won by.</summary>
    [Tunable(-0.2, 1.0)] public double DragonEdge { get; init; } = 0.4;
    /// <summary>What Baron is worth, in outer turrets, with more of ours alive.</summary>
    [Tunable(2.0, 16.0)] public double BaronAheadWorth { get; init; } = 8.0;
    /// <summary>The same on even terms.</summary>
    [Tunable(1.0, 10.0)] public double BaronWorth { get; init; } = 4.0;
    /// <summary>What Dragon is worth, in outer turrets.</summary>
    [Tunable(0.2, 4.0)] public double DragonWorth { get; init; } = 1.1;
    /// <summary>Share of its health the team may lose to Dragon or Baron.</summary>
    [Tunable(0.25, 0.85)] public double BossHealth { get; init; } = 0.5;
    /// <summary>How sure an enemy just lost from sight is to come to a fight.</summary>
    [Tunable(0.1, 1.0)] public double LurkChance { get; init; } = 0.5;
    /// <summary>Seconds after which that is a third of it.</summary>
    [Tunable(4.0, 40.0)] public double LurkFade { get; init; } = 12.0;
    /// <summary>Heroes' worth a fight must gain by those away from it for them to be called.</summary>
    [Tunable(0.0, 0.6)] public double JoinGain { get; init; } = 0.15;
    /// <summary>Heroes' worth a fight in sight may be lost by where a bot takes a wave.</summary>
    [Tunable(0.0, 0.8)] public double LaneRisk { get; init; } = 0.25;
    /// <summary>Seconds before the group's lane is chosen again.</summary>
    [Tunable(3.0, 30.0)] public double GroupHold { get; init; } = 8.0;
    /// <summary>How many times its worth the group's lane counts then.</summary>
    [Tunable(1.0, 2.5)] public double GroupKeep { get; init; } = 1.35;
    /// <summary>How many times its worth the middle counts for the group.</summary>
    [Tunable(0.8, 2.0)] public double GroupMiddle { get; init; } = 1.15;
    /// <summary>How near one another they are together.</summary>
    [Tunable(800.0, 2600.0)] public double GroupNear { get; init; } = 1600.0;
    /// <summary>How near our side, as a share of the lane, another lane's wave has to be for one to leave the group for it.</summary>
    [Tunable(0.2, 0.6)] public double SideCatch { get; init; } = 0.42;
    /// <summary>How much better another act must look before a bot leaves the one it is at.</summary>
    [Tunable(0.04, 0.3)] public double OptionKeep { get; init; } = 0.12;
    /// <summary>Health below which it leaves any fight it is not about to win.</summary>
    [Tunable(0.12, 0.35)] public double LowHealth { get; init; } = 0.2;
    /// <summary>How many times its side the enemies near must be worth for it to leave, hurt.</summary>
    [Tunable(1.1, 2.5)] public double Outpowered { get; init; } = 1.6;
    /// <summary>The same a little less hurt.</summary>
    [Tunable(1.05, 2.0)] public double OutpoweredHurt { get; init; } = 1.3;
    /// <summary>How many times its health the enemies' burst must be for it to leave, hurt.</summary>
    [Tunable(0.8, 2.0)] public double DangerAt { get; init; } = 1.3;
    /// <summary>How much sooner they kill than are killed for it to leave.</summary>
    [Tunable(0.8, 1.8)] public double RaceMargin { get; init; } = 1.15;
    /// <summary>Share of its health the minions may take in a trade before it leaves.</summary>
    [Tunable(0.05, 0.35)] public double MobShare { get; init; } = 0.15;
    /// <summary>Health below which it leaves a hero clearly ahead of it.</summary>
    [Tunable(0.4, 1.0)] public double AheadHealth { get; init; } = 0.75;
    /// <summary>Health below which it leaves an all-in it is losing.</summary>
    [Tunable(0.2, 0.8)] public double LosingBelow { get; init; } = 0.5;
    /// <summary>How far beyond its reach an all-in begins.</summary>
    [Tunable(100.0, 800.0)] public double AllinReach { get; init; } = 400.0;
    /// <summary>Share of its health an all-in may cost.</summary>
    [Tunable(0.5, 1.0)] public double AllinTaken { get; init; } = 0.85;
    /// <summary>Heroes' worth by which its own reading of an even fight sends it in.</summary>
    [Tunable(0.1, 1.2)] public double EvenIn { get; init; } = 0.55;
    /// <summary>And sends it away.</summary>
    [Tunable(0.1, 1.2)] public double EvenOut { get; init; } = 0.5;
    /// <summary>Health below which a hero that gets away is still run after.</summary>
    [Tunable(0.15, 0.7)] public double ChaseBelow { get; init; } = 0.35;
    /// <summary>Health it needs to strike the team's structure.</summary>
    [Tunable(0.2, 0.7)] public double PressHealth { get; init; } = 0.4;
    /// <summary>Health it needs to walk to a fight of its team.</summary>
    [Tunable(0.2, 0.7)] public double JoinHealth { get; init; } = 0.4;
    /// <summary>Health below which one that keeps backing off in lane goes home.</summary>
    [Tunable(0.35, 0.75)] public double HomeHeat { get; init; } = 0.55;
    /// <summary>Health below which a jungler goes home between two camps.</summary>
    [Tunable(0.25, 0.7)] public double HomeJungle { get; init; } = 0.45;
    /// <summary>An enemy's health below which it plays for the kill.</summary>
    [Tunable(0.3, 0.8)] public double FinishBelow { get; init; } = 0.5;
    /// <summary>And how much healthier than him it must be.</summary>
    [Tunable(0.05, 0.5)] public double FinishLead { get; init; } = 0.2;
    /// <summary>An enemy's health below which it flashes for the kill.</summary>
    [Tunable(0.1, 0.5)] public double FlashKill { get; init; } = 0.25;
    /// <summary>Its own health below which it flashes away.</summary>
    [Tunable(0.15, 0.6)] public double FlashAway { get; init; } = 0.35;
    /// <summary>An enemy's health below which it ignites him in an all-in.</summary>
    [Tunable(0.25, 0.8)] public double IgniteBelow { get; init; } = 0.5;
    /// <summary>Health below which it drinks a potion.</summary>
    [Tunable(0.3, 0.85)] public double PotionBelow { get; init; } = 0.6;
    /// <summary>Seconds between two of a jungler's visits to a lane.</summary>
    [Tunable(10.0, 90.0)] public double GankPause { get; init; } = 30.0;

    /// <summary>1.0.0.150: seconds of walk a jungler, or anyone after the lane phase, goes for an altar of the Twisted Treeline (a laner less).</summary>
    [Tunable(3.0, 20.0)] public double AltarWalk { get; init; } = 9.0;
    /// <summary>1.0.0.150: seconds a team of three keeps to the lane it sieges without taking anything off its structure (0: chosen anew each second).</summary>
    [Tunable(0.0, 180.0)] public double SiegeHold { get; init; } = 60.0;
    /// <summary>
    /// 1.0.0.150 (22 December 2026): what keeps a bot on its errand on the Crystal Scar (TeamMind.Points.cs), in nexus health another share
    /// of the team must be worth more: on its way, and on a channel; and how much of a share's worth is what it was the second before.
    /// </summary>
    [Tunable(0.0, 20.0)] public double PointHold { get; init; } = 5.0;
    [Tunable(0.0, 30.0)] public double PointChannel { get; init; } = 10.0;
    [Tunable(0.0, 0.9)] public double PointSmooth { get; init; } = 0.6;
    /// <summary>What a champion's death is worth there beside its 2 nexus health: the time its side plays one short.</summary>
    [Tunable(0.0, 40.0)] public double PointLife { get; init; } = 8.0;
    public string[] StrongJunglers { get; init; } = ["Warwick", "Udyr", "Nunu", "LeeSin", "Shyvana", "Jax", "XinZhao", "Trundle"];

    /// <summary>
    /// 1.0.0.150: the skill order, camp spells, forms and start of the junglers read in Riot's games (UtilityBrain.Jungle150.cs); false: the
    /// ordinary rules.
    /// </summary>
    public bool JungleHabits { get; init; } = true;

    /// <summary>1.0.0.150: the junglers whose first full clear opens at blue at level one with Smite, clearable by the estimate or not.</summary>
    public string[] BlueOpeners { get; init; } = ["MonkeyKing"];

    public bool OpensAtBlue(string champion) => BlueOpeners.Any(name => name.Equals(champion, StringComparison.OrdinalIgnoreCase));

    /// <summary>The jungler of <paramref name="champion"/> opens at a buff.</summary>
    public bool OpensAtBuff(string champion) => BuffFirst.Trim().ToLowerInvariant() switch
    {
        "all" => true,
        "none" => false,
        _ => StrongJunglers.Any(name => name.Equals(champion, StringComparison.OrdinalIgnoreCase)),
    };

    public static BotTuning Easy { get; } = new()
    {
        Name = "easy", ThreatHealth = 0.6, AllinHealthFloor = 0.35, BurstShare = 1.0, FightOdds = 0.0, TradeBurst = 1.5, TradeBurstSpread = 2.5,
        TradePause = 5.0, TradePauseSpread = 15.0, TradeWaveCost = 0.2, ManaReserve = 0.2, UltBelow = 0.4, RetreatLow = 0.35,
        OutnumberedHealth = 0.75, PokeHealth = 0.45, ThinkEvery = 2.5, DodgeChance = 0.3, DodgeReaction = 0.4,
        Teamwork = 0.3, CalcError = 0.35, Misjudge = 0.25, AimError = 140.0, MoveSlop = 160.0, LastHitSlip = 0.6,
        PersonThreat = 1.5, PersonBurst = 1.35, FightRead = 0.9,
    };

    public static BotTuning Normal { get; } = new();

    public static BotTuning Hard { get; } = new()
    {
        Name = "hard", ThreatHealth = 0.4, AllinHealthFloor = 0.2, BurstShare = 0.65, FightHealth = 0.35, FightReach = 800.0, FightOdds = 1.35,
        TradeBurst = 3.5, TradeBurstSpread = 3.0, TradePause = 1.0, TradePauseSpread = 3.0, TradeWaveCost = 0.5, ManaReserve = 0.05,
        UltBelow = 0.7, RetreatLow = 0.2, OutnumberedHealth = 0.5, PokeHealth = 0.3, DodgeChance = 0.9, DodgeReaction = 0.15,
        Teamwork = 1.0, CalcError = 0.05, Misjudge = 0.03, AimError = 20.0, MoveSlop = 25.0, LastHitSlip = 0.04,
        PersonThreat = 1.15, PersonBurst = 1.1, FightRead = 0.08,
    };

    /// <summary>The game modes a profile may hold its own numbers for.</summary>
    public static readonly IReadOnlyList<string> Modes = ["rift", "treeline", "oldtreeline", "aram", "dominion"];

    /// <summary>The mode of a match, one of <see cref="Modes"/>.</summary>
    public static string ModeOf(int map, bool aram) => aram ? "aram" : map switch { 10 => "treeline", 4 => "oldtreeline", 8 => "dominion", _ => "rift" };

    /// <summary>What a built-in profile changes in one mode ("hard@aram"), on top of the profile.</summary>
    private static readonly Dictionary<string, Func<BotTuning, BotTuning>> ModeChanges = new(StringComparer.OrdinalIgnoreCase)
    {
        ["hard@rift"] = Reworked,
        ["normal@rift"] = own => Kept(own, Normal, Reworked(Hard) with
        {
            Name = "normal", CalcError = 0.24, Misjudge = 0.13, AimError = 68.0, MoveSlop = 52.0, LastHitSlip = 0.3, DodgeChance = 0.45, DodgeReaction = 0.36,
            Teamwork = 0.65, FightRead = 0.65, Glance = 2.8, Hesitate = 2.3, Slower = 0.18,
        }),
        ["easy@rift"] = own => Kept(own, Easy, Reworked(Hard) with
        {
            Name = "easy", CalcError = 0.35, Misjudge = 0.2, AimError = 100.0, MoveSlop = 70.0, LastHitSlip = 0.45, DodgeChance = 0.25, DodgeReaction = 0.45,
            Teamwork = 0.5, FightRead = 1.0, Glance = 4.0, Hesitate = 3.5, Slower = 0.3,
        }),
        ["hard@treeline"] = Bolder,
        ["hard@oldtreeline"] = t => Bolder(t) with { TreelineHolds = true },
        ["hard@dominion"] = Firmer,
    };

    /// <summary>What a tuning file has changed in a built-in profile stays changed over the profile's numbers for a mode.</summary>
    private static BotTuning Kept(BotTuning own, BotTuning builtIn, BotTuning changed)
    {
        var (mine, before) = (JsonSerializer.SerializeToNode(own, Json)!.AsObject(), JsonSerializer.SerializeToNode(builtIn, Json)!.AsObject());
        var changes = new JsonObject();
        foreach (var (key, value) in mine)
            if (key != nameof(Name) && value?.ToJsonString() != before[key]?.ToJsonString()) changes[key] = value?.DeepClone();
        return changes.Count == 0 ? changed : Merge(changed, changes, changed.Name);
    }

    /// <summary>
    /// 1.0.0.150 (owner, 23 December 2026: the bots' rework). On Summoner's Rift every level plays by the same rules, with the same will to win; a
    /// lower one errs more, sees less at once and takes longer. A dodge is no quicker than a person's reaction.
    /// </summary>
    private static BotTuning Reworked(BotTuning tuning) => tuning with { Rework = true, FairEyes = true, DodgeReaction = Math.Max(0.2, tuning.DodgeReaction) };

    /// <summary>
    /// 1.0.0.150 (23 December 2026): three a side on the Twisted Treeline. One of its bots died 0.08 times a minute, a player in Riot's games there 0.12 to
    /// 0.32 times: nearly every fight was left before anyone fell, and with nobody short of a hero no turret did. It goes into an even fight, stays in
    /// longer and walks farther to one.
    /// </summary>
    private static BotTuning Bolder(BotTuning tuning) => tuning with
    {
        TeamEngage = 0.0, TeamKeep = -0.5, TeamLeave = -0.8, TeamStay = -0.5, TeamJoin = 9.0, TeamSpent = 0.2,
        AllinHealthFloor = 0.12, RetreatLow = 0.12, OutnumberedHealth = 0.35, ThreatHealth = 0.25, FightReach = 1100.0, FightOdds = 1.7,
    };

    /// <summary>
    /// 1.0.0.150 (23 December 2026): five a side on the Crystal Scar. A fight at even strength was mostly poked at or left. It goes
    /// into one and stays in it longer; a lost one is still left. Against the bots without it: 24 games won and 8 lost, sides swapped. The games are hardly
    /// bloodier for it: 1.55 kills a minute between two such teams, 1.40 before, where a game of 1.0.0.152 has 4.4.
    /// </summary>
    private static BotTuning Firmer(BotTuning tuning) => tuning with { TeamEngage = 0.0, TeamKeep = -0.5, TeamLeave = -0.8, TeamStay = -0.4 };

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>The profiles: the built-in ones with the file's changes, and the file's own.</summary>
    public sealed class Set
    {
        private readonly Dictionary<string, BotTuning> _profiles;
        private readonly Dictionary<string, JsonObject> _modes;
        public string Source { get; }
        public string? Error { get; }

        internal Set(Dictionary<string, BotTuning> profiles, string source, string? error, Dictionary<string, JsonObject>? modes = null)
        {
            _profiles = profiles;
            _modes = modes ?? new(StringComparer.OrdinalIgnoreCase);
            Source = source;
            Error = error;
        }

        public IReadOnlyCollection<string> Names => _profiles.Keys;

        /// <summary>The named profile; an unknown or empty name: normal.</summary>
        public BotTuning this[string? name] =>
            name is { Length: > 0 } && _profiles.TryGetValue(name.Trim(), out var tuning) ? tuning : _profiles["normal"];

        /// <summary>The named profile as it plays a mode: the file's "name@mode" over the built-in one over the profile itself.</summary>
        public BotTuning this[string? name, string mode]
        {
            get
            {
                var tuning = this[name];
                if (ModeChanges.TryGetValue($"{tuning.Name}@{mode}", out var change)) tuning = change(tuning);
                return _modes.TryGetValue($"{tuning.Name}@{mode}", out var own) ? Merge(tuning, own, $"{tuning.Name}@{mode}") : tuning;
            }
        }
    }

    public static Set BuiltIn() => new(new(StringComparer.OrdinalIgnoreCase) { ["easy"] = Easy, ["normal"] = Normal, ["hard"] = Hard }, "built-in", null);

    /// <summary>The profiles of the file at <paramref name="path"/> (none or unreadable: the built-in ones, with the reason).</summary>
    public static Set Load(string? path)
    {
        var set = BuiltIn();
        if (path is null || !File.Exists(path)) return set;
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new JsonException("not a JSON object");
            var profiles = new Dictionary<string, BotTuning>(StringComparer.OrdinalIgnoreCase) { ["easy"] = Easy, ["normal"] = Normal, ["hard"] = Hard };
            var modes = new Dictionary<string, JsonObject>(StringComparer.OrdinalIgnoreCase);
            if (root["profiles"] is JsonObject listed)
                foreach (var (name, node) in listed)
                {
                    if (node is not JsonObject changes) continue;
                    if (name.Split('@') is [_, var mode])
                    {
                        if (!Modes.Contains(mode, StringComparer.OrdinalIgnoreCase)) throw new JsonException($"profile '{name}': unknown mode '{mode}'");
                        Merge(Normal, changes, name);
                        modes[name] = changes;
                        continue;
                    }
                    var basis = profiles.TryGetValue(name, out var own) ? own
                        : changes["base"]?.GetValue<string>() is { } b && profiles.TryGetValue(b, out var named) ? named : Normal;
                    profiles[name] = Merge(basis, changes, name) with { Name = name };
                }
            return new Set(profiles, path, null, modes);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException)
        {
            return new Set(set.Names.ToDictionary(n => n, n => set[n], StringComparer.OrdinalIgnoreCase), "built-in", $"{path}: {exception.Message}");
        }
    }

    /// <summary>A profile with a file's changes; the changes' "base" is the caller's to read.</summary>
    private static BotTuning Merge(BotTuning basis, JsonObject changes, string name)
    {
        var merged = JsonSerializer.SerializeToNode(basis, Json)!.AsObject();
        foreach (var (key, value) in changes)
        {
            if (key.Equals("base", StringComparison.OrdinalIgnoreCase)) continue;
            var known = merged.Select(p => p.Key).FirstOrDefault(k => k.Equals(key, StringComparison.OrdinalIgnoreCase))
                ?? throw new JsonException($"profile '{name}': unknown setting '{key}'");
            merged[known] = value?.DeepClone();
        }
        return merged.Deserialize<BotTuning>(Json)!;
    }

    /// <summary>The tuning file for a match: <c>AMBERLINE_BOT_TUNING</c>, else <c>bots-tuning.json</c> in the folder or up to five parents.</summary>
    public static string? Find(string? folder)
    {
        if (Environment.GetEnvironmentVariable("AMBERLINE_BOT_TUNING") is { Length: > 0 } explicitPath) return explicitPath;
        var directory = folder is null ? null : new DirectoryInfo(folder);
        for (var level = 0; directory is not null && level <= 5; level++, directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "bots-tuning.json");
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }
}

/// <summary>
/// Self-play may set this number, within these bounds (the <c>tune</c> tool). Only a decision carries it: what makes a bot human (sight,
/// reaction, clicks, aim, its mistakes) is never marked, so that no tuned bot wins by being quicker or seeing more.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class TunableAttribute(double min, double max) : Attribute
{
    public double Min { get; } = min;
    public double Max { get; } = max;
}
