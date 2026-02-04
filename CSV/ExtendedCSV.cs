using System;
using System.Collections.Generic;
using System.IO;

namespace Csv;

[Obsolete("ExtendedCSV has been deprecated. Use CSV with extension methods (e.g., csv.Merge(other, uniqueFields, conflictRule), csv.FlattenRows(...), csv.NormalizeColumns(...)). This shim will be removed in a future release.")]
public class ExtendedCSV : CSV
{
    public List<string> UniqueFields { get; set; }

    public IConflictRule? ConflictRule;

    public ExtendedCSV(Stream inputStream, List<string>? uidfields = default) : base(inputStream)
    {
        UniqueFields = uidfields ?? [];
    }

    public ExtendedCSV(CSV toExtend, List<string>? uidfields) : base(toExtend._data)
    {
        UniqueFields = uidfields ?? [];
    }

    public Row Find(Row primaryKey) =>
        CsvMergeExtensions.Find(this, primaryKey, UniqueFields);

    public new void Remove(Row primaryKey) =>
        CsvMergeExtensions.RemoveByPrimaryKey(this, primaryKey, UniqueFields);

    public CSV FlattenRows() =>
        CsvMergeExtensions.FlattenRows(this, UniqueFields, ConflictRule);

    public void Merge(CSV other) =>
        CsvMergeExtensions.Merge(this, other, UniqueFields, ConflictRule);

    public void GetDataColumnsFrom(ExtendedCSV other, List<string> columnsToPull) =>
        CsvMergeExtensions.GetDataColumnsFrom(this, other, UniqueFields, columnsToPull);

    public CSV GetMissingRowsFrom(CSV other) =>
        CsvMergeExtensions.GetMissingRowsFrom(this, other, UniqueFields);

    public CSV GetExtraRowsFrom(CSV other) =>
        CsvMergeExtensions.GetExtraRowsFrom(this, other, UniqueFields);

    public CSV PullRowsMatchingPrimaryKeysWith(CSV other) =>
        CsvMergeExtensions.PullRowsMatchingPrimaryKeysWith(this, other, UniqueFields);

    public void NormalizeColumns(INormalizationRule rule, List<string> columns) =>
        CsvNormalizationExtensions.NormalizeColumns(this, rule, columns);

    public string MySQLCreateTableCommand(string tableName) =>
        CsvSqlExtensions.MySQLCreateTableCommand(this, tableName);

    public string MySQLInsertCommand(string tableName) =>
        CsvSqlExtensions.MySQLInsertCommand(this, tableName);
}
