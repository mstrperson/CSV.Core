using System.Text.RegularExpressions;

namespace Csv;

public static class CsvSqlExtensions
{
    extension(CSV csv)
    {
        public string CreateTableCommand(string tableName, CsvSqlDialect dialect) =>
            CreateTableCommand(tableName, dialect.ToDialect());

        public string CreateTableCommand(string tableName, ICsvSqlDialect dialect)
        {
            string output = string.Format("CREATE TABLE {0} (\n", tableName);
            int count = 0;
            var allKeys = csv.AllKeys;
            Dictionary<string, string> colcmds = allKeys.ToDictionary(colName => colName, colName => csv.GuessMySqlDataType(colName));

            foreach (string colName in allKeys)
            {
                count++;
                try
                {
                    string columnName = dialect.FormatIdentifier(colName);
                    output += string.Format("\t{0} {1}{2}\n", columnName, colcmds[colName], count < allKeys.Count ? "," : "");
                }
                catch
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("KeyNotFound:  {0}", colName);
                    Console.ForegroundColor = ConsoleColor.White;
                }
            }

            output += "\n);";

            return output;
        }

        public string ToCSharpRecordCode(string typeName, string accessLevel = "public") =>
            $"""
            {accessLevel} record {typeName}(
            \t{string.Join($",{Environment.NewLine}\t", csv.AllKeys.Select(k => $"{csv.GetDataType(k).Name} {k}"))});
            """;

        public Type GetDataType(string column) =>
            csv.GuessMySqlDataType(column) switch
            {
                "INT" => typeof(int),
                "DOUBLE" => typeof(double),
                "DATETIME" => typeof(DateTime),
                "TEXT" => typeof(string),
                _ => typeof(string)
            };

        public string GuessMySqlDataType(string column)
        {
            string type = "TEXT";
            List<string> col = csv.GetColumn(column);

            Regex interger = new Regex(@"^(null|-?\d+)$");
            Regex floating = new Regex(@"^(null|-?\d*\.?\d+)$");

            bool maybeInt = true;
            bool maybeDouble = true;
            bool maybeDateTime = true;

            int longest = 0;

            bool containsNulls = false;

            foreach (string value in col)
            {
                if (value.Length > longest) longest = value.Length;

                string lval = value.ToLowerInvariant();
                if (lval.Equals("privacysuppressed")) lval = "null";
                if (lval.Equals("null")) containsNulls = true;

                if (maybeInt && !interger.IsMatch(lval))
                    maybeInt = false;

                if (maybeDouble && !floating.IsMatch(lval))
                    maybeDouble = false;

                if (maybeDateTime && !lval.Equals("null") && !DateTime.TryParse(value, out _))
                    maybeDateTime = false;
            }

            type = (maybeDateTime, maybeInt, maybeDouble, longest) switch
            {
                (true, _, _, _) => "DATETIME",
                (_, true, _, _) => "INT",
                (_, _, true, _) => "DOUBLE",
                (_, _, _, <= 255) => "varchar(255)",
                _ => "TEXT"
            };

            if (containsNulls)
                type += " NULL";
            else
                type += " NOT NULL";

            return type;
        }

        public string MySQLCreateTableCommand(string tableName) =>
            CreateTableCommand(tableName, MySqlDialect.Instance);

        public string MSSQLCreateTableCommand(string tableName) =>
            CreateTableCommand(tableName, MsSqlDialect.Instance);

        public string InsertCommand(string tableName, CsvSqlDialect dialect) =>
            InsertCommand(tableName, dialect.ToDialect());

        public string InsertCommand(string tableName, ICsvSqlDialect dialect)
        {
            string output = string.Format("INSERT INTO {0}\n(", tableName);
            int count = 0;
            Dictionary<string, string> column_dataTypes = [];
            var allKeys = csv.AllKeys;
            foreach (string colName in allKeys)
            {
                count++;
                string columnName = dialect.FormatIdentifier(colName);
                output += string.Format("{0}{1}", columnName, count < allKeys.Count ? ", " : ")\nVALUES\n");

                string type = csv.GuessMySqlDataType(colName);
                column_dataTypes.Add(colName, type);
            }
            int rowCount = 0;
            foreach (Row row in csv)
            {
                rowCount++;
                count = 0;
                output += "(";
                foreach (string colName in allKeys)
                {
                    count++;
                    string value = row[colName];
                    string type = column_dataTypes[colName];
                    string formatted = row[colName].Equals("PrivacySuppressed")
                        ? dialect.NullLiteral
                        : dialect.FormatValue(value, type);

                    output += string.Format("{0}{1}", formatted, count < allKeys.Count ? ", " : ")");
                }
                if (rowCount < csv.RowCount)
                    output += ",\n";
            }

            output += ";";

            return output;
        }

        public string MySQLInsertCommand(string tableName) =>
            InsertCommand(tableName, MySqlDialect.Instance);

        public string MSSQLInsertCommand(string tableName) =>
            InsertCommand(tableName, MsSqlDialect.Instance);
    }
}
