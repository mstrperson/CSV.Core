using System;

namespace Csv;

public interface IConflictRule
{
    string Resolve(Row dataA, Row dataB, string conflictColumn);
}

public class UserResolveConflictRule : IConflictRule
{
    public string Resolve(Row dataA, Row dataB, string conflictColumn)
    {
        Console.WriteLine($"Conflicting Data in column '{conflictColumn}'.  Choose which data to keep.");
        Console.WriteLine($"1) {dataA[conflictColumn]}\n2) {dataB[conflictColumn]}\n3) *something else*");
        Console.Write(">> ");

        string choice = Console.ReadLine()!;
        return choice switch
        {
            "1" => dataA[conflictColumn],
            "2" => dataB[conflictColumn],
            _ => PromptForValue()
        };

        static string PromptForValue()
        {
            Console.WriteLine("Enter a value to replace.");
            Console.Write(">> ");
            return Console.ReadLine()!;
        }
    }
}

/// <summary>
/// This is a dummy rule for throwing away extra data that you don't care about.
/// No comparison is made.  This rule just returns data with what ever is in the dataA parameter of the conflict column.
/// </summary>
public class PickTheFirstConflictRule : IConflictRule
{
    /// <summary>
    /// Does not compare anything. Just returns the data in the first parameter
    /// </summary>
    /// <returns>The resolve.</returns>
    /// <param name="dataA">Data a.</param>
    /// <param name="dataB">Data b.</param>
    /// <param name="conflictColumn">Conflict column.</param>
    public string Resolve(Row dataA, Row dataB, string conflictColumn) =>
        dataA[conflictColumn];
}

public class YesBeatsNoConflictRule : IConflictRule
{
    /// <summary>
    /// The next rule in the conflict rule chain.
    /// </summary>
    public IConflictRule? NextRule;

    /// <summary>
    /// Check to see if Yes or No, and Yes wins!
    /// otherwise, hand off to the next rule
    /// </summary>
    /// <returns>The resolve.</returns>
    /// <param name="dataA">Data a.</param>
    /// <param name="dataB">Data b.</param>
    /// <param name="conflictColumn">Conflict column.</param>
    public string Resolve(Row dataA, Row dataB, string conflictColumn)
    {
        var a = dataA[conflictColumn].ToLower();
        var b = dataB[conflictColumn].ToLower();

        return (a, b) switch
        {
            ("n", "y") => "y",
            ("y", "n") => "y",
            ("no", "yes") => "yes",
            ("yes", "no") => "yes",
            _ => NextRule?.Resolve(dataA, dataB, conflictColumn)
                 ?? throw new ConflictRuleException("YesBeatsNo rule does not apply and NextRule is not defined.")
        };
    }
}

/// <summary>
/// Conflict rule exception.
/// </summary>
public class ConflictRuleException : Exception
{
    /// <summary>
    /// Nothing special here, just indicates a exception involving a conflict rule.
    /// </summary>
    /// <param name="message">Message.</param>
    /// <param name="innerException">Inner exception.</param>
    public ConflictRuleException(string message, Exception? innerException = null) : base(message, innerException)
    {
        
    }
}
