// Amber Classic. Robot rules asked for on the 1.0.0.150 line (owner, 20 December 2026): LeBlanc keeps her passive's stealth, Nocturne
// engages with Paranoia from afar.
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class UtilityBrain
{
    // --- LeBlanc's Mirror Image (owner, 20 December 2026: "the clone comes out too early, the stealth drops too early") ---

    /// <summary>The internal buff of LeBlanc's passive while she is stealthed (Spells/LeblancMIApplicator.luaobj, 0.5 s).</summary>
    private const string MirrorImageStealth = "LeblancMIApplicator";

    /// <summary>
    /// Mirror Image stealths LeBlanc for 0.5 s and makes the image when it ends; any spell cast in between ends it at once
    /// (LeblancMIApplicator's BuffOnSpellCast removes the buff, as on Riot's server: 14 of 79 triggers in the 151/152 replays were cut
    /// short that way). A robot that casts on reflex under 40% health wasted it every time, so while the buff is up the decision keeps
    /// only its walks, attacks and stops: no spell, summoner spell or Recall from <paramref name="from"/> on.
    /// </summary>
    private static void HoldMirrorImage(Observation o, List<BrainAction> acts, int from)
    {
        if (!o.Self.Buffs.Contains(MirrorImageStealth)) return;
        for (var i = acts.Count - 1; i >= from; i--)
            if (acts[i].Kind is BrainActionKind.Cast or BrainActionKind.Summoner) acts.RemoveAt(i);
    }

    // --- Nocturne's Paranoia (owner, 20 December 2026: "a very good engage from afar, on an isolated or low target; on a gank too") ---

    private const string ParanoiaCast = "NocturneParanoia", ParanoiaDash = "NocturneParanoia2";
    private static readonly double[] ParanoiaReach = [2000.0, 2750.0, 3500.0]; // NocturneParanoia.inibin CastRange1-3 (1.0.0.150)
    private const double ParanoiaShortest = 700.0, ParanoiaAlone = 1200.0, ParanoiaLow = 0.4, ParanoiaHealth = 0.45, ParanoiaWindow = 4.0;
    private uint _paranoiaPrey;
    private double _paranoiaUntil = -100;

    /// <summary>
    /// Paranoia's first cast (darkness, 4 s) goes off for a visible enemy champion 700 to the rank's range away (2000/2750/3500) that is
    /// low (under 40%), alone (no other enemy champion within 1200 of it), the target of the robot's or an ally jungler's gank, or fought by
    /// an ally under 70%. Not on one under an enemy turret above 25%, nor where its side outnumbers the robot's; the robot needs 45% health
    /// and does not do it in a retreat. The lowest such champion first. The second cast (the slot then reads NocturneParanoia2) dashes on
    /// that champion, or on the lowest enemy champion in reach if it is gone.
    /// </summary>
    private bool Paranoia(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        var r = o.Self.Spells[Ultimate];
        if (me.Dead || o.Self.Casting || !r.Ready || r.Rank == 0 || o.Time - _slotTried[Ultimate] < 0.5 || o.Time - _slotRefused[Ultimate] < 2.0)
            return false;
        var reach = r.Range > 1000.0 && r.Range < 4000.0 ? r.Range : ParanoiaReach[Math.Clamp(r.Rank, 1, 3) - 1];
        bool InReach(UnitView e) => !e.Dead && e.Kind == UnitKind.Hero && e.Targetable && e.Visible &&
            Distance(e.Position, me.Position) <= reach + e.Radius;
        if (r.Name.Equals(ParanoiaDash, StringComparison.OrdinalIgnoreCase))
        {
            var prey = Enemy(o, _paranoiaPrey) is { } chosen && o.Time < _paranoiaUntil && InReach(chosen) ? chosen
                : o.Enemies.Where(InReach).OrderBy(e => e.HealthFraction).FirstOrDefault();
            if (prey is null) return false;
            acts.Add(BrainAction.Cast(Ultimate, prey.Position, prey.Id));
            _slotTried[Ultimate] = o.Time;
            Task = "paranoia-dash";
            return true;
        }
        if (!r.Name.Equals(ParanoiaCast, StringComparison.OrdinalIgnoreCase) || me.HealthFraction < ParanoiaHealth || _option == Option.Retreat)
            return false;
        UnitView? best = null;
        foreach (var e in o.Enemies)
        {
            if (!InReach(e) || Distance(e.Position, me.Position) < ParanoiaShortest) continue;
            if (UnderEnemyTurret(o, e.Position, 0.0) && e.HealthFraction >= 0.25) continue;
            var alone = !o.Enemies.Any(x => x.Id != e.Id && !x.Dead && x.Kind == UnitKind.Hero && Distance(x.Position, e.Position) < ParanoiaAlone);
            var low = e.HealthFraction < ParanoiaLow;
            var ganked = o.Time < _gankUntil && Distance(_gankPoint, e.Position) < 1500.0;
            var fought = e.HealthFraction < 0.7 && o.Allies.Any(a => !a.Dead && Distance(a.Position, e.Position) < 900.0 &&
                (a.AttackTarget == e.Id || e.AttackTarget == a.Id));
            if (!(alone || low || ganked || fought)) continue;
            var side = 1 + o.Allies.Count(a => !a.Dead && a.Kind == UnitKind.Hero && Distance(a.Position, e.Position) < ParanoiaAlone);
            var theirs = o.Enemies.Count(x => !x.Dead && x.Kind == UnitKind.Hero && Distance(x.Position, e.Position) < ParanoiaAlone);
            if (side < theirs) continue;
            if (best is null || e.HealthFraction < best.HealthFraction) best = e;
        }
        if (best is null) return false;
        acts.Add(BrainAction.Cast(Ultimate, me.Position, me.Id));
        _slotTried[Ultimate] = o.Time;
        _paranoiaPrey = best.Id;
        _paranoiaUntil = o.Time + ParanoiaWindow;
        Say(o, "paranoia", $"J'arrive sur {Pretty(best.Champion)}", $"Ulting on {Pretty(best.Champion)}", 60.0);
        Task = "paranoia";
        return true;
    }
}
