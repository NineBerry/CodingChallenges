// #define Sample

{
#if Sample
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day08\Sample.txt";
#else
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day08\Full.txt";
#endif

    PasswordGenerator passwordGenerator = new(fileName);

    Console.WriteLine("Part 1: " + Part1(passwordGenerator));
    Console.WriteLine("Part 2: " + Part2(passwordGenerator));
    Console.ReadLine();
}

string Part1(PasswordGenerator passwordGenerator) => passwordGenerator.GeneratePassword(0);

string Part2(PasswordGenerator passwordGenerator) => passwordGenerator.GeneratePassword(PasswordGenerator.HardPasswordOffset);

class PasswordGenerator
{
    public const long HardPasswordOffset = 100_000_000_000_000L;
    private const long MaxInteresting = HardPasswordOffset * 2;

    private readonly string Seed;
    private readonly int SeedLength;
    private readonly int RequestedStart;
    private readonly int RequestedLength;

    // Start is 0-based
    private List<(long Step, long Start)> Steps = [];

    public PasswordGenerator(string fileName)
    {
        var lines = File.ReadAllLines(fileName);

        Seed = lines[0].Substring(6);
        SeedLength = Seed.Length;
        RequestedStart = Convert.ToInt32(lines[1].Substring(16));
        RequestedLength = Convert.ToInt32(lines[2].Substring(17));

        CacheSeed();

        CalculateSteps();
    }

    private void CacheSeed()
    {
        foreach (var i in Enumerable.Range(0, SeedLength))
        {
            Cache[i] = Seed[i];
        }
    }

    private void CalculateSteps()
    {
        long start = 0;
        int step = 1;

        while (start < MaxInteresting)
        {
            Steps.Add((step, start));

            start += step;
            step++;

        }
    }

    public string GeneratePassword(long offset)
    {
        string result = "";

        long start = offset + RequestedStart - 1;

        for (long i = start; i < start + RequestedLength; i++)
        {
            result += GetCharacter(i);
        }

        return result;
    }

    private Dictionary<long, char> Cache = [];
    public char GetCharacter(long position)
    {
        if (Cache.TryGetValue(position, out char character))
        {
            return character;
        }

        var positionInGrowth = position - SeedLength;
        var step = GetStepForPosition(positionInGrowth);

        var offsetWithinStep = positionInGrowth - step.Start;

        var sourceSegmentStart = step.Length - 1; // -1 because go from 1 based to 0-based
        long sourceCharacterPosition = sourceSegmentStart + step.Length - 1 - offsetWithinStep;

        character = GetCharacter(sourceCharacterPosition);

        Cache[position] = character;

        return character;
    }

    private (long Start, long Length) GetStepForPosition(long position)
    {
        // Could speed up using binary search but is fast enough for now

        var step = Steps.FindIndex(l => l.Start > position) - 1;

        return (Steps[step].Start, Steps[step].Step);
    }

}

/*
 * Code originally used for Part 1
 * 

    private StringBuilder GenerateFullString(int minLength)
    {
        StringBuilder builder = new(Seed);

        int step = 1;

        while(builder.Length < minLength)
        {
            string toCopy = builder.ToString(step-1, step);
            builder.Append(toCopy.StringReverse());

            step++;
        }

        return builder;
    }


public static class Tools
{
    public static string StringReverse(this string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return string.Create(input.Length, input, static (span, str) =>
        {
            str.AsSpan().CopyTo(span);
            span.Reverse();
        });
    }
}
*/
