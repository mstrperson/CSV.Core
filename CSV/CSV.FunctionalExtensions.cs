namespace Csv;

public static class CsvFunctionalExtensions
{
    extension(CSV csv)
    {
        public CSV WithRows(IEnumerable<Row> rows)
        {
            if (rows is null)
                throw new ArgumentNullException(nameof(rows));

            return new CSV(rows) { Heading = csv.Heading };
        }

        public CSV MapRows(Func<Row, Row> selector)
        {
            if (selector is null)
                throw new ArgumentNullException(nameof(selector));

            return csv.WithRows(csv.Select(selector));
        }

        public CSV FilterRows(Func<Row, bool> predicate)
        {
            if (predicate is null)
                throw new ArgumentNullException(nameof(predicate));

            return csv.WithRows(csv.Where(predicate));
        }

        public CSV SelectColumns(params string[] columns)
        {
            columns ??= [];

            IEnumerable<Row> projected = csv.Select(row =>
            {
                var output = new Row();
                foreach (string column in columns)
                {
                    output[column] = row[column];
                }
                return output;
            });

            return csv.WithRows(projected);
        }
    }

    extension(Row row)
    {
        public string GetValueOrDefault(string key, string defaultValue = "") =>
            row.TryGetValue(key, out var value) ? value : defaultValue;
    }
}
