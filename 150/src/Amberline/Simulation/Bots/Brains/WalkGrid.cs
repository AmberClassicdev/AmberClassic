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
    private readonly Dictionary<int, float[]> _fields = new();
    private readonly Queue<int> _order = new();
    private readonly PriorityQueue<int, float> _queue = new();
    private readonly float[] _cost = new float[Side * Side];
    private readonly int[] _back = new int[Side * Side];

    public WalkGrid(Func<Position2, bool> walkable)
    {
        ArgumentNullException.ThrowIfNull(walkable);
        for (var cell = 0; cell < _open.Length; cell++) _open[cell] = walkable(Middle(cell));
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
            _fields[goal] = field = Field(goal);
            _order.Enqueue(goal);
        }
        return field[start] < float.MaxValue ? Math.Max(field[start], straight) : straight;
    }

    private float[] Field(int goal)
    {
        var field = new float[Side * Side];
        Array.Fill(field, float.MaxValue);
        _queue.Clear();
        field[goal] = 0f;
        _queue.Enqueue(goal, 0f);
        while (_queue.TryDequeue(out var c, out var cost))
        {
            if (cost > field[c]) continue;
            for (var way = 0; way < 8; way++)
            {
                var n = Step(c, way, out var length);
                if (n < 0 || cost + length >= field[n]) continue;
                field[n] = cost + length;
                _queue.Enqueue(n, field[n]);
            }
        }
        return field;
    }

    /// <summary>The neighbour of a cell in one of eight ways, -1 when closed (a diagonal does not cut a corner).</summary>
    private int Step(int c, int way, out float length)
    {
        length = 0f;
        var dx = way is 0 or 4 or 5 ? 1 : way is 1 or 6 or 7 ? -1 : 0;
        var dz = way is 2 or 4 or 6 ? 1 : way is 3 or 5 or 7 ? -1 : 0;
        var (x, z) = (c % Side + dx, c / Side + dz);
        if (x < 0 || z < 0 || x >= Side || z >= Side) return -1;
        var n = z * Side + x;
        if (!_open[n]) return -1;
        if (dx != 0 && dz != 0)
        {
            if (!_open[c + dx] || !_open[c + dz * Side]) return -1;
            length = 1.4142f * (float)Cell;
        }
        else length = (float)Cell;
        return n;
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
                var n = Step(c, way, out var length);
                if (n < 0) continue;
                var next = _cost[c] + length * (float)Math.Max(1.0, price(Middle(n)));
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
