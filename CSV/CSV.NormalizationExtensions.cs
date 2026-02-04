namespace Csv;

public static class CsvNormalizationExtensions
{
    extension(CSV csv)
    {
        public void NormalizeColumns(INormalizationRule rule, List<string> columns) =>
            rule.Normalize(ref csv._data, columns);

        public void NormalizeColumns(IRowNormalizationRule rule, IReadOnlyList<string> columns)
        {
            if (rule is null)
                throw new ArgumentNullException(nameof(rule));
            if (columns is null)
                throw new ArgumentNullException(nameof(columns));

            foreach (var row in csv._data)
            {
                rule.Normalize(row, columns);
            }
        }

        public void NormalizeColumns(CsvNormalizationRule rule, IReadOnlyList<string> columns)
        {
            if (rule is null)
                throw new ArgumentNullException(nameof(rule));

            NormalizeColumns(rule.ToRowRule(), columns);
        }

        public CSV NormalizeColumnsCopy(INormalizationRule rule, IReadOnlyList<string> columns)
        {
            if (rule is null)
                throw new ArgumentNullException(nameof(rule));
            if (columns is null)
                throw new ArgumentNullException(nameof(columns));

            var copied = csv._data.Select(CloneRow).ToList();
            var columnList = columns as List<string> ?? columns.ToList();
            rule.Normalize(ref copied, columnList);
            return new CSV(copied) { Heading = csv.Heading };
        }

        public CSV NormalizeColumnsCopy(IRowNormalizationRule rule, IReadOnlyList<string> columns)
        {
            if (rule is null)
                throw new ArgumentNullException(nameof(rule));
            if (columns is null)
                throw new ArgumentNullException(nameof(columns));

            var normalized = csv._data.Select(row => rule.Normalize(CloneRow(row), columns)).ToList();
            return new CSV(normalized) { Heading = csv.Heading };
        }

        public CSV NormalizeColumnsCopy(CsvNormalizationRule rule, IReadOnlyList<string> columns)
        {
            if (rule is null)
                throw new ArgumentNullException(nameof(rule));

            return NormalizeColumnsCopy(rule.ToRowRule(), columns);
        }
    }

    private static Row CloneRow(Row row)
    {
        var output = new Row();
        foreach (var kvp in row)
        {
            output[kvp.Key] = kvp.Value;
        }

        return output;
    }
}
