// #define Sample

{
#if Sample
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day01\Sample.txt";
#else
    string fileName = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day01\Full.txt";
#endif

    long[] numbers = File.ReadAllLines(fileName).Select(long.Parse).ToArray();

    Console.WriteLine("Part 1: " + Part1(numbers));
    Console.WriteLine("Part 2: " + Part2(numbers));
    Console.ReadLine();
}

long Part1(long[] numbers)
{
    return numbers.GroupBy(g => g).OrderByDescending(g => g.Count()).Take(3).Aggregate(1L, (a, b) => a * b.First());
}

long Part2(long[] numbers)
{
    return numbers.GroupBy(g => g).OrderBy(g => g.Count()).Take(3).Aggregate(1L, (a, b) => a * b.First());
}