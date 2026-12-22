using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation.Combat;

namespace Amberline.Simulation.Buffs;

public sealed partial class BuffLifecycle
{
    /// <summary>
    /// The end of one simulation tick (ProductionMatchComposition.Tick, after the scripts and the buff hooks have run): the expiries held in an
    /// earlier tick go out now, unless a re-add took their slot (the wire grace of <c>TickBuffs</c>), and the step counter advances.
    /// </summary>
    public void EndTick()
    {
        if (_renewalRemovals.Count > 0)
            foreach (var removal in _renewalRemovals.Where(held => held.Frame is null && held.Tick < _tick).ToArray())
                SendHeld(removal);
        _tick++;
        _stepOpen = false;
    }

    /// <summary>
    /// Batch 906: the start of one simulation step (<c>ProductionSimulationDriver.Tick</c>, right after the clock advances). A timer set from
    /// here to its holder's buff pass is set at this step's time, so that pass does not count it (<see cref="TickBuffs"/>); the marks of the
    /// timers set before (between two steps, or after their holder's pass in the step before) are cleared, and the pass counts those.
    /// </summary>
    public void BeginTick()
    {
        foreach (var unit in _world.Entities.Values)
            foreach (var buff in unit.Buffs)
                buff.TimerSet = false;
        _stepOpen = true;
    }

    // The type of Guardian Angel's HasBeenRevived marker. Riot's 1.0.0.150/151 replays never send it, the 300 s are on the item's slot
    // (150/scripts/Patches/GuardianAngel.lua); the 1.0.0.132 script adds it as BUFF_CombatEnchancer.
    private const BuffType RevivedMarkerType = BuffType.Internal;

    // Batch 906: between BeginTick and EndTick (a simulation step of the driver). A pass outside a step counts every timer.
    private bool _stepOpen;

    /// <summary>
    /// One buff pass over <paramref name="unit"/>: the update hooks, the host-filled periodics and the timers.
    /// <para>
    /// Batch 906 (both lines): a step's pass does not count down a timer set earlier in the same step (<see cref="BuffState.TimerSet"/>,
    /// <see cref="BeginTick"/>): no time has passed for it. Its later counts end at zero within rounding (<see cref="BuffState.CountDown"/>),
    /// so it holds its buff for its duration in whole steps, counting its own. Before, the pass also counted a timer set in its own step, so
    /// the count reached zero on the last step of the buff's life, and the rounding of the repeated 1/30 s subtraction decided that step: a
    /// positive leftover kept it (0.1 to 1.1 s, 2.9 s and up), a zero or negative one dropped it (1.2 to 2.8 s), and a duration that is not a
    /// whole number of steps lost its part step (0.25 s held 7 steps). A buff re-added on the period of its own duration was missing for one
    /// step: Siege Commander's 2 s debuff every 2 s, Sona's 0.25 s auras on the 8-step gaps of their 0.25 s periodic. A timer set after its
    /// holder's pass or between two steps counts exactly as before. Reconstruction: retail's buff manager is server code the client does not
    /// hold; the shipped scripts re-add these buffs on exactly their duration, which holds only when the re-add meets the live buff.
    /// </para>
    /// </summary>
    public void TickBuffs(Entity unit, double dt, bool push = false)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (!double.IsFinite(dt) || dt < 0.0) throw new ArgumentOutOfRangeException(nameof(dt));
        // The popped shield is the shipped script's WillRemove interval (BansheesVeil.luaobj, SpellShield.luaobj): the flag stays until the
        // script's BuffOnUpdateStats swaps the shield out at its 0.25 s poll, so it is re-read from the script instances, not cleared.
        if (unit.ItemState.SpellShieldPopped) unit.ItemState.SpellShieldPopped = _services.Champions.SpellShieldPopped(unit);
        // 1.0.0.150: the removes of the buffs this pass ends go out at its end (EndsOnPassEnd).
        var pass = HoldsExpiryOneStep ? null : new object();
        try { TickBuffsOf(unit, dt, push, pass); }
        finally { if (pass is not null) FlushRenewalRemovals(pass); }
    }

    private void TickBuffsOf(Entity unit, double dt, bool push, object? pass)
    {
        foreach (var buff in unit.Buffs.ToArray())
        {
            // Champion and damage callbacks can remove buffs and reuse their
            // slots. Only the original, still-active instance may tick or expire.
            if (!unit.Buffs.Contains(buff)) continue;
            // Taunt.luaobj BuffOnUpdateStats: SpellBuffRemoveCurrent once the attacker (the buff's caster) is dead.
            if (buff.Type == BuffType.Taunt && _world.Get(buff.CasterNetId) is not { Alive: true })
            {
                RemoveBuff(unit, buff.Slot);
                continue;
            }
            _services.Champions.OnBuffTick(unit, buff, dt);
            if (!unit.Buffs.Contains(buff)) continue;
            var payload = buff.Payload;
            if (payload.Has(BuffPayloadField.CrippleReduction))
            {
                payload.CrippleAge += dt;
                var value = payload.CrippleReduction * Math.Max(0.25, 1.0 -
                    Math.Floor(payload.CrippleAge) * 0.25);
                if (value != payload.MoveSpeedMult)
                {
                    ReverseBuffStats(unit, payload);
                    payload.MoveSpeedMult = value;
                    payload.AttackSpeedMult = value;
                    ApplyBuffStats(unit, payload);
                    RefreshMovementSpeed(unit, push: true);
                    if (unit.UnitType != UnitType.Hero) _services.Effects.SendAttackSpeed(unit);
                }
            }
            // A buff whose own BuffOnUpdateActions schedules its periodics (BBExecutePeriodically, SummonerDot's five
            // true-damage pulses) applies them through the script; the payload only reports them. Running this ticker
            // as well landed every pulse twice (batch 142 part 2).
            if (payload.Period > 0.0 && !payload.ScriptSchedulesPeriodic)
            {
                // Patch-126 BBExecutePeriodically proto 0.70 seeds
                // LastTimeExecuted on the first BuffOnUpdate, executes the
                // child immediately, and runs at most one delayed child per
                // update while retaining overdue time.
                var immediatePeriodic = buff.Name is "Mourning";
                var firstImmediateUpdate = immediatePeriodic &&
                    !payload.Has(BuffPayloadField.PeriodElapsed);
                var activeDt = Math.Min(dt, Math.Max(0.0, buff.ExpiresAt));
                var elapsed = payload.PeriodElapsed + activeDt;
                var ticks = firstImmediateUpdate
                    ? 1
                    : (int)Math.Floor(elapsed / payload.Period);
                if (immediatePeriodic) ticks = Math.Min(1, ticks);
                payload.PeriodElapsed = firstImmediateUpdate
                    ? 0.0
                    : elapsed - ticks * payload.Period;
                // Batch 212: no pulse cap (the shipped periodic is uncapped). This clock is clipped at ExpiresAt, so a pulse
                // due exactly at expiry runs here. Reconstruction: BbBaseLibrary.ExecutePeriodically does not run it; the
                // expiry order is not recovered. Only host-filled payloads reach this ticker; no shipped script does.
                var changed = false;
                if (ticks > 0 && unit.Alive)
                {
                    var oldHealth = unit.Health;
                    var oldMana = unit.Mana;
                    var healingPerTick = payload.HpPerTick + unit.MaxHealth * payload.HpPercentPerTick;
                    var multiplier = _services.Combat.HealingMultiplier(unit);
                    // Keep each tick's native integer heal-stat addition even when
                    // a coarse scheduler step catches up several ticks at once.
                    if (healingPerTick * multiplier > 0.0)
                        for (var tick = 0; tick < ticks && unit.Health < unit.MaxHealth; tick++)
                            Healing.Apply(unit, healingPerTick * multiplier, _world.Get(buff.CasterNetId));
                    if (payload.ResourceDomain != BuffResourceDomain.Mana || UsesMana(unit))
                        unit.Mana = Math.Min(unit.MaxMana, unit.Mana + ticks * payload.MpPerTick);
                    changed = unit.Health != oldHealth || unit.Mana != oldMana;
                    if (payload.DamagePerTick > 0.0)
                    {
                        for (var tick = 0; tick < ticks && unit.Alive && unit.Buffs.Contains(buff); tick++)
                            _services.Combat.ApplyPeriodicDamage(new PeriodicDamageRequest(
                                unit, buff.CasterNetId, unit.NetId, payload.DamagePerTick,
                                payload.DamageType, payload.SourceKind, payload.SpellOwnerNetId,
                                payload.SourceIsPeriodic, payload.DamageOrigin));
                    }
                }
                if (changed && push && unit.UnitType == UnitType.Hero) _heroStats.Push(unit);
            }
            if (!unit.Buffs.Contains(buff)) continue;
            // Batch 906: a timer set earlier in this step is left whole.
            if (_stepOpen && buff.TimerSet) buff.KeepWhole();
            else buff.CountDown(dt);
            buff.TimerSet = false;
            // 1.0.0.150: a timer that ran out ends on its holder's pass (ExpiryPassDue), not on the step it reaches zero.
            if (HasRunOut(buff) && HolderPassDue(unit) && !ContinueAmmo(unit, buff))
            {
                // Reconstruction (wire grace): a buff whose wire copy carries a margin is one a script or a poll re-adds on a period. Its remove
                // waits one step for that re-add, which takes the held slot and renews the client's copy (TakeRenewalSlot, AsHeldBuffUpdate); a
                // lone expiry is sent one step late (EndTick). The server's expiry is not moved. Retail's order here is not recovered; retail
                // footage shows no flicker.
                // 1.0.0.150: not on the holder's pass (ExpiryPassDue): the remove leaves in this frame, as Riot's did (HoldsExpiryOneStep).
                if (pass is not null) HoldRemoval(unit, buff.Slot, frame: pass);
                else if (buff.Payload.WireDurationMargin > 0.0) HoldRemoval(unit, buff.Slot, frame: null);
                else RemoveBuff(unit, buff.Slot);
            }
        }
    }

    /// <summary>
    /// The wire grace above holds a lone expiry's remove one step for a re-add, which only a timer that ends on its own step needs. 1.0.0.150
    /// (Riot 150/151 replays, 20 December 2026): a buff that ends on its holder's pass (<see cref="ExpiryPassDue"/>) sends its remove in that
    /// frame. Urgot's R: the target's Suppression and UrgotSwapTarget (1 s) end in the frame of the UrgotSwapExecute add of UrgotSwap2's end
    /// (replay 151 ac911a2d, 3 of 3 casts); ours left one step later, held. Over 17 247 timed buffs of the 150/151 replays, Riot's remove comes
    /// 0 to 8 frames after the sent duration, 613 of them in the frame the duration ends; ours never came before the next step. A re-add on the
    /// pass meets the lapsed buff before this (<see cref="EndLapsed"/>, unchanged).
    /// </summary>
    private bool HoldsExpiryOneStep => ExpiryPassDue is null;

    // 1.0.0.150 (Riot 151 replay ac911a2d, Urgot's R, 3 of 3): a buff the holder's pass ends runs its deactivation at once, but its remove
    // (0x79) leaves at the end of that pass, after the update hooks of the holder's other buffs: UrgotSwapExecute's end sent Slow (its
    // OnBuffDeactivate), then the two arrows UrgotSwapMissile's update casts (0x3A), then the 0x79; ours sent the 0x79 before the arrows. The
    // slot stays reserved until the remove leaves (HoldRemoval).

    /// <summary>
    /// 1.0.0.150 (Riot 150/151 spectator replays, 20 December 2026): a buff whose timer ran out is removed on its holder's next update pass
    /// (<c>SpellSystem.SelfUpdateDue</c>, the same pass its <c>BuffOnUpdateActions</c> runs on), not on the step its timer reaches zero.
    /// Over 88 873 timed buffs (add 0xB4 to remove 0x79, no renewal between) the remove comes 0 to 0.27 s after the sent duration, spread
    /// evenly over one pass: Brand's Pillar of Flame blast 0.53 to 0.76 s after the cast for a 0.5 s buff, a 5.1 s buff living 5.14 to
    /// 5.37 s. Null (a stand-alone lifecycle with no spell system) ends a timer on its step, as before.
    /// </summary>
    public Func<Entity, bool>? ExpiryPassDue { get; set; }

    private bool HolderPassDue(Entity unit) => ExpiryPassDue?.Invoke(unit) ?? true;

    // 1.0.0.150: a pass that falls exactly on the end does not end the buff, the next one does. Our pass is 8 steps of 1/30 s (0.267 s), so it meets
    // the end of a 4 s buff at each cast made on a pass; Riot's pass (0.26 s) falls 0.1 s short of it and ends the buff at 4.16 s. A buff that ended
    // there went before the last update of another unit's buff that reads it: Soul Shackles (3 s) found Morgana's SoulShacklesOwner gone and did not
    // stun, where Riot's servers stunned at the end of 91 of 98 chains held for 3 s (150 to 152 replays).
    private bool HasRunOut(BuffState buff) =>
        buff.ExpiresAt <= (ExpiryPassDue is null || buff.Type == BuffType.AmmoStack ? 0.0 : -1e-9);

    /// <summary>
    /// 1.0.0.150: a buff of this name on <paramref name="unit"/> whose timer ran out and that waits for its holder's pass (see
    /// <see cref="ExpiryPassDue"/>) ends now, the way that pass would end it, before a new add of the same name. Riot's replays show the
    /// pair in one frame (remove 0x79 then add 0xB4, 0 to 3 ms apart): Sona's 0.25 s auras re-added on each 0.26 s pass of their caster,
    /// 6 606 of 6 841 removes. Without this the add met the lapsed buff and renewed it in place.
    /// </summary>
    public void EndLapsed(Entity unit, string name)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (ExpiryPassDue is null) return;
        foreach (var buff in unit.Buffs.ToArray())
        {
            if (!unit.Buffs.Contains(buff) || buff.ExpiresAt > 0.0 || !string.Equals(buff.Name, name, StringComparison.Ordinal)) continue;
            if (buff.Type == BuffType.AmmoStack) continue;
            if (buff.Payload.WireDurationMargin > 0.0) HoldRemoval(unit, buff.Slot, frame: null);
            else RemoveBuff(unit, buff.Slot);
        }
    }

    /// <summary>
    /// An ammo buff (<c>BUFF_AmmoStack</c>) whose timer ran out does not end: its script's <c>BuffOnUpdateAmmo</c> adds the next charge and renews the
    /// timer (E14). The client shows the stack count minus one for this buff type (the HUD loop),
    /// so N charges are N + 1 stacks and the scripts' own counts are the charge arithmetic. A buff whose hook did not renew it ends as a buff does that
    /// ran out (the script has no hook, or it chose not to recharge). The hook is <c>BuffOnUpdateAmmo</c>, named in the shipped spell scripts (MissileBarrage, KarmaChakraCharge, AkaliShadowDance).
    /// Reconstruction: the moment it runs is not shipped; the client has no
    /// ammo field (nothing in <c>SpellData</c>, <c>SpellDataInst</c> or the replication tables), only this count rule.
    /// </summary>
    private bool ContinueAmmo(Entity unit, BuffState buff)
    {
        if (buff.Type != BuffType.AmmoStack) return false;
        _services.Champions.OnAmmoTimer(unit, buff);
        return unit.Buffs.Contains(buff) && buff.ExpiresAt > 0.0;
    }

    /// <summary>
    /// Replays authoritative buffs after an entity's network object becomes
    /// visible. FX and Zhonya animation state are deliberately sent only when
    /// the add packet was accepted by the effect boundary.
    /// </summary>
    public void SyncUnitBuffs(Entity unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (!_services.Effects.IsWireReady(unit)) return;
        foreach (var buff in unit.Buffs.ToArray())
        {
            var count = buff.Stacks > 0 ? buff.Stacks :
                buff.Payload.Stacks > 0 ? buff.Payload.Stacks : 1;
            if (!_services.Effects.SendBuffAdd(unit, buff, count)) continue;
            _services.Effects.EnsureBuffFx(unit, buff);
            if (buff.Name == "ZhonyasRingShield")
                _services.Effects.PauseAnimation(unit, true);
        }
    }
}
