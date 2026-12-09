// #define Sample

using System.Diagnostics;

{
#if Sample
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day09\Sample.txt";
#else
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day09\Full.txt";
#endif
    string outputFileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day09\Output.txt";

    IceMachineMainBoard board = new(fileName);

    Console.WriteLine("Part 1: " + Part1(board));

    File.WriteAllText(outputFileName, board.MakeRepresentation());

    Console.WriteLine("Part 2: " + Part2(board));
    Console.ReadLine();
}

long Part1(IceMachineMainBoard board)
{
    board.DeduceTraces();
    return board.GetCostToPrint();
}
long Part2(IceMachineMainBoard board)
{
    board.DeduceTraces();
    board.DeduceSingleLoop();
    return board.GetCostToPrint();
}

class IceMachineMainBoard
{
    public readonly int Height;
    public readonly int Width;

    private static readonly IReadOnlyDictionary<Point, Tile> NoAdditionalTraces = new Dictionary<Point, Tile>();

    private Dictionary<Point, Tile> Traces = [];

    public IceMachineMainBoard(string fileName)
    {
        string[] lines = File.ReadAllLines(fileName);

        Width = lines.First().Length;
        Height = lines.Length;

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                Tile tile = (Tile)lines[y][x];
                Point point = new Point { X = x, Y = y };
                Traces.Add(point, tile);
            }
        }
    }

    private Tile GetTile(Point point, IReadOnlyDictionary<Point, Tile> additionalTraces)
    {
        if (additionalTraces.TryGetValue(point, out Tile result)) return result;
        if (Traces.TryGetValue(point, out result)) return result;
        return Tile.Wall;
    }

    private long GetCostToPrint(Point point)
    {
        int factor = 1 + point.X * 1000 + point.Y;

        return GetTile(point, NoAdditionalTraces).GetPrintCost() * factor;
    }

    public long GetCostToPrint()
    {
        return Traces.Keys.Sum(GetCostToPrint);
    }

    private Point[] GetDamagedPoints()
    {
        return Traces
            .Where(t => t.Value == Tile.Damaged)
            .Select(t => t.Key)
            .ToArray();
    }

    public void DeduceTraces()
    {
        int previousDamaged = -1;
        var damagedPoints = GetDamagedPoints();
        
        while(damagedPoints.Length != previousDamaged)
        {
            previousDamaged = damagedPoints.Length;

            foreach(var damagedPoint in damagedPoints)
            {
                TryDeduceTrace(damagedPoint);
            }

            damagedPoints = GetDamagedPoints();
        }
    }

    private void TryDeduceTrace(Point damagedPoint)
    {
        var possible = GetPossibleTiles(damagedPoint, NoAdditionalTraces);

        if(possible.Length == 1)
        {
            Traces[damagedPoint] = possible.Single();
        }
    }

    private Tile[] GetPossibleTiles(Point point, IReadOnlyDictionary<Point, Tile> additionalTraces)
    {
        if (GetTile(point, additionalTraces) != Tile.Damaged) throw new Exception("Trying to fix trace that is not damaged");

        return Extensions.AllPlaceableTiles.Where(tile => CanPlaceTile(point, tile, additionalTraces)).ToArray();
    }

    private bool CanPlaceTile(Point point, Tile tile, IReadOnlyDictionary<Point, Tile> additionalTraces)
    {
        var outwardsConnections = tile.ConnectsTo();

        // First check our outgoing directions are supported.
        // Damaged is treated as compaible here 
        foreach (var direction in outwardsConnections)
        {
            var neighbor = point.GetNeighbor(direction);
            var otherTile = GetTile(neighbor, additionalTraces);

            if(otherTile != Tile.Damaged && !otherTile.ConnectsTo(direction.GetOpposite()))
            { 
                return false;
            }
        }

        // Then check our neighbors don't expect us to provide connections we cannot fullfil
        // Damaged are treated as not expecting connections here
        foreach (var direction in Extensions.AllDirections)
        {
            if (outwardsConnections.Contains(direction)) continue; // Already handled neighbor

            var neighbor = point.GetNeighbor(direction);
            var otherTile = GetTile(neighbor, additionalTraces);

            if (otherTile is Tile.Damaged or Tile.Wall) continue; // Damaged or Wall don't expect any connection

            if (otherTile.ConnectsTo(direction.GetOpposite()))
            {
                return false;
            }
        }

        return true;
    }


    private IDictionary<(Point ExitPoint, Direction ExitDirection), (Point ExitPoint, Direction ExitDirection)> FindWormholes()
    {
        Dictionary<(Point, Direction), (Point, Direction)> result = [];

        var knownTraces = Traces.Where(t => t.Value is not Tile.Damaged and not Tile.Wall).Select(t => t.Key).ToHashSet();

        while (knownTraces.Any())
        {
            var knownTrace = knownTraces.First();
            var knownTraceTile = Traces[knownTrace];
            var directions = knownTraceTile.ConnectsTo();

            if (directions.Length != 2) throw new Exception("Unexpected");

            var firstEnd = FindEnd(knownTrace, directions[0]);
            var secondEnd = FindEnd(knownTrace, directions[1]);

            result.Add(firstEnd, secondEnd);
            result.Add(secondEnd, firstEnd);
        }

        return result;

        (Point Point, Direction Direction) FindEnd(Point point, Direction direction)
        {
            while (true)
            {
                knownTraces.Remove(point);

                var nextPoint = point.GetNeighbor(direction);
                var nextTile = Traces[nextPoint];
                if (nextTile is Tile.Damaged or Tile.Wall) break;

                point = nextPoint;
                direction = nextTile.ConnectsTo().Except([direction.GetOpposite()]).Single();
            }

            return (point, direction);
        }
    }

    HashSet<Point>[] FindPatches()
    {
        List<HashSet<Point>> result = [];

        var remainingDamaged = Traces.Where(t => t.Value == Tile.Damaged).Select(t => t.Key).ToHashSet();

        while (remainingDamaged.Any()) 
        {
            HashSet<Point> patch = [];
            FloodSearch(remainingDamaged.First(), patch);
            result.Add(patch);
        }

        return result.ToArray();

        void FloodSearch(Point point, HashSet<Point> patch)
        {
            remainingDamaged.Remove(point);
            patch.Add(point);

            foreach(var neighbor in point.GetAllNeighbors())
            {
                if (remainingDamaged.Contains(neighbor))
                {
                    FloodSearch(neighbor, patch);
                }
            }
        }
    }

    internal void DeduceSingleLoop()
    {
        var wormholes = FindWormholes();
        var patches = FindPatches();

        foreach(var patch in patches)
        {
            SolvePatch(patch);
        }

    }

    private void SolvePatch(HashSet<Point> patch)
    {
        var list = patch.ToArray();

        Dictionary<Point, Tile>[] solutions = Solve(0, new Dictionary<Point, Tile>());

        Console.WriteLine($"Solutions: " + solutions.Length);


        Dictionary<Point, Tile>[] Solve(int index, Dictionary<Point, Tile> tiles)
        {
            if(index >= list.Length)
            {
                return [tiles];
            }

            var point = list[index];
            var possibleTiles = GetPossibleTiles(point, tiles);

            List<Dictionary<Point, Tile>> result = new();

            foreach (var tile in possibleTiles)
            {
                Dictionary<Point, Tile> toAdd = new()
                {
                    { point, tile }
                };
                result.AddRange(Solve(index + 1, tiles.Union(toAdd).ToDictionary()));
            }

            return result.ToArray();
        }
    }


    internal void DeduceSingleLoopOld()
    {
        var wormholes = FindWormholes();

        var startWormhole = wormholes.Last();

        Point startPoint = startWormhole.Key.ExitPoint;
        Direction startDirection = startWormhole.Key.ExitDirection;
        
        Point otherStartPoint = startWormhole.Value.ExitPoint;

        Console.WriteLine($"Starting with {startPoint} going {startDirection}");

        Stack<(Point Point, Direction ComingFrom, IReadOnlyDictionary<Point, Tile> Path)> stack = new();

        stack.Push((startPoint.GetNeighbor(startDirection), startDirection.GetOpposite(), NoAdditionalTraces));

        while (stack.TryPop(out var current))
        {
            if ((current.Point == startPoint) || (current.Point == otherStartPoint) && current.Path.Any())
            {
                // Hit startPoint
                // Console.WriteLine("Hit startpoint");

                // Now check we have a full loop
                var Merged = new Dictionary<Point, Tile>();
                Merged.MergeOverwrite(Traces);
                Merged.MergeOverwrite(current.Path);

                if (!Merged.Any(p => p.Value == Tile.Damaged))
                {
                    // Apply our path to the board as the final state
                    Traces.MergeOverwrite(current.Path);
                    Console.WriteLine("Hit full loop");
                    break;
                }

                Console.WriteLine("Missing: " + Merged.Count(p => p.Value == Tile.Damaged));
                var missing = Merged.First(p => p.Value == Tile.Damaged);
                Console.WriteLine("Missing: " + missing.Key);

                continue;
            }

            if (current.Path.ContainsKey(current.Point))
            {
                // Internal loop found
                Console.WriteLine("Internal Loop found");
                continue;
            }


            var existingTile = GetTile(current.Point, current.Path);

            if (existingTile == Tile.Damaged)
            {
                // Try inserting all possible tiles
                var possibleTiles = GetPossibleTiles(current.Point, current.Path); 

                foreach (var possibleTile in possibleTiles)
                {
                    var nextDirection = possibleTile.ConnectsTo().Except([current.ComingFrom]).Single(); 
                    var nextPoint = current.Point.GetNeighbor(nextDirection);

                    Dictionary<Point, Tile> toAdd = new Dictionary<Point, Tile>
                    {
                        { current.Point, possibleTile }
                    };
                    stack.Push((nextPoint, nextDirection.GetOpposite(), current.Path.Union(toAdd).ToDictionary()));
                }

                if (!possibleTiles.Any())
                {
                    // Console.WriteLine($"Dead end hit at " + current.Point);
                }
            }
            else
            {
                // Fixed tile, just follow
                // This must be one end of a wormhole
                var exit = wormholes[(current.Point, current.ComingFrom)];
                stack.Push((exit.ExitPoint.GetNeighbor(exit.ExitDirection), exit.ExitDirection.GetOpposite(), current.Path));
            }

        }

        Console.WriteLine("Terminated");

        /*

        Traverse(startPoint.GetNeighbor(startDirection), startDirection.GetOpposite(), new Dictionary<Point, Tile>());

        void Traverse(Point point, Direction comingFrom, IDictionary<Point, Tile> path)
        {
            if (path.ContainsKey(point))
            {
                // WHat the fuck
            }
            
            if (point == startPoint)
            {
                // Hit startPoint
                Console.WriteLine("Hit startpoint");

                // Now check we have a full loop
                var Merged = new Dictionary<Point, Tile>();
                Merged.MergeOverwrite(Traces);
                Merged.MergeOverwrite(path);

                if (!Merged.Any(p => p.Value == Tile.Damaged))
                {
                    // Apply our path to the board as the final state
                    Traces.MergeOverwrite(path);
                    loopFound = true;
                    Console.WriteLine("Hit full loop");
                }

                return;
            }

            var existingTile = GetTile(point, path);

            if(existingTile == Tile.Damaged)
            {
                // Try inserting all possible tiles
                var possibleTiles = GetPossibleTiles(point, path); // TODO: Pass path

                foreach(var possibleTile in possibleTiles)
                {
                    var nextDirection = possibleTile.ConnectsTo().Except([comingFrom]).Single();
                    var nextPoint = point.GetNeighbor(nextDirection);

                    Dictionary<Point, Tile> toAdd = new Dictionary<Point, Tile>
                    {
                        { point, possibleTile }
                    };
                    Traverse(nextPoint, nextDirection.GetOpposite(), path.Union(toAdd).ToDictionary());
                    if (loopFound) return;
                }
            }
            else
            {
                // Fixed tile, just follow
                var nextDirection = existingTile.ConnectsTo().Except([comingFrom]).Single();
                Traverse(point.GetNeighbor(nextDirection), nextDirection.GetOpposite(), path);
                if (loopFound) return;
            }
        } */
    }

    public string MakeRepresentation()
    {
        string result = "";
        
        foreach(var y in Enumerable.Range(0, Height))
        {
            foreach (var x in Enumerable.Range(0, Width))
            {
                result += (char)Traces[new Point { X = x, Y = y }];
            }

            result += Environment.NewLine;
        }

        return result;
    }
}

record Point
{
    public int X { get; init; }
    public int Y { get; init; }

    public Point GetNeighbor(Direction direction)
    {
        switch (direction)
        {
            case Direction.South:
                return this with { Y = this.Y + 1 };
            case Direction.West:
                return this with { X = this.X - 1 };
            case Direction.North:
                return this with { Y = this.Y - 1 };
            case Direction.East:
                return this with { X = this.X + 1 };
            default:
                throw new ArgumentException("Unknown direction", nameof(direction));
        }
    }

    public Point[] GetAllNeighbors()
    {
        return Extensions.AllDirections.Select(GetNeighbor).ToArray();
    }
}

public enum Direction
{
    None,
    South,
    West,
    North,
    East
}

public enum Tile
{
    Wall = '#',
    Damaged = '.',
    NorthSouth = '|',
    EastWest = '-',
    NorthEast = 'L',
    NorthWest = 'J',
    SouthWest = '7',
    SouthEast = 'F',
}



public static class Extensions
{
    public static Direction[] AllDirections = { Direction.East, Direction.South, Direction.North, Direction.West };
    public static Tile[] AllPlaceableTiles = { Tile.NorthSouth, Tile.EastWest, Tile.NorthEast, Tile.NorthWest, Tile.SouthWest, Tile.SouthEast};

    public static Direction GetOpposite(this Direction direction)
    {
        return direction switch
        {
            Direction.South => Direction.North,
            Direction.West => Direction.East,
            Direction.North => Direction.South,
            Direction.East => Direction.West,
            Direction.None => Direction.None,
            _ => throw new ArgumentException("Direction", nameof(direction))
        };
    }

    public static int GetPrintCost(this Tile tile)
    {
        return tile switch
        {
            Tile.NorthSouth => 2,
            Tile.EastWest => 3,
            Tile.SouthEast => 5,
            Tile.SouthWest => 7,
            Tile.NorthEast => 11,
            Tile.NorthWest => 13,
            _ => 0,
        };
    }

    public static Direction[] ConnectsTo(this Tile tile)
    {
        return tile switch
        {
            Tile.NorthSouth => [Direction.North, Direction.South],
            Tile.EastWest => [Direction.East, Direction.West],
            Tile.SouthEast => [Direction.South, Direction.East],
            Tile.SouthWest => [Direction.South, Direction.West],
            Tile.NorthEast => [Direction.North, Direction.East],
            Tile.NorthWest => [Direction.North, Direction.West],
            Tile.Damaged => [],
            _ => []
        };
    }

    public static bool ConnectsTo(this Tile tile, Direction direction)
    {
        return tile.ConnectsTo().Contains(direction);
    }

    public static void MergeOverwrite<TKey, TValue>(
            this IDictionary<TKey, TValue> target,
            IEnumerable<KeyValuePair<TKey, TValue>> source)
    {
        foreach (var kvp in source)
        {
            target[kvp.Key] = kvp.Value;
        }
    }
}