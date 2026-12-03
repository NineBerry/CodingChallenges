// #define Sample

{
#if Sample
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day03\Sample.txt";
#else
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day03\Full.txt";
#endif

    Grid grid = new Grid(File.ReadAllLines(fileName));

    Console.WriteLine("Part 1: " + Part1(grid));
    Console.WriteLine("Part 2: " + Part2(grid));
    Console.ReadLine();
}

long Part1(Grid grid)
{
    return grid.CountSquares(); 
}

long Part2(Grid grid)
{
    return grid.CountPotentiallyRotatedSquares();
}

class Grid
{
    private readonly string[] Forest;

    public Grid(string[] input)
    {
        Forest = input;
        Width = Forest.First().Length;
        Height = Forest.Length;
    }

    private readonly int Width;
    private readonly int Height;

    private enum CheckResult {True, False,OutOfBounds}

    private CheckResult IsTree(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return CheckResult.OutOfBounds;
        return Forest[y][x] == '#' ? CheckResult.True : CheckResult.False;
    }

    public int CountSquares()
    {
        int count = 0;

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                int maxMove = Math.Max(Width - x, Height - y);

                for (int move = 1; move < maxMove; move++)
                {
                    var check = IsSquare(x, y, move);
                    if (check == CheckResult.True)
                    {
                        count++;
                    }
                    else if(check == CheckResult.OutOfBounds)
                    {
                        break;
                    }
                }
            }
        }
        
        return count;
    }

    private CheckResult IsSquare(int x, int y, int size)
    {
        return IsPotentiallyRotatedSquare(x, y, size, 0);
    }

    internal long CountPotentiallyRotatedSquares()
    {
        int count = 0;

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                int maxMove = Math.Max(Width - x, Height - y);

                for (int move1 = 1; move1 < maxMove; move1++)
                {
                    for (int move2 = 0; move2 < maxMove; move2++)
                    {
                        var check = IsPotentiallyRotatedSquare(x, y, move1, move2);

                        if (check == CheckResult.True)
                        {
                            // Console.WriteLine($"Found potentially rotated square at ({x}, {y}) with move1 {move1} and move2 {move2}");
                            count++;
                        }
                        else if (check == CheckResult.OutOfBounds)
                        {
                            break;
                        }
                    }
                }
            }
        }

        return count;
    }

    private CheckResult IsPotentiallyRotatedSquare(int x, int y, int move1, int move2)
    {
        var check1 = IsTree(x, y);
        if(check1 == CheckResult.OutOfBounds) return CheckResult.OutOfBounds;

        x += move1; y += move2;
        var check2 = IsTree(x, y);
        if (check2 == CheckResult.OutOfBounds) return CheckResult.OutOfBounds;
        
        x -= move2; y += move1;
        var check3 = IsTree(x, y);
        if (check3 == CheckResult.OutOfBounds) return CheckResult.OutOfBounds;

        x -= move1; y -= move2;
        var check4 = IsTree(x, y);
        if (check4 == CheckResult.OutOfBounds) return CheckResult.OutOfBounds;

        if (
            check1 == CheckResult.False ||
            check2 == CheckResult.False ||
            check3 == CheckResult.False ||
            check4 == CheckResult.False)
        {
            return CheckResult.False;
        }

        return CheckResult.True;
    }
}