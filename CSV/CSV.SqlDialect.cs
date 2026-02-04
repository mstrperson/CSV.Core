namespace Csv;

public interface ICsvSqlDialect
{
    string FormatIdentifier(string identifier);
    string FormatValue(string value, string sqlType);
    string NullLiteral { get; }
}

public sealed class MySqlDialect : ICsvSqlDialect
{
    public static readonly MySqlDialect Instance = new();

    public string FormatIdentifier(string identifier) => identifier;

    public string FormatValue(string value, string sqlType)
    {
        if (RequiresQuoting(sqlType))
        {
            if (value.Contains("'"))
                value = value.Replace("'", @"\'");
            return $"'{value}'";
        }

        return value;
    }

    public string NullLiteral => "NULL";

    private static bool RequiresQuoting(string sqlType) =>
        sqlType.StartsWith("DATE") || sqlType.StartsWith("var") || sqlType.StartsWith("TEXT");
}

public sealed class MsSqlDialect : ICsvSqlDialect
{
    public static readonly MsSqlDialect Instance = new();

    public string FormatIdentifier(string identifier) =>
        $"[{identifier.Replace("]", "]]")}]";

    public string FormatValue(string value, string sqlType)
    {
        if (RequiresQuoting(sqlType))
        {
            var escaped = value.Replace("'", "''");
            return $"N'{escaped}'";
        }

        return value;
    }

    public string NullLiteral => "NULL";

    private static bool RequiresQuoting(string sqlType) =>
        sqlType.StartsWith("DATE", StringComparison.OrdinalIgnoreCase)
        || sqlType.StartsWith("DATETIME", StringComparison.OrdinalIgnoreCase)
        || sqlType.StartsWith("NVAR", StringComparison.OrdinalIgnoreCase)
        || sqlType.StartsWith("VAR", StringComparison.OrdinalIgnoreCase)
        || sqlType.StartsWith("TEXT", StringComparison.OrdinalIgnoreCase);
}

public abstract record CsvSqlDialect
{
    public sealed record MySql : CsvSqlDialect;
    public sealed record MsSql : CsvSqlDialect;
}

public static class CsvSqlDialectExtensions
{
    public static ICsvSqlDialect ToDialect(this CsvSqlDialect dialect) =>
        dialect switch
        {
            CsvSqlDialect.MySql => MySqlDialect.Instance,
            CsvSqlDialect.MsSql => MsSqlDialect.Instance,
            _ => throw new ArgumentOutOfRangeException(nameof(dialect))
        };
}
