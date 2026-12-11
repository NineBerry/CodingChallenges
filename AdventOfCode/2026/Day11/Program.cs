// #define Sample

{
#if Sample
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day11\Sample.txt";
#else
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day11\Full.txt";
#endif

    Instruction[] instructions = 
        File
        .ReadAllLines(fileName)
        .Select(Instruction.Parse)
        .ToArray();

    Console.WriteLine("Part 1: " + Part1(instructions));
    Console.WriteLine("Part 2: " + Part2(instructions));
    Console.ReadLine();
}

long Part1(Instruction[] instructions)
{
    long acc = 2026;

    foreach (var instruction in instructions)
    {
        acc = instruction.Apply(acc);
    }
    
    return acc;
}

long Part2(Instruction[] instructions)
{
    var reverseInstructions = instructions.Reverse().ToArray();

    InclusiveRange startRange = new InclusiveRange(2026, 2026);
    InclusiveRange[] ranges = [startRange];

    foreach(var instruction in reverseInstructions)
    {
        List<InclusiveRange> newRanges = [];

        foreach(var range in ranges)
        {
            newRanges.AddRange(instruction.DeduceInput(range));
        }

        ranges = InclusiveRange.CombineRanges(newRanges.ToArray());
    }
    
    return ranges.Sum(r => r.Length);
}


record Instruction
{
    public long AccumulatorSign = +1;
    public long OtherOperand = 0;
    public bool HasCondition = false;

    public char ConditionOperator;
    public long ConditionOperand;

    public long Apply(long acc)
    {
        long result = acc;

        if (SatisfiesOperator(acc))
        {
            result = acc * AccumulatorSign + OtherOperand;
        }

        return result;
    }

    public InclusiveRange[] DeduceInput(InclusiveRange range)
    {
        // Invert: result = acc * AccumulatorSign + OtherOperand
        long bound1 = (range.Start - OtherOperand) * AccumulatorSign;
        long bound2 = (range.End - OtherOperand) * AccumulatorSign;
        InclusiveRange transformed = new(Math.Min(bound1, bound2), Math.Max(bound1, bound2));

        if (!HasCondition)
        {
            return [transformed];
        }

        List<InclusiveRange> result = [];

        switch (ConditionOperator)
        {
            case '>':
                result.AddRange(transformed.Intersect(new InclusiveRange(ConditionOperand + 1, long.MaxValue)));
                result.AddRange(range.Intersect(new InclusiveRange(long.MinValue, ConditionOperand)));
                break;
            case '<':
                result.AddRange(transformed.Intersect(new InclusiveRange(long.MinValue, ConditionOperand - 1)));
                result.AddRange(range.Intersect(new InclusiveRange(ConditionOperand, long.MaxValue)));
                break;
            default:
                throw new Exception("Unknown Operator: " + ConditionOperator);
        }

        return result.ToArray();
    }

    private bool SatisfiesOperator(long acc)
    {
        if (!HasCondition) return true;

        return ConditionOperator switch
        {
            '>' => acc > ConditionOperand,
            '<' => acc < ConditionOperand,
            _ => throw new Exception("Unknown Operator: " + ConditionOperator)
        };
    }

    public static Instruction Parse(string text)
    {
        var parts = text.Split(" if ");

        Instruction result = new Instruction();

        string addition = parts[0].Substring(6);
        if (addition.StartsWith("acc"))
        {
            result.OtherOperand = long.Parse(addition.Substring(6));
        }
        else
        {
            result.AccumulatorSign = -1;
            result.OtherOperand = long.Parse(addition[..^6]);
        }

        if(parts.Length > 1)
        {
            result.HasCondition = true;
            string condition = parts[1];
            result.ConditionOperator = condition[4];
            result.ConditionOperand = long.Parse(condition.Substring(5));
        }

        return result;
    }
}


public record InclusiveRange
{
    public InclusiveRange(long start, long end)
    {
        Start = start;
        End = end;
    }

    public long Length
    {
        get => End - Start + 1;
    }

    public long Start { get; private set; }
    public long End { get; private set; }

    public InclusiveRange[] Intersect(InclusiveRange other)
    {
        long newStart = Math.Max(Start, other.Start);
        long newEnd = Math.Min(End, other.End);

        if (newStart <= newEnd) return [new InclusiveRange(newStart, newEnd)];
        return [];
    }

    public static InclusiveRange[] CombineRanges(InclusiveRange[] ranges)
    {
        ranges = [.. ranges.OrderBy(range => range.Start)];

        List<InclusiveRange> result = [ranges.First()];

        foreach (var range in ranges)
        {
            var last = result.Last();

            if (range.Start > last.End + 1)
            {
                result.Add(range);
            }
            else
            {
                last.End = Math.Max(last.End, range.End);
            }
        }

        return result.ToArray();
    }
}