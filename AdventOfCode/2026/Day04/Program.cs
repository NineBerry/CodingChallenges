// #define Sample

using System.Text;

{
#if Sample
    string fileNamePart1 = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day04\Sample1.txt";
    string fileNamePart2 = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day04\Sample2.txt";
#else
    string fileNamePart1 = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day04\Full.txt";
    string fileNamePart2 = @"D:\Dropbox\Work\CodingChallenges\AdventOfCode\2026\Day04\Full.txt";
#endif

    Console.WriteLine("Part 1: " + Part1(fileNamePart1));
    Console.WriteLine("Part 2: " + Part2(fileNamePart2));
    Console.ReadLine();
}

long Part1(string fileName)
{
    string[] barcodes = File.ReadAllLines(fileName);
    
    return barcodes.Sum(DetermineFewestInstructions);
}

long Part2(string fileName)
{
    string[] barcodeParts = File.ReadAllLines(fileName);
    
    string singleBarcode = string.Join("", barcodeParts);
    return DetermineFewestInstructions(singleBarcode); ;
}


long DetermineFewestInstructions(string targetBarcode)
{
    for(int i= 1; i <= targetBarcode.Length; i++)
    {
        string prefix = targetBarcode.Substring(0, i);
        
        if (TryMatch(prefix, targetBarcode))
        {
            return prefix.Length;
        }
    }

    throw new Exception("Unexpected: No match");
}

bool TryMatch(string originalPrefix, string targetBarcode)
{
    StringBuilder adaptingPrefix = new StringBuilder(originalPrefix);
    
    int targetPositionToCheck = 0;
    int prefixPositionToCheck = 0;

    while (targetPositionToCheck < targetBarcode.Length)
    {
        char prefixCharToCheck = adaptingPrefix[prefixPositionToCheck];
        char targetCharToCheck = targetBarcode[targetPositionToCheck];

        if(prefixCharToCheck == '?')
        {
            // Prefix must now commit to use the target character at this position
            adaptingPrefix[prefixPositionToCheck] = targetCharToCheck;  
        }
        else if(targetCharToCheck == '?')
        {
            // Target accepts any char
        }
        else if(prefixCharToCheck == targetCharToCheck)
        {
            // Characters match
        }
        else
        {
            // definitive failure matching
            return false;
        }

        targetPositionToCheck++;
        prefixPositionToCheck++;

        // Wrap around prefix
        if (prefixPositionToCheck >= originalPrefix.Length) prefixPositionToCheck = 0;
    }

    // No failure, we have a match
    return true;
}