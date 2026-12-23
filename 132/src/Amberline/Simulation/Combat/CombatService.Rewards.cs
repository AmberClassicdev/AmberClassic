using Amberline.Core;
using Amberline.Simulation.Ai;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Stats;

namespace Amberline.Simulation.Combat;

public sealed partial class CombatService
{
    private int _scriptGoldHold;
    private readonly List<(Entity Hero, double Gold)> _heldScriptGold = [];

    /// <summary>
    /// <c>BBIncGold</c>: the script's gold joins the hero's gold and earned total through the award the kills use, and a 0x25 (UnitAddGold) goes out
    /// for it. Recorded 1.0.0.132 games (264 games, 20 December 2026): every script grant names no unit (the source field is 0: Second Sight's 2,
    /// Smite's 10, Parley's 4 to 8) and follows the base gold of the death that triggered it (Second Sight 4 660 times after, never before; Smite
    /// 538 after, 3 before; Parley 1 586 after, never before). Here it named the unit the gold came from and could go out first. A grant made
    /// while a death is being resolved is held until that death's own grants are out (<see cref="Kill"/>). A caller with no source (the Dominion
    /// capture points, the tutorial quests) still sends no packet: those grants were not isolated in the recordings.
    /// </summary>
    public bool AwardHeroGold(Entity hero, double gold, Entity? source)
    {
        var awarded = AwardHeroProgress(hero, gold: gold);
        if (source is null) return awarded;
        if (_scriptGoldHold > 0) _heldScriptGold.Add((hero, gold));
        else if (_transport.IsWireReady(hero)) _transport.SendScriptGold(hero, gold);
        return awarded;
    }

    private void SendHeldScriptGold()
    {
        if (_heldScriptGold.Count == 0) return;
        var held = _heldScriptGold.ToArray();
        _heldScriptGold.Clear();
        foreach (var (hero, gold) in held)
            if (_transport.IsWireReady(hero)) _transport.SendScriptGold(hero, gold);
    }

    /// <summary>The total experience a hero needs for <paramref name="level"/> on this match's curve.</summary>
    public double ExperienceThreshold(int level) => _progression.ExperienceThreshold(level);

    public bool AwardHeroProgress(Entity hero, double gold = 0.0, double experience = 0.0,
        bool allowExperienceWhileDead = false)
    {
        ArgumentNullException.ThrowIfNull(hero);
        if (!hero.Alive && !allowExperienceWhileDead) experience = 0.0;
        if (gold == 0.0 && experience == 0.0) return false;
        ApplyGold(hero, gold);
        hero.Experience += experience * (1.0 + ExperienceBonus(hero));
        while (hero.Level < 18 &&
            hero.Experience >= _progression.ExperienceThreshold(hero.Level + 1))
        {
            hero.Level++;
            hero.SkillPoints++;
            if (_transport.IsWireReady(hero)) _transport.SendLevelUp(hero);
            var stats = _heroStats ?? throw new InvalidOperationException(
                "hero level transitions require the match HeroStatsService");
            stats.Refresh(hero);
            if (_transport.IsWireReady(hero)) _transport.SendHeroStats(hero);
            _hooks.OnLevelChanged(hero);
        }
        // Gold and experience travel together here (a kill, an assist, a script's BBIncGold, a balance tool), so this
        // one block is the replication both of them were waiting for.
        if (_transport.IsWireReady(hero)) _transport.SendHeroGoldExp(hero);
        return true;
    }

    /// <summary>
    /// Income and team rewards: the gold itself, then its replication at once (see <see cref="ReplicateGold"/>).
    /// A caller that publishes gold and experience in one block (<see cref="AwardHeroProgress"/>) applies the gold
    /// through <see cref="ApplyGold"/> instead.
    /// </summary>
    private void GrantGold(Entity hero, double amount)
    {
        ApplyGold(hero, amount);
        ReplicateGold(hero);
    }

    private static void ApplyGold(Entity hero, double amount)
    {
        hero.Gold += amount;
        hero.MatchStatistics.RecordGoldEarned(amount);
    }

    /// <summary>
    /// Retail replicates a hero stat when it changes (the replication manager pushes the variable that moved). The
    /// owner's HUD draws the whole gold, <c>floor(mGold)</c> into <c>GoldCurrent_%d</c> with no smoothing of its own,
    /// so the new figure reaches the client the moment that whole value moves — every source: ambient gold, gold per
    /// ten, a kill, an assist, a turret's team reward, a sale, an item script — and nothing at all while it does not.
    /// The delta is gold alone; the periodic hero block is not resent for it.
    /// </summary>
    private void ReplicateGold(Entity hero)
    {
        if (!_transport.IsWireReady(hero)) return;
        if (hero.ReplicatedGold is double sent &&
            Entity.ShownGold(sent) == Entity.ShownGold(hero.Gold))
            return;
        hero.MarkReplicatedGold();
        _transport.SendHeroGold(hero);
    }

    private Entity[] ResolveChampionExperienceRecipients(Entity victim, Entity killer,
        IReadOnlyList<Entity> assistants)
    {
        var recipients = new Dictionary<uint, Entity>();
        if (killer.UnitType == UnitType.Hero &&
            WorldState.IsEnemy(killer, victim))
            recipients[killer.NetId] = killer;
        foreach (var assistant in assistants)
        {
            if (assistant.UnitType == UnitType.Hero &&
                WorldState.IsEnemy(assistant, victim))
                recipients[assistant.NetId] = assistant;
        }

        foreach (var hero in _world.Heroes())
        {
            if (!hero.Alive || !WorldState.IsEnemy(hero, victim)) continue;
            if (DistanceSquared(hero.Position, victim.Position) >
                ChampionExperienceShareRadius * ChampionExperienceShareRadius) continue;
            recipients[hero.NetId] = hero;
        }
        return recipients.Values.ToArray();
    }

    /// <summary>
    /// Batch 771: who shares a dead camp monster's experience reward (<see cref="Entity.ExperienceReward"/>: its record's ExpGivenOnDeath and
    /// what its scripts added, BBIncPermanentExpReward). The 1.0.0.132 Summoner's Rift NeutralMinionDeath pays nothing any more (126 paid
    /// its DefaultNeutralMinionValues column through GiveExpToNearHeroesFromNeutral, HERO_EXP_RADIUS 800), so the death award pays it: the
    /// living champions of the reward team within the monster's own range (<see cref="NeutralExperienceRadiusOf"/>; 400 for the camps, V1.0.0.130:
    /// "reduced the experience range of monsters to 400 from 800", and 2000 for the Dragon and the Baron), and the champion credited with the kill wherever it stands (V1.0.0.130: the killer always receives
    /// experience). Reconstruction: the server's award is not in the shipped files; the share is the map's shared-unit table with the solo
    /// factor 1.0, the split GiveExpToNearHeroesFromNeutral pays (LevelScriptHost.ShareNeutralExperience).
    /// </summary>
    private Entity[] NeutralExperienceRecipients(Entity monster, Entity? killer, Team? rewardTeam)
    {
        var radius = NeutralExperienceRadiusOf(monster);
        var recipients = _world.Heroes()
            .Where(hero => hero.Alive && rewardTeam is Team team && hero.Team == team &&
                DistanceSquared(hero.Position, monster.Position) <= radius * radius)
            .ToList();
        if (killer is { UnitType: UnitType.Hero } && killer.Team == rewardTeam && !recipients.Contains(killer)) recipients.Add(killer);
        return recipients.ToArray();
    }

    /// <summary>
    /// The range a monster's experience is shared over: its own record's <c>Data*ExperienceRadius</c>, and
    /// <see cref="NeutralExperienceShareRadius"/> (400) where the record names none. The 1.0.0.132 files give the Dragon and the Worm 2000 and the
    /// other ten monsters that carry the key 400. Recorded 1.0.0.132 games (136 games, 22 December 2026) agree: champions of the killer's
    /// team standing between 400 and 2000 units from a dead Dragon or Baron take their share, and next to none past 2000 (2 of 365).
    /// </summary>
    private double NeutralExperienceRadiusOf(Entity monster) =>
        _gameData.OptionalChampion(monster.Name) is { } record &&
        record.Raw.TryGetValue(Data.InibinReader.KeyHash("Data*ExperienceRadius"), out var radius) && radius.IsNumeric && radius.AsDouble() > 0.0
            ? radius.AsDouble() : NeutralExperienceShareRadius;

    // Map1 Constants.var gcd_PercentEXPBonusMinimum (-1) and gcd_PercentEXPBonusMaximum (5): "the lowest/highest EXPBonus
    // Percent Mod" the sum can reach. The stock client only copies them into its global data, so the clamp itself
    // is the server's (Reconstruction: placed on the summed bonus, loadout plus PositiveChampionDelta). The catch-up's
    // 0.05 x T is PositiveChampionDelta.luaobj's own IncPercentEXPBonus row, part of the loadout figure since batch 159
    // part 3; the hand-written TeamSizeCatchUp.ExperiencePercent reader that stood in for it is gone.
    private double ExperienceBonus(Entity hero)
    {
        var values = _gameData.LevelConstants.Values;
        return Math.Clamp(hero.LoadoutExperiencePercent,
            values["gcd_PercentEXPBonusMinimum"], values["gcd_PercentEXPBonusMaximum"]);
    }

    private static double GoldPer10Bonus(Entity hero) => hero.LoadoutGoldPer10;
}
