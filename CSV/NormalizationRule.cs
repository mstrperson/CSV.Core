using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Csv;

public interface INormalizationRule
{
    void Normalize(ref List<Row> data, List<string> columns);
}

public interface IRowNormalizationRule
{
    Row Normalize(Row row, IReadOnlyList<string> columns);
}

public class SerialNumberNormalizationRule : INormalizationRule, IRowNormalizationRule
{
    public bool Capitalize { get; set; }

    /// <summary>
    /// Normalize the specified columns of the given data.
    /// Standardizes data as all caps or all lowercase depending on the status of the Capitalize property.
    /// </summary>
    /// <param name="data">Data.</param>
    /// <param name="columns">Columns.</param>
    public void Normalize(ref List<Row> data, List<string> columns)
    {
        foreach(Row row in data)
        {
            Normalize(row, columns);
        }
    }

    public Row Normalize(Row row, IReadOnlyList<string> columns)
    {
        foreach (string column in columns)
        {
            row[column] = Capitalize ? row[column].ToUpperInvariant() : row[column].ToLowerInvariant();
        }

        return row;
    }
}

/// <summary>
/// MAC Address normalization rule.
/// </summary>
public class MACAddressNormalizationRule : INormalizationRule, IRowNormalizationRule
{
    /// <summary>
    /// Gets or sets a value indicating whether this <see cref="T:Csv.MACAddressNormalizationRule"/>
    /// is all caps.
    /// </summary>
    /// <value><c>true</c> if capitalize; otherwise, <c>false</c>.</value>
    public bool Capitalize { get; set; }

    public struct MacSeparator
    {
        public static MacSeparator None = new MacSeparator("");
        public static MacSeparator Colon = new MacSeparator(":");
        public static MacSeparator Dash = new MacSeparator("-");

        private readonly string _value;

        private MacSeparator(string value) => _value = value;

        public override string ToString() => _value;
        public static implicit operator string(MacSeparator delimeter) => delimeter._value;
    }

    /// <summary>
    /// Gets or sets the standard separator.
    /// </summary>
    /// <value>The separator.</value>
    public MacSeparator Separator { get; set; }

    /// <summary>
    /// Normalize the MAC Addresses in the specified columns of data according to the configured standards.
    /// </summary>
    /// <param name="data">Data.</param>
    /// <param name="columns">Columns.</param>
    public void Normalize(ref List<Row> data, List<string> columns)
    {
        foreach(Row row in data)
        {
            Normalize(row, columns);
        }
    }

    public Row Normalize(Row row, IReadOnlyList<string> columns)
    {
        Regex macaddress = MatchPattern;
        foreach (string column in columns)
        {
            string value = row[column];
            if (macaddress.IsMatch(value))
                continue;

            string normalized = NormalizeValue(value);
            if (normalized.Length == 0)
                continue;

            row[column] = normalized;
        }

        return row;
    }

    private string NormalizeValue(string value)
    {
        string stripped = "";
        Regex digit = new Regex("[0-9a-fA-F]");

        foreach (char ch in value)
        {
            if (digit.IsMatch("" + ch))
            {
                stripped += ch;
            }
        }

        stripped = Capitalize ? stripped.ToUpperInvariant() : stripped.ToLowerInvariant();

        if (stripped.Length != 12)
            return "";

        if (Separator == MacSeparator.None)
            return stripped;

        string formatted = "";
        for (int i = 0; i < 12; i += 2)
        {
            formatted += stripped[i];
            formatted += stripped[i + 1];
            if (i < 9) formatted += $"{Separator}";
        }

        return formatted;
    }

    public string ApplyNormalization(string mac)
    {
        if (IsValid(mac))
            return mac;

        string stripped = "";
        Regex digit = new Regex("[0-9a-fA-F]", RegexOptions.Compiled);

        foreach (char ch in mac)
        {
            if (digit.IsMatch("" + ch))
            {
                stripped += ch;
            }
        }

        stripped = Capitalize ? stripped.ToUpperInvariant() : stripped.ToLowerInvariant();

        if (Separator == MacSeparator.None) 
            return stripped;

        string formatted = "";
        for (int i = 0; i < 12; i += 2)
        {
            formatted += stripped[i];
            formatted += stripped[i + 1];
            if (i < 9) formatted += $"{Separator}";
        }

        return formatted;
    }

    public bool IsValid(string mac) => MatchPattern.IsMatch(mac);
    

    /// <summary>
    /// Gets the match pattern corresponding to a mac address with the 
    /// configured standard for this instance.
    /// </summary>
    /// <value>Regex pattern.</value>
    protected Regex MatchPattern
    {
        get
        {
            string letter = Capitalize ? "A-F" : "a-f";
            if(Separator == MacSeparator.None)
            {
                return new("^[0-9" + letter + "]{12}$", RegexOptions.Compiled);
            }

            return new("^([0-9" + letter + "]{2}" + $"{Separator}" + "){5}[" + letter + "0-9]{2}$", RegexOptions.Compiled);
        }
    }
}

public abstract record CsvNormalizationRule
{
    public sealed record SerialNumber(bool Capitalize) : CsvNormalizationRule;
    public sealed record MacAddress(bool Capitalize, MACAddressNormalizationRule.MacSeparator Separator) : CsvNormalizationRule;
}

public static class CsvNormalizationRuleExtensions
{
    public static IRowNormalizationRule ToRowRule(this CsvNormalizationRule rule) =>
        rule switch
        {
            CsvNormalizationRule.SerialNumber serial => new SerialNumberNormalizationRule
            {
                Capitalize = serial.Capitalize
            },
            CsvNormalizationRule.MacAddress mac => new MACAddressNormalizationRule
            {
                Capitalize = mac.Capitalize,
                Separator = mac.Separator
            },
            _ => throw new ArgumentOutOfRangeException(nameof(rule))
        };
}

