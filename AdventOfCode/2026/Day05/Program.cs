// #define Sample

{
#if Sample
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day05\Sample.txt";
#else
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day05\Full.txt";
#endif

    var instructions = Instruction.ParseMany(File.ReadAllText(fileName));
    
    Console.WriteLine("Part 1: " + Solve(instructions, 3));
    Console.WriteLine("Part 2: " + Solve(instructions, int.MaxValue));
    Console.ReadLine();
}

long Solve(Instruction[] instructions, int maxButtonPresses)
{
    Microwave microwave = new Microwave(instructions);
    microwave.PressButtons(maxButtonPresses);

    return microwave.GetAvailableCookTimes().Sum();
}

public class Microwave
{
    private Instruction[] Instructions;

    public Microwave(Instruction[] instructions)
    {
        Instructions = instructions;
    }

    public void PressButtons(int maxButtonPresses)
    {
        Queue<(long Value, int ButtonsPressed)> queue = [];
        queue.Enqueue((0, 0));

        while(queue.TryDequeue(out var current))
        {
            if (current.Value < 10_000)
            {
                // Value is in range, so we can make it available and press more buttons
                
                if (!MakeCookTimeAvailable(current.Value))
                {
                    // New cook time, so we can get new values by pressing more buttons
                    
                    if (current.ButtonsPressed < maxButtonPresses)
                    {
                        // max button pressed not yet reached, so we can press more buttons
                        
                        foreach (var instruction in Instructions)
                        {
                            var newValue = instruction.Apply(current.Value);
                            queue.Enqueue((newValue, current.ButtonsPressed + 1));
                        }
                    }
                }
            }
        }

    }

    private HashSet<long> AvailableCookTimes = [];

    /// <summary>
    /// true if the cook time was already available, false if it was added to the list of available cook times
    /// </summary>
    private bool MakeCookTimeAvailable(long cookTime)
    {
        if (AvailableCookTimes.Contains(cookTime))
            return true;
        AvailableCookTimes.Add(cookTime);
        return false;
    }

    public IEnumerable<long> GetAvailableCookTimes() => [.. AvailableCookTimes];
}

public abstract class Instruction
{
    public abstract long Apply(long input);

    public static Instruction Parse(string text)
    {
        return text switch
        {
            "oct" => new OctalInstruction(),
            "bksp" => new BackspaceInstruction(),
            _ when text.StartsWith("*") => new MultiplyInstruction { Value = long.Parse(text.Split('*')[1]) },
            _ when text.StartsWith("/") => new DivideInstruction { Value = long.Parse(text.Split('/')[1]) },
            _ when text.Contains("->") =>
                new ReplaceInstruction
                {
                    OldValue = long.Parse(text.Split("->")[0]),
                    NewValue = long.Parse(text.Split("->")[1])
                },
            _ => new AppendInstruction { Value = long.Parse(text) }
        };
    }

    public static Instruction[] ParseMany(string text)
    {
        return System.Text.RegularExpressions.Regex
            .Matches(text, @"\[(.+?)\]")
            .Select(m => Parse(m.Groups[1].Value))
            .ToArray();
    }
}

public class AppendInstruction : Instruction
{
    public long Value { get; init; }

    public override long Apply(long input)
    {
        return input * 10 + Value;
    }
}

public class MultiplyInstruction : Instruction
{
    public long Value { get; init; }
    public override long Apply(long input)
    {
        return input * Value;
    }
}

public class DivideInstruction : Instruction
{
    public long Value { get; init; }
    public override long Apply(long input)
    {
        return input / Value;
    }
}

public class ReplaceInstruction : Instruction
{
    public long OldValue { get; init; }
    public long NewValue { get; init; }
    public override long Apply(long input)
    {
        return long.Parse(input.ToString().Replace(OldValue.ToString(), NewValue.ToString()));
    }
}

public class OctalInstruction : Instruction
{
    public override long Apply(long input)
    {
        return Convert.ToInt64(Convert.ToString(input, 8));
    }
}

public class BackspaceInstruction : Instruction
{
    public override long Apply(long input)
    {
        return input / 10;
    }
}