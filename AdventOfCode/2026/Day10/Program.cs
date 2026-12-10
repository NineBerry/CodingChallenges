// #define Sample

{
#if Sample
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day10\Sample.txt";
#else
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day10\Full.txt";
#endif

    string[] parts = File.ReadAllText(fileName).ReplaceLineEndings("\n").Split("\n\n");

    Grid[] grids = parts
        .Select(t => t.Split("\n", StringSplitOptions.RemoveEmptyEntries))
        .Select(t => new Grid(t))
        .ToArray();

    Console.WriteLine("Part 1: " + Part1(grids));
    Console.WriteLine("Part 2: " + Part2(grids));
    Console.ReadLine();
}

long Part1(Grid[] grids)
{
    long[] stepsPerGrid = grids.Select(g => g.GetStepsToSafety()).ToArray();
    return stepsPerGrid.Aggregate(1L, (r, grid) => r * grid);
}

long Part2(Grid[] grids)
{
    long[] stepsPerGrid = grids.Select(g => g.GetStepsToSafetyWithBroadcast()).ToArray();
    return stepsPerGrid.Aggregate(1L, (r, grid) => r * grid);
}

class Grid
{
    private readonly Dictionary<Point, Tile> Tiles = [];
    private readonly HashSet<Point> RobotStartPoints = [];
    private readonly HashSet<Point> Shelters = [];
    private readonly Dictionary<Point, long> DistancesToShelter = [];

    public Grid(string[] lines)
    {
        int width = lines.First().Length;
        int height = lines.Length;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Tile tile = (Tile)lines[y][x];
                Point point = new Point { X = x, Y = y };
                Tiles.Add(point, tile);
            }
        }

        FindAndExtractThings(Tile.Robot, RobotStartPoints);
        FindAndExtractThings(Tile.Shelter, Shelters);
        PrecalculateDistancesToShelter();
    }

    private void FindAndExtractThings(Tile tileType, HashSet<Point> collection)
    {
        var points = Tiles.Where(t => t.Value == tileType).Select(t => t.Key).ToArray();

        foreach (var point in points)
        {
            collection.Add(point);
            Tiles[point] = Tile.Space;
        }
    }
    private void PrecalculateDistancesToShelter()
    {
        // Could be done faster by building a reverse tree from all the shelters
        // But fast enough for now

        foreach(var point in Tiles.Where(t => t.Value == Tile.Space).Select(t => t.Key))
        {
            DistancesToShelter[point] = FindDistanceToNearestShelter(point);
        }
    }

    public long GetStepsToSafety()
    {
        return RobotStartPoints.Sum(p => DistancesToShelter[p]);
    }
    
    private long GetMaxStepsToSafetyFrom(Point[] points)
    {
        return points.Max(p => DistancesToShelter[p]);
    }

    private long FindDistanceToNearestShelter(Point from)
    {
        HashSet<Point> seen = [];
        PriorityQueue<Point, int> todos = new();

        todos.Enqueue(from, 0);

        while (todos.TryDequeue(out var currentPoint, out var steps))
        {
            if (seen.Contains(currentPoint)) continue;
            seen.Add(currentPoint);

            if (Shelters.Contains(currentPoint))
            {
                return steps;
            }

            foreach (var neighbor in currentPoint.GetAllNeighbors())
            {
                if (Tiles[neighbor] != Tile.Wall && !seen.Contains(neighbor))
                {
                    todos.Enqueue(neighbor, steps + 1);
                }
            }
        }

        throw new Exception("No path found");
    }
    
    internal long GetStepsToSafetyWithBroadcast()
    {
        HashSet<string> seen = [];
        PriorityQueue<(Point[] Points, int Steps), long> todos = new();

        Point[] start = RobotStartPoints.ToArray();
        
        todos.Enqueue((start, 0), GetMaxStepsToSafetyFrom(start));

        while (todos.TryDequeue(out var current, out _))
        {
            if (seen.Contains(current.Points.MakeHash())) continue;
            seen.Add(current.Points.MakeHash());

            if (current.Points.All(Shelters.Contains))
            {
                return current.Steps;
            }

            foreach (var direction in Extensions.AllDirections)
            {
                if(current.Points.Any(p => CanMove(p, direction)))
                {
                    var nextPoints = current.Points.Select(p => DoMoveIfPossible(p, direction)).ToArray();
                    if (!seen.Contains(nextPoints.MakeHash()))
                    {
                        todos.Enqueue((nextPoints, current.Steps + 1), current.Steps + GetMaxStepsToSafetyFrom(nextPoints));
                    }
                }
            }
        }

        throw new Exception("No path found");

    }

    private bool CanMove(Point point, Direction direction)
    {
        var neighbor = point.GetNeighbor(direction);
        var neighborTile = Tiles[neighbor];

        return neighborTile != Tile.Wall;
    }

    private Point DoMoveIfPossible(Point point, Direction direction)
    {
        var neighbor = point.GetNeighbor(direction);
        var neighborTile = Tiles[neighbor];

        if (neighborTile == Tile.Wall) 
        {
            return point;
        }
        else
        {
            return neighbor;
        }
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

    public override string ToString()
    {
        return $"({X},{Y})";
    }
}


public enum Tile
{
    Wall = '#',
    Space = '.',
    Robot = '@',
    Shelter = 'S',
}

public static class Extensions
{
    public static Direction[] AllDirections = { Direction.East, Direction.South, Direction.North, Direction.West };

    public static string MakeHash<T>(this T[] array)
    {
        return string.Join("~~~", array);
    }
}