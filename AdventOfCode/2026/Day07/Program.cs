// #define Sample

using Google.OrTools.Sat;
using System.Text.RegularExpressions;

{
#if Sample
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day07\Sample.txt";
#else
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day07\Full.txt";
#endif

    Map map = new Map(fileName);

    map.RemoveIrrelevantInstructions();
    map.TryResolveEverything();

    Console.WriteLine("Part 1 with own code: " + SolveWithOwnCode(map, Map.LOCATION_SHOVEL));
    Console.WriteLine("Part 1 with OR Tools: " + SolveWithORTools(map, Map.LOCATION_SHOVEL));

#if !Sample
    Console.WriteLine("Part 2 with own code: " + SolveWithOwnCode(map, Map.LOCATION_X));
    Console.WriteLine("Part 2 with OR Tools: " + SolveWithORTools(map, Map.LOCATION_X));
#endif
    
    Console.ReadLine();
}


string SolveWithOwnCode(Map map, string location)
{
    var point = map.Locations[location].Coordinates!;
    return $"{point?.X},{point?.Y}";
}

string SolveWithORTools(Map map, string location)
{
    var instructions = map.GetRelevantInstructionsForLocation(location);
    
    Dictionary<string, IntVar> variables = [];

    CpModel model = new();

    foreach (var instruction in instructions)
    {
        var locationX = MakeVariable(MakeXName(instruction.Location));
        var locationY = MakeVariable(MakeYName(instruction.Location));

        if (instruction is IsAtInstruction isAtInstruction)
        {
            model.Add(locationX == isAtInstruction.Coordinates.X);
            model.Add(locationY == isAtInstruction.Coordinates.Y);
        }
        else if (instruction is IsRelativeToInstruction relativeInstruction)
        {
            var relativeX = MakeVariable(MakeXName(relativeInstruction.RelativeLocation));
            var relativeY = MakeVariable(MakeYName(relativeInstruction.RelativeLocation));

            model.Add(locationX == relativeX + relativeInstruction.Vector.X);
            model.Add(locationY == relativeY + relativeInstruction.Vector.Y);
        }
        else if (instruction is IsBetweenInstruction betweenInstruction)
        {
            var locationAX = MakeVariable(MakeXName(betweenInstruction.LocationA));
            var locationAY = MakeVariable(MakeYName(betweenInstruction.LocationA));
            var locationBX = MakeVariable(MakeXName(betweenInstruction.LocationB));
            var locationBY = MakeVariable(MakeYName(betweenInstruction.LocationB));

            model.Add(locationAX + locationBX == 2 * locationX);
            model.Add(locationAY + locationBY == 2 * locationY);
        }
    }

    Location solutionLocation = map.Locations[location];
    var solutionXVar = MakeVariable(MakeXName(solutionLocation));
    var solutionYVar = MakeVariable(MakeYName(solutionLocation));
    int solutionX = 0;
    int solutionY = 0;

    CpSolver solver = new CpSolver();
    CpSolverStatus status = solver.Solve(model);

    if (status == CpSolverStatus.Optimal)
    {
        solutionX = ((int)solver.Value(solutionXVar));
        solutionY = ((int)solver.Value(solutionYVar));
    }
    else
    {
        Console.WriteLine($"No integer solution found. Status: {status}");
    }

    if (solutionX == 0 && solutionY == 0) return "";

    return $"{solutionX},{solutionY}";

    IntVar MakeVariable(string name)
    {
        if (!variables.TryGetValue(name, out var variable))
        {
            variable = model.NewIntVar(-1_000_000, +1_000_000, name);
            variables.Add(name, variable);
        }

        return variable;
    }

    string MakeXName(Location location)
    {
        return location.LocationName + "_x";
    }

    string MakeYName(Location location)
    {
        return location.LocationName + "_y";
    }

}

class Map 
{
    public const string LOCATION_SHOVEL = "SHOVEL";
    public const string LOCATION_X = "X";

    public Dictionary<string, Location> Locations { get; } = [];

    public Map(string fileName)
    {
        var lines = File.ReadAllLines(fileName);
        foreach (var line in lines)
        {
            LocationInstruction.Parse(line, this);
        }
    }

    internal Location GetOrCreateLocation(string locationName)
    {
        if (!Locations.ContainsKey(locationName))
        {
            Locations[locationName] = new Location { LocationName = locationName, Map = this };
        }
        return Locations[locationName];
    }

    internal void TrySolve()
    {
        foreach (var location in Locations.Values)
        {
            location.TrySolve();
        }
    }

    internal void RemoveIrrelevantInstructions()
    {
        HashSet<string> required = ["X", "SHOVEL"];

        // Try to remove not needed locations i.e. those appear only in 1 instruction
        // and are not the ones we are trying to solve for
        while (true)
        {
            var singleLocations = 
                Locations.Values
                .Where(l => l.Instructions.Count == 1)
                .Select(l => l.LocationName)
                .Except(required)
                .ToArray();

            if (!singleLocations.Any()) break;

            foreach (var toRemove in singleLocations)
            {
                foreach (var location in Locations.Values)
                {
                    location.RemoveInstructionsFor(toRemove);
                    Locations.Remove(toRemove);
                }
            }
        }
    }

    internal void TryResolveEverything()
    {
        int previousResolved = -1;
        int resolved = Locations.Values.Count(l => l.HasKnownCoordinates);

        while (resolved > previousResolved)
        {
            TrySolve();

            previousResolved = resolved;
            resolved = Locations.Values.Count(l => l.HasKnownCoordinates);

            if (Locations.TryGetValue("X", out var x) && x.HasKnownCoordinates)
            {
                Console.WriteLine("X FOUND");
                break;
            }
        }

        var leftInstructions = Locations.Values.Where(l => l.MissingCoordinates).SelectMany(l => l.Instructions).Distinct().ToArray();
        foreach(var instruction in leftInstructions)
        {
            // Console.WriteLine(instruction);
        }

        foreach (var location in Locations.Values)
        {
            if (location.MissingCoordinates)
            {
                // Console.WriteLine("Missing: " + location.LocationName);
            }
        }
    }

    public LocationInstruction[] GetRelevantInstructionsForLocation(string locationName)
    {
        HashSet<LocationInstruction> set = [];

        Process(locationName);

        void Process(string name)
        {
            Location location = Locations[name];
            foreach(var instruction in location.Instructions)
            {
                if (!set.Contains(instruction))
                {
                    set.Add(instruction);
                    foreach(var nextName in instruction.GetRelatedLocationNames())
                    {
                        Process(nextName);
                    }
                }
            }
        }

        return set.ToArray();
    }
}

class Location
{
    public List<LocationInstruction> Instructions { get; } = [];

    public required Map Map { get; init; }

    public required string LocationName { get; init; }

    public Point? Coordinates { get; set; } = null;

    public void TrySolve()
    {
        foreach (var instruction in Instructions)
        {
            instruction.TrySolve();
        }
        foreach (var instruction in Instructions)
        {
            instruction.TrySolve();
        }
        foreach (var instruction in Instructions)
        {
            instruction.TrySolve();
        }


        var unresolvedLocations =
            Instructions
            .SelectMany(i => i.GetRelatedLocationNames())
            .Where(s => Map.Locations[s].MissingCoordinates)
            .Distinct()
            .ToArray();

        if (unresolvedLocations.Length == 1)
        {
            foreach (var instruction in Instructions)
            {
                instruction.TrySolve();
            }
        }

        if (unresolvedLocations.Length == 2)
        {
            foreach (var instruction in Instructions)
            {
                instruction.TrySolve();
            }
        }

        if (unresolvedLocations.Length == 2 && Instructions.All(i => i is IsBetweenInstruction))
        {
        }

        if(LocationName == "BFMQ")
        {

        }

        if (unresolvedLocations.Length >= 2 && Instructions.Count >= 2 && Instructions.All(i => i is IsRelativeToInstruction))
        {
        }
    }

    internal void RemoveInstructionsFor(string toRemove)
    {
        
        var previous = Instructions.ToArray();

        foreach(var instruction in previous)
        {
            if (instruction.GetRelatedLocationNames().Contains(toRemove))
            {
                Instructions.Remove(instruction);
            }
        }
    }

    public bool HasKnownCoordinates => Coordinates != null;
    public bool MissingCoordinates => Coordinates == null;
}

abstract partial class LocationInstruction
{
    public required Location Location { get; init; }
    public required Map Map { get; init; }

    public required string LocationName { get; init; }

    public abstract HashSet<string> GetRelatedLocationNames();

    public static LocationInstruction Parse(string input, Map map)
    {
        return
            TryMakeIsAtInstruction(input, map) ??
            TryMakeIsRelativeToInstruction(input, map) ??
            TryMakeIsBetweenInstruction(input, map) ??
            throw new Exception("Invalid instruction");
    }

    private static LocationInstruction? TryMakeIsBetweenInstruction(string input, Map map)
    {
        var match = IsBetweenPattern().Match(input);
        if (match.Success)
        {
            var locationName = match.Groups[1].Value;
            var locationAName = match.Groups[2].Value;
            var locationBName = match.Groups[3].Value;

            var location = map.GetOrCreateLocation(locationName);
            var locationA = map.GetOrCreateLocation(locationAName);
            var locationB = map.GetOrCreateLocation(locationBName);

            var instruction = new IsBetweenInstruction
            {
                Map = map,
                Location = location,
                LocationName = locationName,
                LocationA = locationA,
                LocationB = locationB
            };

            location.Instructions.Add(instruction);
            locationA.Instructions.Add(instruction);
            locationB.Instructions.Add(instruction);

            return instruction;
        }
        return null;
    }

    private static LocationInstruction? TryMakeIsRelativeToInstruction(string input, Map map)
    {
        var match = IsRelativePattern().Match(input);
        if (match.Success)
        {
            var locationName = match.Groups[1].Value;
            var x = int.Parse(match.Groups[2].Value);
            var y = int.Parse(match.Groups[3].Value);
            var relativeLocationName = match.Groups[4].Value;

            var location = map.GetOrCreateLocation(locationName);
            var relativeLocation = map.GetOrCreateLocation(relativeLocationName);

            var instruction = new IsRelativeToInstruction
            {
                Map = map,
                Location = location,
                LocationName = locationName,
                RelativeLocation = relativeLocation,
                Vector = new Point { X = x, Y = y }
            };

            location.Instructions.Add(instruction);
            relativeLocation.Instructions.Add(instruction);

            return instruction;
        }
        return null;
    }

    private static LocationInstruction? TryMakeIsAtInstruction(string input, Map map)
    {
        var match = IsAtPattern().Match(input);
        if (match.Success)
        {
            var locationName = match.Groups[1].Value;
            var x = int.Parse(match.Groups[2].Value);
            var y = int.Parse(match.Groups[3].Value);

            var location = map.GetOrCreateLocation(locationName);

            var instruction = new IsAtInstruction
            {
                Map = map,
                Location = location,
                LocationName = locationName,
                Coordinates = new Point { X = x, Y = y }
            };

            location.Instructions.Add(instruction);

            return instruction;
        }
        return null;
    }
    public abstract void TrySolve();

    [GeneratedRegex("^([a-zA-Z]+) is at (\\+?\\-?\\d+),(\\+?\\-?\\d+)$"), ]
    internal static partial Regex IsAtPattern();

    [GeneratedRegex("^([a-zA-Z]+) is (\\+?\\-?\\d+),(\\+?\\-?\\d+) from ([a-zA-Z]+)$")]
    internal static partial Regex IsRelativePattern();

    [GeneratedRegex("^([a-zA-Z]+) is between ([a-zA-Z]+) and ([a-zA-Z]+)$")]
    internal static partial Regex IsBetweenPattern();
}

class IsAtInstruction : LocationInstruction
{
    public required Point Coordinates { get; init; }

    public override HashSet<string> GetRelatedLocationNames()
    {
        return [LocationName];
    }

    public override void TrySolve()
    {
        if (Location.MissingCoordinates)
        {
            Location.Coordinates = Coordinates;
        }
    }

    public override string ToString()
    {
        return $"{LocationName} At {Coordinates}";
    }
}

class IsRelativeToInstruction : LocationInstruction
{
    public required Location RelativeLocation { get; init; }
    public required Point Vector { get; init; }

    public override HashSet<string> GetRelatedLocationNames()
    {
        return [LocationName, RelativeLocation.LocationName];
    }

    public override void TrySolve()
    {
        if (RelativeLocation.HasKnownCoordinates && Location.MissingCoordinates)
        {
            Location.Coordinates = RelativeLocation.Coordinates!.AddVector(Vector);
        }
        else if (RelativeLocation.MissingCoordinates && Location.HasKnownCoordinates)
        {
            RelativeLocation.Coordinates = Location.Coordinates!.SubtractVector(Vector);
        }
    }

    public override string ToString()
    {
        return $"{LocationName} is {Vector} from {RelativeLocation.LocationName}";
    }

}

class IsBetweenInstruction : LocationInstruction
{
    public required Location LocationA { get; init; }
    public required Location LocationB { get; init; }

    public override HashSet<string> GetRelatedLocationNames()
    {
        return [LocationName, LocationA.LocationName, LocationB.LocationName];
    }

    public override void TrySolve()
    {
        if(LocationA.HasKnownCoordinates && LocationB.HasKnownCoordinates && Location.MissingCoordinates)
        {
            Location.Coordinates = Point.GetBetween(LocationA.Coordinates!, LocationB.Coordinates!);
        }
        else if (LocationA.HasKnownCoordinates && LocationB.MissingCoordinates && Location.HasKnownCoordinates)
        {
            LocationB.Coordinates = Point.GetOpposite(LocationA.Coordinates!, Location.Coordinates!);
        }
        else if (LocationA.MissingCoordinates && LocationB.HasKnownCoordinates && Location.HasKnownCoordinates)
        {
            LocationA.Coordinates = Point.GetOpposite(LocationB.Coordinates!, Location.Coordinates!);
        }
    }

    public override string ToString()
    {
        return $"{LocationName} is between {LocationA.LocationName} and {LocationB.LocationName}";
    }
}

record Point
{
    public int X { get; init; }
    public int Y { get; init; }

    public static Point GetBetween(Point pointA, Point pointB)
    {
        int x = (pointA.X + pointB.X) / 2;
        int y = (pointA.Y + pointB.Y) / 2;

        return new Point { X = x, Y = y };
    }

    public static Point GetOpposite(Point point, Point mirror)
    {
        Point vector = mirror.GetVectorTo(point);
        return mirror.SubtractVector(vector);
    }

    public Point AddVector(Point vector)
    {
        return new Point { X = X + vector.X, Y = Y + vector.Y };
    }
    public Point SubtractVector(Point vector)
    {
        return new Point { X = X - vector.X, Y = Y - vector.Y };
    }

    public Point GetVectorTo(Point to)
    {
        int x = to.X - X;
        int y = to.Y - Y;

        return new Point { X = x, Y = y };
    }

    public override string ToString()
    {
        return $"{X},{Y}";
    }
}