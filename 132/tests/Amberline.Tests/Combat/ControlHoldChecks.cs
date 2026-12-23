using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Network.Protocol;
using Amberline.Simulation.Spells;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.132: a click given under a control effect is kept and carried out two steps after it, a spell is not (ProductionGameplayDispatcher.
/// ControlHold, which holds the counts of the recorded games).
/// </summary>
public static class ControlHoldChecks
{
    /// <summary>The champion, slot and buff type of an enemy spell for each control effect.</summary>
    private static readonly (string Name, string Foe, int Slot, BuffType Type)[] Controls =
    [
        ("stun", "Sion", 0, BuffType.Stun),
        ("fear", "FiddleSticks", 0, BuffType.Fear),
        ("taunt", "Rammus", 2, BuffType.Taunt),
        ("suppression", "Malzahar", 3, BuffType.Suppression),
        ("root", "Morgana", 0, BuffType.Net),
        ("charm", "Ahri", 2, BuffType.Taunt),
        ("knock-up", "Alistar", 0, BuffType.Stun),
    ];

    private sealed class Scene : IDisposable
    {
        public Scene(string champion, string foe, double range = 300.0)
        {
            Match = new Match(champion, foeChampion: foe);
            Hero.Level = 9;
            Match.Learn(5);
            for (var slot = 0; slot < 4; slot++) Foe.SpellRanks[slot] = slot == 3 ? 3 : 5;
            Foe.Mana = Foe.MaxMana = 5000.0;
            Hero.MaxHealth = Hero.Health = Foe.MaxHealth = Foe.Health = 50000.0;
            Foe.Position = new Position2(Hero.Position.X + range, Hero.Position.Z);
            Match.Ally.Position = new Position2(Hero.Position.X - 1500.0, Hero.Position.Z);
            Match.Runtime.HeroStats.Refresh(Hero, push: false);
            Capture = Observe(Match, Team.Order, Hero);
            Match.Advance(0.5);
            var view = Match.Runtime.Session.Participants[0].View;
            view.Known.Add(Foe.NetId);
            view.Visible.Add(Foe.NetId);
        }

        public Match Match { get; }
        public WireCapture Capture { get; }
        public Entity Hero => Match.Hero;
        public Entity Foe => Match.Foe;
        public double Now => Match.Now;

        /// <summary>The enemy's spell lands on the hero, and two steps pass under its effect.</summary>
        public void Control(int slot, BuffType type)
        {
            TestAssert.True(Match.Cast(slot, Hero, Foe), $"{Foe.ChampionName}: slot {slot} is cast");
            for (var step = 0; step < 60 && !Under(type); step++) Match.Advance(Step);
            TestAssert.True(Under(type), $"{Foe.ChampionName}: slot {slot} gives {type} (it has {string.Join(", ", Hero.Buffs.Select(buff => $"{buff.Name} {buff.Type}"))})");
            Match.Advance(2 * Step);
        }

        public bool Under(BuffType type) => Hero.Buffs.Any(buff => buff.Type == type);

        /// <summary>Runs to the step in which the effect ended; its time is the time of that step's packets.</summary>
        public double End(BuffType type)
        {
            for (var step = 0; step < 200 && Under(type); step++) Match.Advance(Step);
            TestAssert.False(Under(type), $"{type} ends");
            return Now;
        }

        /// <summary>A click through the session, as the client's order packet.</summary>
        public void Click(byte order, Position2 at, uint target = 0)
        {
            var packet = ClientGameplayPackets.MoveOrder(Hero.NetId, order, at, target);
            Match.Runtime.Session.DispatchGameplay(1, 1, packet.Plaintext.Span, Match.Runtime.Dependencies.Gameplay);
        }

        /// <summary>A spell key through the session, as the client's cast packet.</summary>
        public void Press(int slot, Entity? target = null, Position2? at = null, bool summoner = false)
        {
            var point = at ?? target?.Position ?? Hero.Position;
            var payload = new byte[34];
            payload[0] = 0xA3;
            BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(1), Hero.NetId);
            payload[5] = (byte)(slot << 1 | (summoner ? 1 : 0));
            foreach (var offset in new[] { 6, 18 })
            {
                BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(offset), (float)point.X);
                BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(offset + 8), (float)point.Z);
            }
            BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(30), target?.NetId ?? 0);
            Match.Runtime.Session.DispatchGameplay(1, 1, payload, Match.Runtime.Dependencies.Gameplay);
        }

        private IEnumerable<(double At, byte[] Bytes)> Sent(double after) => Capture.Packets
            .Where(entry => entry.At > after + 1e-9 && entry.Packet.Plaintext.Length >= 9)
            .Select(entry => (entry.At, entry.Packet.Plaintext.ToArray()))
            .Where(entry => BinaryPrimitives.ReadUInt32LittleEndian(entry.Item2.AsSpan(1)) == Hero.NetId);

        public List<double> Casts(double after) => Sent(after).Where(entry => entry.Bytes[0] == SpellPackets.CastSpellAnswerOpcode)
            .Select(entry => entry.At).ToList();

        /// <summary>The hero's routes toward <paramref name="point"/>.</summary>
        public List<double> Walks(double after, Position2 point) => Sent(after)
            .Where(entry => entry.Bytes[0] == VisionPackets.WaypointListOpcode && (entry.Bytes.Length - 9) / 8 >= 2)
            .Where(entry => Distance(new Position2(BinaryPrimitives.ReadSingleLittleEndian(entry.Bytes.AsSpan()[^8..]),
                BinaryPrimitives.ReadSingleLittleEndian(entry.Bytes.AsSpan()[^4..])), point) < 60.0)
            .Select(entry => entry.At).ToList();

        public void Dispose() => Match.Dispose();
    }

    private static double Distance(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    private static void Run(params (string Name, Action Body)[] rows)
    {
        var failures = new List<string>();
        foreach (var (name, body) in rows)
            try { body(); }
            catch (InvalidOperationException error) { failures.Add($"{name}: {error.Message}"); }
        TestAssert.True(failures.Count == 0, string.Join(" | ", failures));
    }

    [Check("orders.click-under-control-walks-two-steps-after-it")]
    public static void AClickUnderControlWalksAfterIt() => Run(Controls.Select(control => (control.Name, (Action)(() =>
    {
        using var scene = new Scene("Annie", control.Foe);
        scene.Control(control.Slot, control.Type);
        var pressed = scene.Now;
        var first = scene.Hero.Position + new Position2(0, 600);
        var last = scene.Hero.Position + new Position2(-500, -300);
        scene.Click(2, first);
        scene.Match.Advance(2 * Step);
        scene.Click(2, last);
        var end = scene.End(control.Type);
        TestAssert.True(scene.Walks(pressed, last).Count == 0 && scene.Walks(pressed, first).Count == 0, "nothing walks under the effect");
        scene.Match.Advance(1.0);
        TestAssert.True(scene.Walks(end, first).Count == 0, "the first of two clicks is forgotten");
        var walks = scene.Walks(end - 1e-6, last);
        TestAssert.True(walks.Count > 0, "the last click walks after the effect");
        TestAssert.Near(2 * Step, walks[0] - end, 1e-6, "two steps after the end");
    }))).ToArray());

    [Check("orders.attack-click-under-stun-attacks-after-it")]
    public static void AnAttackClickUnderStunAttacks()
    {
        using var scene = new Scene("Annie", "Sion");
        scene.Control(0, BuffType.Stun);
        scene.Click(3, scene.Foe.Position, scene.Foe.NetId);
        TestAssert.Equal<uint?>(null, scene.Hero.AttackTarget, "no attack under the stun");
        scene.End(BuffType.Stun);
        scene.Match.Advance(3 * Step);
        TestAssert.Equal<uint?>(scene.Foe.NetId, scene.Hero.AttackTarget, "the attack order runs after the stun");
    }

    [Check("orders.attack-click-under-stun-is-dropped-for-an-enemy-out-of-sight")]
    public static void AnAttackClickOnAnEnemyGoneOutOfSightIsDropped()
    {
        using var scene = new Scene("Annie", "Sion");
        scene.Control(0, BuffType.Stun);
        var pressed = scene.Now;
        scene.Click(3, scene.Foe.Position, scene.Foe.NetId);
        scene.Foe.Position = new Position2(12000, 11500);
        scene.End(BuffType.Stun);
        scene.Match.Advance(0.5);
        TestAssert.Equal<uint?>(null, scene.Hero.AttackTarget, "no attack on an enemy out of sight");
        TestAssert.True(scene.Hero.Waypoints.Count == 0 && scene.Walks(pressed, scene.Foe.Position).Count == 0, "and no walk to it");
    }

    [Check("orders.stop-under-stun-replaces-the-click")]
    public static void AStopUnderStunReplacesTheClick()
    {
        using var scene = new Scene("Annie", "Sion");
        scene.Control(0, BuffType.Stun);
        var pressed = scene.Now;
        var point = scene.Hero.Position + new Position2(-500, -300);
        scene.Click(2, point);
        scene.Click(10, scene.Hero.Position);
        scene.End(BuffType.Stun);
        scene.Match.Advance(0.5);
        TestAssert.Equal(0, scene.Walks(pressed, point).Count, "the stop is the newer order");
    }

    [Check("orders.newer-orders-after-the-control-replace-the-kept-ones")]
    public static void NewerOrdersReplaceTheKeptOnes() => Run(
        ("click", () =>
        {
            using var scene = new Scene("Annie", "Sion");
            scene.Control(0, BuffType.Stun);
            var pressed = scene.Now;
            var old = scene.Hero.Position + new Position2(-500, -300);
            var fresh = scene.Hero.Position + new Position2(0, 600);
            scene.Click(2, old);
            scene.End(BuffType.Stun);
            scene.Click(2, fresh);
            scene.Match.Advance(0.5);
            TestAssert.True(scene.Walks(pressed, fresh).Count > 0 && scene.Walks(pressed, old).Count == 0, "only the click after the end walks");
        }));

    [Check("orders.click-in-a-stasis-is-kept-and-a-spell-is-not")]
    public static void AStasisKeepsTheClickOnly()
    {
        using var scene = new Scene("Annie", "Sion");
        TestAssert.True(scene.Match.Runtime.Buffs.AddBuff(scene.Hero, "ZhonyasRingShield", BuffType.Invulnerability, 1.0, scene.Hero.NetId) is not null, "stasis");
        scene.Match.Advance(2 * Step);
        var pressed = scene.Now;
        var point = scene.Hero.Position + new Position2(-500, -300);
        scene.Press(2);
        scene.Click(2, point);
        var end = scene.End(BuffType.Invulnerability);
        TestAssert.Equal(0, scene.Walks(pressed, point).Count, "nothing walks in the stasis");
        scene.Match.Advance(0.5);
        TestAssert.Equal(0, scene.Casts(pressed).Count, "the spell is refused");
        TestAssert.Near(2 * Step, scene.Walks(end - 1e-6, point).FirstOrDefault() - end, 1e-6, "the click walks two steps after it");
    }

    [Check("orders.spell-under-control-is-not-kept")]
    public static void ASpellUnderControlIsNotKept() => Run(new[] { (Slot: 2, Unit: false, Name: "instant"), (Slot: 0, Unit: true, Name: "normal") }
        .Select(spell => (spell.Name, (Action)(() =>
        {
            using var scene = new Scene("Annie", "Sion");
            scene.Control(0, BuffType.Stun);
            var pressed = scene.Now;
            scene.Press(spell.Slot, spell.Unit ? scene.Foe : null);
            scene.End(BuffType.Stun);
            scene.Match.Advance(1.0);
            TestAssert.Equal(0, scene.Casts(pressed).Count, "the press is refused, during the stun and after it");
        }))).ToArray());

    [Check("orders.death-forgets-what-was-pressed-under-control")]
    public static void DeathForgetsTheOrders()
    {
        using var scene = new Scene("Annie", "Sion");
        scene.Control(0, BuffType.Stun);
        var pressed = scene.Now;
        var point = scene.Hero.Position + new Position2(-500, -300);
        scene.Press(2);
        scene.Click(2, point);
        TestAssert.True(scene.Match.Runtime.Combat.Kill(scene.Hero, scene.Foe.NetId) && !scene.Hero.Alive, "the hero dies");
        scene.Match.Advance(1.0);
        TestAssert.False(scene.Hero.HeldPlayerOrder, "no order is held for a dead hero");
        TestAssert.True(scene.Casts(pressed).Count == 0 && scene.Walks(pressed, point).Count == 0, "nothing goes off");
    }
}
