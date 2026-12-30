using System.Text;
using Csv;
using Xunit;

namespace CsvTests;

/// <summary>Values holding quotes, delimiters and line breaks, written and read as RFC 4180 describes.</summary>
public class QuotingTests
{
    private static string Write(CSV csv, Delimeter delimeter = default)
    {
        using var stream = new MemoryStream();
        csv.Save(stream, delimeter, leaveStreamOpen: true);
        return Encoding.UTF8.GetString(stream.ToArray()).TrimStart('\uFEFF').ReplaceLineEndings("\n");
    }

    private static CSV Read(string text, Delimeter delimeter = default) =>
        new(new MemoryStream(Encoding.UTF8.GetBytes(text)), delimeter);

    private static CSV OneRow(string value) => new([new Row { ["A"] = value, ["B"] = "next" }]);

    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("13\" screen", "\"13\"\" screen\"")]
    [InlineData("screen 15\"", "\"screen 15\"\"\"")]
    [InlineData("\"", "\"\"\"\"")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("two\nlines", "\"two\nlines\"")]
    public void Save_QuotesAValueAndDoublesTheQuotesInIt(string value, string written) =>
        Assert.Equal($"A,B\n{written},next\n", Write(OneRow(value)));

    [Theory]
    [InlineData("13\" screen")]
    [InlineData("screen 15\"")]
    [InlineData("\"")]
    [InlineData("\"\"")]
    [InlineData("\"quoted\"")]
    [InlineData("say \"a, b\", then \"c\"")]
    [InlineData("ends with a comma,")]
    [InlineData("")]
    public void AValueSurvivesARoundTrip(string value)
    {
        var row = Read(Write(OneRow(value)))[0];

        Assert.Equal(value, row["A"]);
        Assert.Equal("next", row["B"]);
    }

    [Fact]
    public void AHeaderSurvivesARoundTrip()
    {
        var csv = new CSV([new Row { ["Size (\")"] = "13", ["Name, full"] = "x" }]);

        var read = Read(Write(csv))[0];

        Assert.Equal("13", read["Size (\")"]);
        Assert.Equal("x", read["Name, full"]);
    }

    [Theory]
    [InlineData(';')]
    [InlineData('\t')]
    [InlineData('~')]
    public void AValueHoldingAnotherDelimiterSurvivesARoundTrip(char delimiter)
    {
        var value = $"one{delimiter}two";

        var row = Read(Write(OneRow(value), delimiter), delimiter)[0];

        Assert.Equal(value, row["A"]);
        Assert.Equal("next", row["B"]);
    }

    [Fact]
    public void Read_UndoublesQuotesWrittenByAnotherProgram()
    {
        var row = Read("A,B\n\"13\"\" screen\",next\n")[0];

        Assert.Equal("13\" screen", row["A"]);
        Assert.Equal("next", row["B"]);
    }

    /// <summary>Versions before 1.2.3 didn't double quotes. An even number of them still reads as it did.</summary>
    [Fact]
    public void Read_AcceptsFilesFromEarlierVersions()
    {
        var row = Read("A,B\n\"a \"b\" c\",next\n")[0];

        Assert.Equal("a \"b\" c", row["A"]);
        Assert.Equal("next", row["B"]);
    }

    [Fact]
    public void Read_ALoneQuoteDoesNotThrow() => Assert.NotNull(Read("A\n\"")[0]);

    [Fact]
    public void Read_LeavesDoubledQuotesInAnUnquotedValueAlone() =>
        Assert.Equal("a\"\"b", Read("A,B\na\"\"b,next\n")[0]["A"]);
}
