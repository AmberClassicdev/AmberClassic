using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL. The bots' own reading of the map's navigation grid (the client's AIPath.aimesh_ngrid, through the server's walk test): real
/// walking distances and routes instead of straight lines, on cells of 100. A distance field to a goal is worked out once and kept (the
/// goals are structures, points, camps and lane spots); a route may price cells, so a bot running home goes round the enemy.
/// </summary>
public sealed class WalkGrid
{
    public const double Cell = 100.0;
    private const double From = -500.0;
    private const int Side = 170, Kept = 160;

    private readonly bool[] _open = new bool[Side * Side];
    // The open neighbours of each cell, one bit a way (the walk test does not change during a match).
    private readonly byte[] _ways = new byte[Side * Side];
    private readonly Dictionary<int, DistanceField> _fields = new();
    private readonly Queue<int> _order = new();
    private readonly PriorityQueue<int, float> _queue = new();
    private readonly float[] _cost = new float[Side * Side];
    private readonly int[] _back = new int[Side * Side];

    public WalkGrid(Func<Position2, bool> walkable)
    {
        ArgumentNullException.ThrowIfNull(walkable);
        for (var cell = 0; cell < _open.Length; cell++) _open[cell] = walkable(Middle(cell));
        for (var cell = 0; cell < _open.Length; cell++)
            for (var way = 0; way < 8; way++)
                if (OpenWay(cell, way)) _ways[cell] |= (byte)(1 << way);
    }

    private static Position2 Middle(int cell) => new(From + (cell % Side + 0.5) * Cell, From + (cell / Side + 0.5) * Cell);

    private static int At(Position2 p) =>
        Math.Clamp((int)((p.Z - From) / Cell), 0, Side - 1) * Side + Math.Clamp((int)((p.X - From) / Cell), 0, Side - 1);

    /// <summary>The nearest open cell to a point (a hero by a wall, a structure's own closed cell), within 700; -1 none.</summary>
    private int Open(Position2 p)
    {
        var cell = At(p);
        if (_open[cell]) return cell;
        var (x, z) = (cell % Side, cell / Side);
        for (var ring = 1; ring <= 7; ring++)
        {
            var best = -1;
            var gap = double.MaxValue;
            for (var dz = -ring; dz <= ring; dz++)
                for (var dx = -ring; dx <= ring; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != ring || x + dx < 0 || z + dz < 0 || x + dx >= Side || z + dz >= Side) continue;
                    var n = (z + dz) * Side + x + dx;
                    if (_open[n] && MinimalBrain.Distance(Middle(n), p) is var d && d < gap) (best, gap) = (n, d);
                }
            if (best >= 0) return best;
        }
        return -1;
    }

    /// <summary>The walk between two points, never under the straight line; the straight line when the grid knows no way.</summary>
    public double Walk(Position2 from, Position2 to)
    {
        var straight = MinimalBrain.Distance(from, to);
        if (straight < 2.0 * Cell) return straight;
        var goal = Open(to);
        var start = Open(from);
        if (goal < 0 || start < 0) return straight;
        if (!_fields.TryGetValue(goal, out var field))
        {
            if (_order.Count >= Kept) _fields.Remove(_order.Dequeue());
            _fields[goal] = field = new DistanceField(goal);
            _order.Enqueue(goal);
        }
        var walked = field.To(start, _ways);
        return walked < float.MaxValue ? Math.Max(walked, straight) : straight;
    }

    /// <summary>
    /// The walking distances to one goal, worked out outward only as far as they are asked for and carried on from there. A cell's distance is
    /// final once it leaves the queue, so the answers are those of the whole field: a fight's goal moves with it, and its whole field was worked
    /// out again (22,000 cells) to read a distance or two (server time, 22 December 2026).
    /// </summary>
    private sealed class DistanceField
    {
        private readonly float[] _distance = new float[Side * Side];
        private readonly bool[] _done = new bool[Side * Side];
        private readonly PriorityQueue<int, float> _next = new();

        public DistanceField(int goal)
        {
            Array.Fill(_distance, float.MaxValue);
            _distance[goal] = 0f;
            _next.Enqueue(goal, 0f);
        }

        /// <summary>The distance from a cell, float.MaxValue when no way leads there.</summary>
        public float To(int cell, byte[] ways)
        {
            while (!_done[cell] && _next.TryDequeue(out var c, out _))
            {
                if (_done[c]) continue;
                _done[c] = true;
                var cost = _distance[c];
                for (int way = 0, open = ways[c]; open != 0; way++, open >>= 1)
                {
                    if ((open & 1) == 0) continue;
                    var n = c + Offsets[way];
                    var through = cost + (way < 4 ? (float)Cell : Diagonal);
                    if (through >= _distance[n]) continue;
                    _distance[n] = through;
                    _next.Enqueue(n, through);
                }
            }
            return _distance[cell];
        }
    }

    // The eight ways: +x, -x, +z, -z, then the four diagonals.
    private static readonly int[] Offsets = [1, -1, Side, -Side, Side + 1, 1 - Side, Side - 1, -Side - 1];
    private const float Diagonal = 1.4142f * (float)Cell;

    /// <summary>Whether the neighbour of a cell in one of eight ways is open (a diagonal does not cut a corner).</summary>
    private bool OpenWay(int c, int way)
    {
        var dx = way is 0 or 4 or 5 ? 1 : way is 1 or 6 or 7 ? -1 : 0;
        var dz = way is 2 or 4 or 6 ? 1 : way is 3 or 5 or 7 ? -1 : 0;
        var (x, z) = (c % Side + dx, c / Side + dz);
        return x >= 0 && z >= 0 && x < Side && z < Side && _open[z * Side + x] &&
            (dx == 0 || dz == 0 || _open[c + dx] && _open[c + dz * Side]);
    }

    /// <summary>
    /// The way to a goal with each cell priced by <paramref name="price"/> (1 plain ground, more where it is dangerous): the point about
    /// <paramref name="ahead"/> further along it, or null when there is none.
    /// </summary>
    public Position2? Route(Position2 from, Position2 to, Func<Position2, double> price, double ahead)
    {
        var start = Open(from);
        var goal = Open(to);
        if (start < 0 || goal < 0 || start == goal) return null;
        Array.Fill(_cost, float.MaxValue);
        _queue.Clear();
        // From the goal back, so the way out of the start reads forward.
        _cost[goal] = 0f;
        _back[goal] = goal;
        _queue.Enqueue(goal, (float)MinimalBrain.Distance(Middle(goal), from));
        while (_queue.TryDequeue(out var c, out _))
        {
            if (c == start) break;
            for (var way = 0; way < 8; way++)
            {
                if ((_ways[c] & (1 << way)) == 0) continue;
                var n = c + Offsets[way];
                var next = _cost[c] + (way < 4 ? (float)Cell : Diagonal) * (float)Math.Max(1.0, price(Middle(n)));
                if (next >= _cost[n]) continue;
                _cost[n] = next;
                _back[n] = c;
                _queue.Enqueue(n, next + (float)MinimalBrain.Distance(Middle(n), from));
            }
        }
        if (_cost[start] >= float.MaxValue) return null;
        var at = start;
        for (var walked = 0.0; at != goal && walked < ahead; at = _back[at]) walked += MinimalBrain.Distance(Middle(at), Middle(_back[at]));
        return at == goal ? to : Middle(at);
    }
}
