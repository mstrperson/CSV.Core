using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections;
using System.Text;

/// <summary>
/// Summary description for CSV
/// </summary>
namespace Csv;

public struct Delimeter
{
    public static Delimeter Comma = new Delimeter(',');
    public static Delimeter Semicolon = new Delimeter(';');
    public static Delimeter Tab = new Delimeter('\t');
    public static Delimeter Tilde = new Delimeter('~');

    private char _value = ',';

    public Delimeter() => _value = ',';
    private Delimeter(char value) => _value = value;

    public static implicit operator Delimeter(char ch) => ch switch
    {
        ',' => Delimeter.Comma,
        ';' => Delimeter.Semicolon,
        '\t' => Delimeter.Tab,
        '~' => Delimeter.Tilde,
        _ => Delimeter.Comma
    };

    public static implicit operator char(Delimeter value) => value._value == '\0' ? ',' : value._value;

    public override string ToString() => _value == '\0' ? "," : $"{_value}";
}


/// <summary>
/// Just a Dictionary of string, string data.
/// Keys are Column Headers.
/// Values are cell values in this row.
/// </summary>
public class Row : Dictionary<string,string>
{
    private static Row RowFromMatch(Match match)
    {
        var output = new Row();
        foreach (Group group in match.Groups)
            output[group.Name] = group.Value;

        return output;
    }

    private static void AddValues(Row row, IReadOnlyList<string> values, IReadOnlyList<string> headers)
    {
        int count = Math.Min(headers.Count, values.Count);
        for (int i = 0; i < count; i++)
        {
            string header = headers[i];
            while (row.ContainsKey(header))
                header = $"{header} ";

            row.Add(header, values[i]);
        }
    }

    internal static Row FromValues(IReadOnlyList<string> values, IReadOnlyList<string> headers)
    {
        var row = new Row();
        AddValues(row, values, headers);
        return row;
    }

    /// <summary>
    /// Split a column into multiple columns based on a regular expression with capture groups.
    /// </summary>
    /// <param name="column">Column name to split</param>
    /// <param name="extractionExpression">Regular Expression with capture groups for each new column to extract</param>
    /// <param name="multimatchIndex">if the regular expression matches multiple times, which match to use?  Default is 0, the first match.</param>
    /// <returns>a new row with extracted data only.</returns>
    public Row SplitColumn(string column, Regex extractionExpression, int multimatchIndex = 0)
    {
        var matches = extractionExpression.Matches(this[column]);
        if(matches.Count <= multimatchIndex) return [];
        var match = matches[multimatchIndex];
        return RowFromMatch(match);
    }

    /// <summary>
    /// Split a column into multiple columns based on a regular expression with capture groups.
    /// </summary>
    /// <param name="column">Column Name to split</param>
    /// <param name="extractionExpression">Regular Expression with capture groups for each new column to extract</param>
    /// <returns>CSV containing all matches of the regular expression split by the capture groups.</returns>
    public CSV MultiSplitColumn(string column, Regex extractionExpression) =>
        [..
            extractionExpression.Matches(this[column])
                .Select(RowFromMatch)
        ];

    public bool Equals(Row other) =>
        this.Keys.All(key => this[key].Equals(other[key]))
        && other.Keys.All(this.ContainsKey);
    
    /// <summary>
    /// extend the Dictionary Array Index Operator for a CSV Row.
    /// </summary>
    /// <param name="key">row header</param>
    /// <returns></returns>
    public new string this[string key]
    {
        // TODO: Revisit this indexer to distinguish missing vs empty values (e.g., TryGetValue or nullable).
        get => TryGetValue(key, out var value) ? value : "";
        set => base[key] = value;
    }

    public Row() { }
    public Row(string csvText, string[] headers, Delimeter delimeter = default)
    {
        var values = CsvParser.ParseRecord(csvText, delimeter);
        AddValues(this, values, headers);
    }

    /// <summary>
    /// get this row's data as a JSON string.
    /// </summary>
    public string JsonString
    {
        get
        {
            if (Count == 0)
                return "{\n}";

            var entries = this.Keys.Select(key => $"\"{key}\":\"{this[key]}\"");
            return "{\n\t" + string.Join(",\n\t", entries) + "\n}";
        }
    }
}

internal static class CsvParser
{
    public static List<string[]> ParseRecords(string content, Delimeter delimeter)
    {
        List<string[]> records = [];
        if (string.IsNullOrEmpty(content))
            return records;

        char delimiterChar = (char)delimeter;
        List<string> record = [];
        var field = new StringBuilder();
        bool inQuotes = false;
        bool fieldClosed = false;

        int i = 0;
        while (i < content.Length)
        {
            char ch = content[i];

            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < content.Length && content[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else if (i + 1 >= content.Length || IsDelimiterOrNewlineOrWhitespace(content[i + 1], delimiterChar))
                    {
                        inQuotes = false;
                        fieldClosed = true;
                    }
                    else
                    {
                        field.Append('"');
                    }
                }
                else
                {
                    field.Append(ch);
                }

                i++;
                continue;
            }

            if (fieldClosed)
            {
                if (ch == delimiterChar)
                {
                    AddField(record, field, ref fieldClosed);
                    i++;
                    continue;
                }

                if (IsNewline(ch))
                {
                    EndRecord(records, record, field, ref fieldClosed);
                    i = ConsumeNewline(content, i);
                    continue;
                }

                if (IsTrailingWhitespace(ch))
                {
                    i++;
                    continue;
                }

                fieldClosed = false;
                field.Append(ch);
                i++;
                continue;
            }

            if (ch == delimiterChar)
            {
                AddField(record, field, ref fieldClosed);
                i++;
                continue;
            }

            if (IsNewline(ch))
            {
                EndRecord(records, record, field, ref fieldClosed);
                i = ConsumeNewline(content, i);
                continue;
            }

            if (ch == '"' && field.Length == 0)
            {
                inQuotes = true;
                i++;
                continue;
            }

            field.Append(ch);
            i++;
        }

        if (inQuotes)
            inQuotes = false;

        if (field.Length > 0 || fieldClosed || record.Count > 0)
        {
            AddField(record, field, ref fieldClosed);
            records.Add(record.ToArray());
        }

        return records;
    }

    public static string[] ParseRecord(string recordText, Delimeter delimeter)
    {
        var records = ParseRecords(recordText, delimeter);
        return records.Count > 0 ? records[0] : [];
    }

    private static void AddField(List<string> record, StringBuilder field, ref bool fieldClosed)
    {
        record.Add(field.ToString());
        field.Clear();
        fieldClosed = false;
    }

    private static void EndRecord(List<string[]> records, List<string> record, StringBuilder field, ref bool fieldClosed)
    {
        AddField(record, field, ref fieldClosed);
        records.Add(record.ToArray());
        record.Clear();
    }

    private static bool IsNewline(char ch) => ch is '\n' or '\r';

    private static int ConsumeNewline(string content, int index) =>
        index + 1 < content.Length && content[index] == '\r' && content[index + 1] == '\n'
            ? index + 2
            : index + 1;

    private static bool IsTrailingWhitespace(char ch) => ch is ' ' or '\t';

    private static bool IsDelimiterOrNewlineOrWhitespace(char ch, char delimiterChar) =>
        ch == delimiterChar || IsNewline(ch) || IsTrailingWhitespace(ch);
}

/// <summary>
/// CSV document, a collection of Rows.
/// The CSV's collumn headers are the collected keys of all the rows in the document.
/// </summary>
public class CSV : IEnumerable<Row>
{
    public static CSV Open(string fileName, Delimeter delimeter = default) => new(File.OpenRead(fileName), delimeter);
    public static CSV Open(Stream stream, Delimeter delimeter = default) => new(stream, delimeter);

    public static CSV CreateFrom(IEnumerable<Row> rows) => new(rows);

    /// <summary>
    /// A title or heading for the table.  If you want one...
    /// </summary>
    public string Heading
    { get; set; }

    internal List<Row> _data;

    /// <summary>
    /// Readonly access to all of the rows of this table.
    /// </summary>

    /// <summary>
    /// Gets the Enumerator for iterating over this CSV.
    /// Enumerates the Rows of this CSV.
    /// </summary>
    /// <returns></returns>
    public IEnumerator<Row> GetEnumerator() => _data.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Readonly access to the data in this table by row number.
    /// </summary>
    /// <param name="index"></param>
    /// <returns></returns>
    public Row this[int index] => _data[index];

    public string JsonString
    {
        get
        {
            if (!_data.Any())
                return "[\n]";

            var rows = _data.Select(row => row.JsonString.Replace("\n", "\n\t"));
            return "[\n\t" + string.Join(",\n\t", rows) + "\n]";
        }
    }
    

    /// <summary>
    /// Query this table and find all rows that match a set of values.
    /// </summary>
    /// <param name="primaryKey"></param>
    /// <returns></returns>
    public CSV this[Row primaryKey]
    {
        get
        {
            CSV output = new CSV();
            foreach (Row row in this)
            {
                bool match = primaryKey.Keys.All(key => row.ContainsKey(key) && row[key].Equals(primaryKey[key]));
                if (match)
                    output.Add(row);
            }

            return output;
        }
    }

    /// <summary>
    /// Query this table and find all rows that match a set of regular expressions.
    /// Use this to find all rows where a data fits a particular set of regular expressions.
    /// for example, find all rows in a contact list where the Phone Number has a 540 area code
    /// and the street address is in a particular town.
    /// </summary>
    /// <param name="primaryKey"></param>
    /// <returns></returns>
    public CSV this[Dictionary<string, Regex> primaryKey]
    {
        get
        {
            CSV output = new CSV();
            foreach (Row row in this)
            {
                bool match = primaryKey.Keys.All(key => row.ContainsKey(key) && primaryKey[key].IsMatch(row[key]));
                if (match)
                    output.Add(row);
            }

            return output;
        }
    }

    /// <summary>
    /// Quick get Column by name.
    /// </summary>
    /// <param name="column"></param>
    /// <returns></returns>
    public List<string> this[string column] => GetColumn(column);

    public bool ContainsNulls(string column) =>
        GetColumn(column).Any(val => val.ToLowerInvariant().Equals("null"));


    /// <summary>
    /// Shortcut for GetRow.
    /// </summary>
    /// <param name="column"></param>
    /// <param name="value"></param>
    /// <returns></returns>
    public Row this[string column, string value] => this.GetRow(column, value);

    /// <summary>
    /// Initialize a blank CSV.
    /// </summary>
    /// <param name="heading"></param>
    public CSV(string heading = "")
    {
        Heading = heading;
        _data = [];
        _allKeys = [];
    }

    /// <summary>
    /// Initialize a CSV from a List of Dictionaries.
    /// </summary>
    public CSV(IEnumerable<Row> data) : this()
    {
        _data = data.ToList();
    }

    public CSV() : this(string.Empty) { }


    /// <summary>
    /// Open a CSV from a stream.
    /// </summary>
    /// <param name="inputStream"></param>
    /// <param name="delimeter"></param>
    public CSV(Stream inputStream, Delimeter delimeter = default) : this()
    {
        using var reader = new StreamReader(inputStream);
        string content = reader.ReadToEnd();

        var records = CsvParser.ParseRecords(content, delimeter);
        if (records.Count == 0)
            return;

        var headers = records[0];
        for (int i = 1; i < records.Count; i++)
        {
            _data.Add(Row.FromValues(records[i], headers));
        }
    }

    /// <summary>
    /// Add a row to this CSV.
    /// Resets the AllKeys field.
    /// </summary>
    /// <param name="row"></param>
    public void Add(Row row)
    {
        _data.Add(row);
        _allKeys = [];
    }


    /// <summary>
    /// Check to see if a row is in this CSV.
    /// </summary>
    /// <param name="row"></param>
    /// <returns></returns>
    public bool Contains(Row row) =>
        _data.Any(candidate =>
            row.Keys.All(key => candidate.ContainsKey(key) && candidate[key].Equals(row[key])));

    /// <summary>
    /// Get a CSV containing all the entries of this CSV which do not correspond to entries in the Other CSV.
    /// </summary>
    /// <param name="other"></param>
    /// <returns></returns>
    public CSV NotIn(CSV other)
    {
        CSV newCsv = new CSV();

        List<string> commonKeys = AllKeys.Intersect(other.AllKeys).ToList();

        foreach (Row row in _data)
        {
            Row strippedRow = new Row();
            foreach (string key in commonKeys)
            {
                strippedRow.Add(key, row[key]);
            }

            if (!other.Contains(strippedRow))
            {
                newCsv.Add(row);
            }
        }

        return newCsv;
    }

    /// <summary>
    /// Remove a row from this CSV.
    /// </summary>
    /// <param name="row"></param>
    public void Remove(Row row)
    {
        bool Matches(Row candidate) =>
            row.Keys.All(key => candidate.ContainsKey(key) && candidate[key].Equals(row[key]));

        _data.RemoveAll(Matches);
        _allKeys = [];
    }

    private List<string> _allKeys { get; set; }

    /// <summary>
    /// Get the list of all keys in this CSV.
    /// Not every row is guaranteed to have a value for every key.
    /// </summary>
    public List<string> AllKeys
    {
        get
        {
            if (_allKeys == null || _allKeys.Count == 0)
            {
                _allKeys = _data
                    .SelectMany(row => row.Keys)
                    .Distinct()
                    .ToList();
            }
            return _allKeys;
        }
    }


    /// <summary>
    /// How many Columns are in this CSV?
    /// </summary>
    public int ColCount => AllKeys.Count;

    /// <summary>
    /// How many rows are in this CSV?
    /// </summary>
    public int RowCount => _data.Count;

    /// <summary>
    /// Save the CSV to a file.
    /// This method will delete an existing file with this name.
    /// </summary>
    /// <param name="fileName"></param>
    /// <param name="delimeter"></param>
    public void Save(string fileName, Delimeter delimeter = default)
    {
        if (File.Exists(fileName)) File.Delete(fileName);
        using(FileStream fs = new FileStream(fileName, FileMode.OpenOrCreate))
            this.Save(fs, delimeter);
    }

    private static bool ValueNeedsQuoting(string value) => value is null || value.Contains("\n") || value.Contains(",") || value.Contains("\"");
    
    /// <summary>
    /// Save the CSV to a stream.
    /// </summary>
    /// <param name="output"></param>
    /// <param name="delimeter"></param>
    /// <param name="leaveStreamOpen">leave the base stream open when done?</param>
    public void Save(Stream output, Delimeter delimeter = default, bool leaveStreamOpen = false)
    {
        using (StreamWriter writer = new StreamWriter(output, Encoding.UTF8, leaveOpen: leaveStreamOpen))
        {
            writer.AutoFlush = true;

            var allKeys = AllKeys;
            if (allKeys.Count <= 0)
            {
                return;
            }

            string QuoteIfNeeded(string value) => ValueNeedsQuoting(value) ? $"\"{value}\"" : value;

            writer.Write(QuoteIfNeeded(allKeys[0]));
            for (int i = 1; i < allKeys.Count; i++)
            {
                writer.Write("{0}{1}", (char)delimeter, QuoteIfNeeded(allKeys[i]));
            }

            writer.WriteLine();

            foreach (Row row in _data)
            {
                if (row.ContainsKey(allKeys[0]))
                    writer.Write(QuoteIfNeeded(row[allKeys[0]]));
                for (int i = 1; i < allKeys.Count; i++)
                {
                    writer.Write((char)delimeter);
                    if (row.ContainsKey(allKeys[i]))
                    {
                        writer.Write(QuoteIfNeeded(row[allKeys[i]]));
                    }
                }

                writer.WriteLine();
            }
        }
    }

    /// <summary>
    /// Bulk add data from another CSV object.
    /// </summary>
    /// <param name="other"></param>
    public void Add(CSV other)
    {
        foreach (Row row in other._data)
        {
            this.Add(row);
        }
    }

    /// <summary>
    /// Get all of the data in the requested column of the table.
    /// if an invalid header is given, throws an ArgumentOutOfRangeException.
    /// </summary>
    /// <param name="header">Column Header from this table.</param>
    /// <returns></returns>
    public List<string> GetColumn(string header)
    {
        if (!AllKeys.Contains(header))
        {
            var quotedHeader = $"\"{header}\"";
            if(!AllKeys.Contains(quotedHeader))
                throw new ArgumentOutOfRangeException("Invalid Header Name");
            header = quotedHeader;
        }
        return _data
            .Select(row => row.ContainsKey(header) ? row[header] : "")
            .ToList();
    }

    /// <summary>
    /// Get the first row matching the given headr, key pair.
    /// if no row under the given header contains the given key, 
    /// throws an ArgumentOutOfRangeException.
    /// 
    /// </summary>
    /// <param name="header"></param>
    /// <param name="key"></param>
    /// <returns></returns>
    public Row GetRow(string header, string key)
    {
        return _data.FirstOrDefault(row => row.ContainsKey(header) && row[header].Equals(key))
            ?? throw new ArgumentOutOfRangeException($"{key} was not found under the {header} header.");
    }

}
