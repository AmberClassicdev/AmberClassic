using Amberline.Simulation.Bots.Brains;

namespace Amberline.Simulation.Bots;

/// <summary>The five places of a Summoner's Rift team.</summary>
public enum TeamRole : byte { Top, Jungle, Mid, Marksman, Support }

/// <summary>
/// One seat of a team. <paramref name="Champion"/> is null while a person has not picked; <paramref name="Drawn"/> marks a bot whose champion
/// the server draws (a bot its lobby's owner chose keeps its champion).
/// </summary>
public sealed record TeamSeat(string? Champion, bool Person, bool Smite = false, bool Drawn = false);

/// <summary>
/// NOT RETAIL (Amber Classic, owner, 22 December 2026: "real junglers on Summoner's Rift, no team of four mages, a viable composition"): which
/// place each seat of a Summoner's Rift team plays, and which champions the server draws for its bots. The platform draws with it and gives the
/// jungler Smite; the game server shares out the lanes with it, so both read a team the same way.
/// </summary>
public static class TeamComposition
{
    public const int FullTeam = 5;

    /// <summary>
    /// The places of each champion: T top, J jungle, M mid, A marksman, S support, the first its usual one. A capital: a bot is drawn for it. A
    /// small letter: a person or a bot chosen by hand may be read there, but no bot is drawn for it. Reconstruction: no shipped file carries a
    /// place; these are the late-2012 ones, a judgement like <see cref="Data.ChampionCatalog"/>'s lane labels. Supports are drawn only among
    /// the champions the brain plays as one (UtilityBrain.PlaysSupport: the support class, and a tank beside a marksman).
    /// </summary>
    private static readonly Dictionary<string, string> Places = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ahri"] = "M", ["Akali"] = "Mt", ["Alistar"] = "Sj", ["Amumu"] = "Js", ["Anivia"] = "M", ["Annie"] = "Ms", ["Ashe"] = "As",
        ["Blitzcrank"] = "S", ["Brand"] = "Ms", ["Caitlyn"] = "A", ["Cassiopeia"] = "M", ["Chogath"] = "TJm", ["Corki"] = "Am",
        ["Darius"] = "T", ["Diana"] = "Mj", ["DrMundo"] = "TJ", ["Draven"] = "A", ["Elise"] = "Jt", ["Evelynn"] = "Jm", ["Ezreal"] = "Am",
        ["FiddleSticks"] = "Jsm", ["Fiora"] = "T", ["Fizz"] = "M", ["Galio"] = "Tm", ["Gangplank"] = "T", ["Garen"] = "T",
        ["Gragas"] = "MJt", ["Graves"] = "A", ["Hecarim"] = "Jt", ["Heimerdinger"] = "Mt", ["Irelia"] = "Tj", ["Janna"] = "S",
        ["JarvanIV"] = "Jt", ["Jax"] = "TJ", ["Jayce"] = "Tm", ["Karma"] = "Sm", ["Karthus"] = "M", ["Kassadin"] = "M", ["Katarina"] = "M",
        ["Kayle"] = "Tms", ["Kennen"] = "Tm", ["Khazix"] = "Jmt", ["KogMaw"] = "Am", ["Leblanc"] = "M", ["LeeSin"] = "Jt", ["Leona"] = "S",
        ["Lulu"] = "Sm", ["Lux"] = "Ms", ["Malphite"] = "TJ", ["Malzahar"] = "M", ["Maokai"] = "JT", ["MasterYi"] = "J",
        ["MissFortune"] = "A", ["MonkeyKing"] = "TJ", ["Mordekaiser"] = "Tm", ["Morgana"] = "Ms", ["Nasus"] = "Tj", ["Nautilus"] = "JSt",
        ["Nidalee"] = "Tms", ["Nocturne"] = "J", ["Nunu"] = "Js", ["Olaf"] = "TJ", ["Orianna"] = "M", ["Pantheon"] = "TJm", ["Poppy"] = "Tj",
        ["Rammus"] = "Jt", ["Renekton"] = "T", ["Rengar"] = "Jt", ["Riven"] = "T", ["Rumble"] = "Tm", ["Ryze"] = "Mt", ["Sejuani"] = "J",
        ["Shaco"] = "J", ["Shen"] = "Tj", ["Shyvana"] = "Jt", ["Singed"] = "T", ["Sion"] = "Tm", ["Sivir"] = "A", ["Skarner"] = "J",
        ["Sona"] = "S", ["Soraka"] = "S", ["Swain"] = "Mt", ["Syndra"] = "M", ["Talon"] = "M", ["Taric"] = "S", ["Teemo"] = "T",
        ["Tristana"] = "A", ["Trundle"] = "Jt", ["Tryndamere"] = "Tj", ["TwistedFate"] = "M", ["Twitch"] = "A", ["Udyr"] = "Jt",
        ["Urgot"] = "At", ["Varus"] = "A", ["Vayne"] = "A", ["Veigar"] = "M", ["Viktor"] = "M", ["Vladimir"] = "MT", ["Volibear"] = "TJ",
        ["Warwick"] = "Jt", ["Xerath"] = "M", ["XinZhao"] = "J", ["Yorick"] = "T", ["Ziggs"] = "M", ["Zilean"] = "Sm", ["Zyra"] = "Ms",
    };

    private const string Letters = "TJMAS";
    // A place in a champion's list costs its rank; a small letter, a place outside the list and a jungle nobody can play cost more than any
    // sum of ranks. A person with Smite jungles; one without never does while a bot can.
    private const double SmallLetter = 20.0, Unlisted = 40.0, NoJungler = 200.0, NoSmite = 400.0, HasSmite = -1000.0, NewDraw = 5.0;

    /// <summary>The champions the table names.</summary>
    public static IReadOnlyCollection<string> Champions => Places.Keys;

    /// <summary>Whether a bot is drawn on <paramref name="champion"/> for <paramref name="role"/>.</summary>
    public static bool Draws(string champion, TeamRole role) =>
        Places.TryGetValue(champion, out var places) && places.Contains(Letters[(int)role]);

    /// <summary>The Rift lane of a place (0 top, 1 mid, 2 bottom). A jungler has none; a team without one sends that seat top.</summary>
    public static int LaneOf(TeamRole role) => role switch { TeamRole.Mid => 1, TeamRole.Marksman or TeamRole.Support => 2, _ => 0 };

    /// <summary>
    /// The place of each seat, all different, that fits the team's champions best. A team of five has a jungler; a smaller one fills mid, top
    /// and marksman before support, and only a seat with Smite jungles.
    /// </summary>
    public static TeamRole[] Assign(IReadOnlyList<TeamSeat> seats) => Best(seats, seat => 0.0);

    private static TeamRole[] Best(IReadOnlyList<TeamSeat> seats, Func<TeamRole, double> noise)
    {
        if (seats.Count is 0 or > FullTeam) throw new ArgumentException("A team has one to five seats.", nameof(seats));
        var at = new TeamRole[seats.Count];
        var best = new TeamRole[seats.Count];
        var least = double.MaxValue;
        void Place(int seat, int used, double cost)
        {
            if (seat == seats.Count)
            {
                if (seats.Count < FullTeam)
                    cost += ((used & 1 << (int)TeamRole.Mid) == 0 ? 3.0 : 0.0) + ((used & 1 << (int)TeamRole.Top) == 0 ? 2.0 : 0.0) +
                            ((used & 1 << (int)TeamRole.Marksman) == 0 ? 2.0 : 0.0);
                if (cost >= least) return;
                least = cost;
                at.CopyTo(best, 0);
                return;
            }
            for (var role = TeamRole.Top; role <= TeamRole.Support; role++)
            {
                if ((used & 1 << (int)role) != 0) continue;
                at[seat] = role;
                Place(seat + 1, used | 1 << (int)role, cost + Cost(seats[seat], role, seats.Count == FullTeam) +
                    (seats[seat].Champion is null || seats[seat].Drawn ? noise(role) : 0.0));
            }
        }
        Place(0, 0, 0.0);
        return best;
    }

    private static double Cost(TeamSeat seat, TeamRole role, bool full)
    {
        var smite = role != TeamRole.Jungle ? 0.0 : seat.Smite ? HasSmite : seat.Person || !full ? NoSmite : 0.0;
        if (seat.Champion is not { } champion) return smite;
        // A drawn bot changes place freely among those it is drawn for, and is drawn again for any other.
        if (seat.Drawn) return smite + (Draws(champion, role) ? 0.0 : NewDraw);
        var places = Places.GetValueOrDefault(champion, "");
        var rank = places.IndexOf(Letters[(int)role], StringComparison.OrdinalIgnoreCase);
        // A person keeps its champion's usual place rather than spare a drawn bot a new champion.
        if (rank >= 0) return smite + (seat.Person ? 6.0 : 1.0) * rank + (char.IsUpper(places[rank]) ? 0.0 : SmallLetter);
        return smite + Unlisted + (role == TeamRole.Jungle && !CanJungle(champion) ? NoJungler : 0.0);
    }

    /// <summary>A marksman or a support never jungles (owner, 17 December 2026).</summary>
    public static bool CanJungle(string champion) => BrainBuilds.ClassOf(champion) is not (ChampionClass.Marksman or ChampionClass.Support);

    /// <summary>
    /// The champions of a team's drawn bots, in seat order; the other seats keep theirs. Each drawn bot plays a place the team's people and
    /// chosen bots leave open, with a champion a bot is drawn for there; one that already does keeps its champion. A full team has one or two
    /// mages and at least one tank or fighter, as far as the seats that are not drawn allow. <paramref name="free"/> is the pool, this team's
    /// champions and the other's left out; <paramref name="spare"/> is used for a place no free champion plays.
    /// </summary>
    public static string?[] Draw(IReadOnlyList<TeamSeat> seats, IReadOnlyCollection<string> free, IReadOnlyCollection<string> spare, Random random)
    {
        var result = seats.Select(seat => seat.Champion).ToArray();
        var drawn = Enumerable.Range(0, seats.Count).Where(i => seats[i].Drawn).ToArray();
        if (drawn.Length == 0) return result;
        // Which places a person who has not picked and the new bots take is open: a small random part decides.
        var roles = Best(seats, _ => random.NextDouble() * 0.01);
        var held = result.OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var choices = drawn.Select(i =>
        {
            foreach (var pool in new[] { free, spare })
            {
                var fit = pool.Where(name => !held.Contains(name) && Draws(name, roles[i])).ToArray();
                if (fit.Length > 0) return fit;
            }
            return free.Concat(spare).Where(name => !held.Contains(name)).ToArray();
        }).ToArray();
        var least = double.MaxValue;
        string?[]? best = null;
        for (var attempt = 0; attempt < 200 && least > 0.0; attempt++)
        {
            var team = seats.Select(seat => seat.Champion).ToArray();
            var cost = 0.0;
            for (var k = 0; k < drawn.Length; k++)
            {
                var i = drawn[k];
                // The first attempt keeps every bot that fits; the later ones draw some of them again, for the balance.
                if (team[i] is { } kept && Draws(kept, roles[i]) && (attempt == 0 || random.Next(2) == 0)) continue;
                var left = choices[k].Where(name => !team.Contains(name, StringComparer.OrdinalIgnoreCase)).ToArray();
                if (left.Length == 0 && team[i] is not null) { cost += 1.0; continue; }
                if (left.Length == 0)
                {
                    // The one champion that plays this place went to another seat: any other one, never a champion twice.
                    cost += 50.0;
                    left = free.Concat(spare).Where(name => !team.Contains(name, StringComparer.OrdinalIgnoreCase)).ToArray();
                    if (left.Length == 0) { cost += 1000.0; continue; }
                }
                if (team[i] is { } changed && Draws(changed, roles[i])) cost += 0.1;
                team[i] = left[random.Next(left.Length)];
            }
            cost += Imbalance(team);
            if (cost >= least) continue;
            least = cost;
            best = team;
        }
        return best ?? result;
    }

    /// <summary>How far a full team is from one or two mages and at least one tank or fighter (0: it has them).</summary>
    public static double Imbalance(IReadOnlyList<string?> team)
    {
        if (team.Count != FullTeam || team.Any(name => name is null)) return 0.0;
        var classes = team.Select(name => BrainBuilds.ClassOf(name!)).ToArray();
        var mages = classes.Count(c => c == ChampionClass.Mage);
        return 10.0 * Math.Max(0, mages - 2) + (mages == 0 ? 5.0 : 0.0) +
               (classes.Any(c => c is ChampionClass.Tank or ChampionClass.Fighter) ? 0.0 : 5.0);
    }
}
