// #define Sample

{
#if Sample
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day06\Sample.txt";

    var restrictions = new Dictionary<int, Point>
    {
        { 1, new Point { X = 11, Y = 20 } },
        { 2, new Point { X = 10, Y = 22 } },
        { 3, new Point { X = 12, Y = 20 } }
    };

    int idForPart2 = 7;
#else
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day06\Full.txt";

    var restrictions = new Dictionary<int, Point>
    {
        { 1, new Point { X = 47, Y = 30 } },
        { 2, new Point { X = 29, Y = 59 } },
        { 3, new Point { X = 56, Y = 35 } }
    };

    int idForPart2 = 2026;
#endif

    Light[] lights = 
        File.ReadAllLines(fileName)
        .Select(line => new Light(line))
        .ToArray();

    AirField airField = BuildAirFieldWithRestrictions(lights, restrictions);

    Console.WriteLine("Part 1: " + Part1(airField));
    Console.WriteLine("Part 2: " + Part2(airField, idForPart2));
    Console.ReadLine();
}

long Part1(AirField airField)
{
    return airField.GetCenterID();
}

string Part2(AirField airField, int id)
{
    var point = airField.GetPositionedPointFromID(id);
    return $"{point.X},{point.Y}";
}

AirField BuildAirFieldWithRestrictions(Light[] lights, Dictionary<int, Point> restrictions)
{
    foreach(var cornerToChoose in Enumerable.Range(0, 4))
    {
        foreach (var edgeToChoose in Enumerable.Range(0, 2))
        {
            var airField = new AirField(lights, cornerToChoose, edgeToChoose);

            if (airField.PositionGrid(restrictions))
            {
                return airField;
            }
        }
    }

    throw new Exception("Could not build airfield with restrictions");
}

class AirField
{
    private readonly int Dimension;

    private Point Offset = new() { X = 0, Y = 0 };

    private readonly Dictionary<int, Light> LightByID = [];
    private readonly Dictionary<Point, Light> LightByPoint = [];
    private readonly Dictionary<int, Point> PointByLightID = [];

    public AirField(Light[] lights, int cornerToChoose, int edgeToChoose)
    {
        foreach (var light in lights)
        {
            LightByID[light.ID] = light;
        }

        CompleteConnections();

        Dimension = (int)Math.Sqrt(LightByID.Count);

        CheckPreconditions();

        BuildGrid(cornerToChoose, edgeToChoose);
    }

    private void CompleteConnections()
    {
        var lightsToProcess = LightByID.Values.ToArray();

        foreach (var light in lightsToProcess)
        {
            foreach (var connectedLightID in light.ConnectedLights)
            {
                if (!LightByID.TryGetValue(connectedLightID, out var connectedLight))
                {
                    connectedLight = new Light(connectedLightID);
                    LightByID[connectedLightID] = connectedLight;
                }

                connectedLight.ConnectedLights.Add(light.ID);
            }
        }
    }

    // Analysing the full input, I found (this is the expectation because we expect a full square grid)
    // that there are no lights with one connection and exactly four lights with two connections. 
    // These must be the four corners of the grid.
    // I also found that there are exactly 4 * (Dimension - 2) lights with 3 connections. These must be the edge lights.
    // Check this condition against the input
    private void CheckPreconditions()
    {
        var grouped = LightByID.Values
            .GroupBy(l => l.ConnectionCount)
            .OrderByDescending(g => g.Key);

        var OneConnectionCount = grouped.FirstOrDefault(g => g.Key == 1)?.Count() ?? 0;
        var TwoConnectionCount = grouped.FirstOrDefault(g => g.Key == 2)?.Count() ?? 0;
        var ThreeConnectionCount = grouped.FirstOrDefault(g => g.Key == 3)?.Count() ?? 0;

        if (OneConnectionCount != 0) throw new Exception($"Expected 0 lights with one connection, found {OneConnectionCount}");
        if (TwoConnectionCount != 4) throw new Exception($"Expected 4 lights with two connections, found {TwoConnectionCount}");
        if (ThreeConnectionCount != 4 * (Dimension - 2)) throw new Exception($"Expected {4 * (Dimension - 2)} lights with three connections, found {ThreeConnectionCount}");
        if(LightByID.Values.Any(l => l.ConnectionCount > 4)) throw new Exception($"Found a light with more than 4 connections");
    }

    public bool PositionGrid(Dictionary<int, Point> restrictions)
    {
        var firstRestriction = restrictions.First();

        var expectedPoint = firstRestriction.Value;
        var actualPoint = PointByLightID[firstRestriction.Key];

        var offset = actualPoint.GetVectorTo(expectedPoint);

        foreach (var restriction in restrictions)
        {
            if (PointByLightID[restriction.Key].AddVector(offset) != restriction.Value) return false;
        }

        Offset = offset;

        return true;
    }

    private void BuildGrid(int cornerToChoose, int edgeToChoose)
    {
        // Any light with two connectections is a corner 
        var corners = LightByID.Values.Where(l => l.ConnectionCount == 2).OrderBy(l => l.ID).ToArray();

        // Pick the passed corner as the top left corner. It will have two connected lights, one to the right and one below.
        var topLeft = corners[cornerToChoose];

        var topLeftPoint = new Point { X = 0, Y = 0 };
        LightByPoint[topLeftPoint] = topLeft;
        PointByLightID[topLeft.ID] = topLeftPoint;

        HashSet<int> assignedIds = [topLeft.ID];

        var current = topLeft;
        // Now fill in the top row
        while (true)
        {
            var potentialEdges = 
                current.ConnectedLights
                .Where(id => LightByID[id].ConnectionCount <= 3 && !assignedIds.Contains(id))
                .OrderBy(id => id)
                .ToArray();

            var nextID = potentialEdges[edgeToChoose];
            var next = LightByID[nextID];

            var nextPoint = PointByLightID[current.ID].GetNeightboringPoint(Direction.Right);
            LightByPoint[nextPoint] = next;
            PointByLightID[next.ID] = nextPoint;
            assignedIds.Add(next.ID);

            current = next;

            if(next.ConnectionCount == 2) break; // We have reached the top right corner

            edgeToChoose = 0; // For the rest of the top row, always choose the only ID
        }

        // Now fill in the left column
        current = topLeft;
        while (true)
        {
            var nextID = current.ConnectedLights.Single(id => LightByID[id].ConnectionCount <= 3 && !assignedIds.Contains(id));
            var next = LightByID[nextID];

            var nextPoint = PointByLightID[current.ID].GetNeightboringPoint(Direction.Bottom);
            LightByPoint[nextPoint] = next;
            PointByLightID[next.ID] = nextPoint;
            assignedIds.Add(next.ID);

            current = next;

            if (next.ConnectionCount == 2) break; // We have reached the bottom left corner
        }

        // Now fill in the rest of the grid
        for (int y = 1; y < Dimension; y++)
        {
            for(int x = 1; x < Dimension; x++)
            {
                var pointAbove = new Point { X = x, Y = y - 1 };
                var pointLeft = new Point { X = x - 1, Y = y };
                
                var lightAbove = LightByPoint[pointAbove];
                var lightLeft = LightByPoint[pointLeft];
                
                var nextID = lightAbove.ConnectedLights
                    .Intersect(lightLeft.ConnectedLights)
                    .Except(assignedIds)
                    .Single();
                var next = LightByID[nextID];
                var nextPoint = new Point { X = x, Y = y };
                LightByPoint[nextPoint] = next;
                PointByLightID[next.ID] = nextPoint;
                assignedIds.Add(next.ID);
            }
        }

        if(assignedIds.Count != LightByID.Count) throw new Exception("Not all lights were assigned.");
    }

    public long GetCenterID()
    {
        int coordinate = Dimension / 2;
        return LightByPoint[new Point { X = coordinate, Y = coordinate }].ID;
    }

    public Point GetPositionedPointFromID(int id)
    {
        var gridPoint = PointByLightID.TryGetValue(id, out var point) ? point : throw new ArgumentException("Point not found for ID " + id, nameof(id));
        return gridPoint.AddVector(Offset);
    }
}

record Light
{
    public int ID { get; private set; }

    public HashSet<int> ConnectedLights { get; private set; } = [];

    public int ConnectionCount => ConnectedLights.Count;

    public Light(string text)
    {
        var ints = Tools.ParseInts(text);
        ID = ints[0];

        foreach (var id in ints.Skip(1))
        {
            ConnectedLights.Add(id);
        }
    }

    public Light(int id)
    {
        ID = id;
    }
}

record Point
{
    public int X { get; init; }
    public int Y { get; init; }

    public Point GetNeightboringPoint(Direction direction)
    {
        return direction switch
        {
            Direction.Left => this with { X = X - 1 },
            Direction.Right => this with { X = X + 1 },
            Direction.Bottom => this with { Y = Y + 1 },
            Direction.Top => this with { Y = Y - 1 },
            _ => throw new ArgumentException("Unknown direction", nameof(direction)),
        };
    }

    public Point AddVector(Point vector)
    {
        return new Point{X = X + vector.X, Y = Y + vector.Y};
    }

    public Point GetVectorTo(Point to)
    {
        int x = to.X - X;
        int y = to.Y - Y;

        return new Point{X = x, Y = y};
    }

}

enum Direction
{
    Left,
    Right,
    Top,
    Bottom
}

public static class Tools
{
    public static int[] ParseInts(string input)
    {
        return
            System.Text.RegularExpressions.Regex.Matches(input, @"\d+")
            .Select(m => int.Parse(m.Value))
            .ToArray();
    }
}