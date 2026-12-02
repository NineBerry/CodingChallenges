#define Sample

{
#if Sample
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day02\Sample.txt";
#else
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day02\Full.txt";
#endif

    string program = File.ReadAllText(fileName);

    ThunderField thunderField = new();

    Console.WriteLine("Part 1: " + Part1(thunderField, program));
    Console.WriteLine("Part 2: " + Part2(thunderField, program));
    Console.ReadLine();
}

long Part1(ThunderField thunderField, string program)
{
    return thunderField.ApplyProgram(program);
}

long Part2(ThunderField thunderField, string program)
{
    return thunderField.ApplyProgramWithCheat(program);
}

public class ThunderField
{
    private const string fieldPattern = "roygbv";
    private Dictionary<(char From, char To), int> Distances { get; } = [];

    public ThunderField()
    {
        InitDistances();
    }

    private void InitDistances()
    {
        string repeatingPattern = fieldPattern + fieldPattern;

        foreach(var from in fieldPattern)
        {
            foreach(var to in fieldPattern)
            {
                int distance = repeatingPattern.IndexOf(to, repeatingPattern.IndexOf(from) + 1) - repeatingPattern.IndexOf(from);
                Distances.Add((from, to), distance);
            }
        }
    }

    public long ApplyProgram(string program)
    {
        char current = 'r';
        long distance = 0;

        foreach (var instruction in program)
        {
            distance += Distances[(current, instruction)];
            current = instruction;
        }

        return distance;
    }

    public long ApplyProgramWithCheat(string program)
    {
        var availableCommands = program.CountBy(c => c).ToDictionary();
        char current = 'r';
        long distance = 0;

        while (availableCommands.Any())
        {
            char next = availableCommands.Keys.MaxBy(to => Distances[(current, to)]);

            distance += Distances[(current, next)] + Distances[(next, next)] * (availableCommands[next] - 1);
            current = next;
            availableCommands.Remove(next);
        }


        return distance;
    }
}   