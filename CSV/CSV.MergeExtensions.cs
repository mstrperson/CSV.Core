namespace Csv;

public static class CsvMergeExtensions
{
    extension(CSV csv)
    {
        public Row Find(Row primaryKey, IReadOnlyList<string> uniqueFields)
        {
            if (uniqueFields.Any(pk => !primaryKey.ContainsKey(pk)))
                throw new InvalidDataException("Provided primaryKey does not contain a required field.");

            return csv._data.FirstOrDefault(row => uniqueFields.All(pk => row.ContainsKey(pk) && row[pk].Equals(primaryKey[pk])))
                ?? throw new KeyNotFoundException("No row corresponds to the given primary key.");
        }

        public void RemoveByPrimaryKey(Row primaryKey, IReadOnlyList<string> uniqueFields)
        {
            try
            {
                csv._data.Remove(csv.Find(primaryKey, uniqueFields));
            }
            catch (KeyNotFoundException)
            {

            }
            catch (InvalidDataException)
            {

            }
        }

        public CSV FlattenRows(IReadOnlyList<string> uniqueFields, IConflictRule? conflictRule = null)
        {
            List<Row> output = [];

            for (int i = 0; i < csv._data.Count; i++)
            {
                bool merged = false;
                for (int j = 0; j < output.Count; j++)
                {
                    if (CompareUniqueFields(csv._data[i], output[j], uniqueFields))
                    {
                        output[j] = MergeRows(output[j], csv._data[i], uniqueFields, conflictRule);
                        merged = true;
                    }
                }

                if (!merged)
                    output.Add(csv._data[i]);
            }

            return new CSV(output);
        }

        public void Merge(CSV other, IReadOnlyList<string> uniqueFields, IConflictRule? conflictRule = null)
        {
            foreach (Row rowA in csv._data)
            {
                foreach (Row rowB in other._data)
                {
                    if (CompareUniqueFields(rowA, rowB, uniqueFields))
                    {
                        foreach (string column in rowB.Keys)
                        {
                            if (!rowA.ContainsKey(column))
                            {
                                rowA.Add(column, rowB[column]);
                            }
                            else if (string.IsNullOrWhiteSpace(rowA[column]))
                            {
                                rowA[column] = rowB[column];
                            }
                            else if (!string.IsNullOrWhiteSpace(rowB[column]) && !rowA[column].Equals(rowB[column]))
                            {
                                rowA[column] = conflictRule?.Resolve(rowA, rowB, column) ?? "Unresolved Conflict";
                            }
                        }
                    }
                }
            }
        }

        public void GetDataColumnsFrom(CSV other, IReadOnlyList<string> uniqueFields, IReadOnlyList<string> columnsToPull)
        {
            foreach (Row sourceRow in csv._data)
            {
                Row otherRow;
                try
                {
                    otherRow = other.Find(sourceRow, uniqueFields);
                }
                catch (KeyNotFoundException)
                {
                    continue;
                }
                catch (InvalidDataException)
                {
                    continue;
                }

                foreach (string column in columnsToPull)
                {
                    if (!otherRow.ContainsKey(column))
                        continue;

                    if (sourceRow.ContainsKey(column))
                        sourceRow[column] = otherRow[column];
                    else
                        sourceRow.Add(column, otherRow[column]);
                }
            }
        }

        public CSV GetMissingRowsFrom(CSV other, IReadOnlyList<string> uniqueFields) =>
            new CSV(other._data.Where(row => !csv._data.Any(checkRow => CompareUniqueFields(checkRow, row, uniqueFields))));

        public CSV GetExtraRowsFrom(CSV other, IReadOnlyList<string> uniqueFields) =>
            new CSV(csv._data.Where(row => !other._data.Any(checkRow => CompareUniqueFields(checkRow, row, uniqueFields))));

        public CSV PullRowsMatchingPrimaryKeysWith(CSV other, IReadOnlyList<string> uniqueFields)
        {
            Row? TryFind(Row row)
            {
                try
                {
                    return csv.Find(row, uniqueFields);
                }
                catch (KeyNotFoundException)
                {
                    return null;
                }
                catch (InvalidDataException)
                {
                    return null;
                }
            }

            return new CSV(other._data.Select(TryFind).Where(row => row is not null)!);
        }
    }

    private static bool CompareUniqueFields(Row rowA, Row rowB, IReadOnlyList<string> uniqueFields) =>
        uniqueFields.All(uid =>
            rowA.ContainsKey(uid) &&
            rowB.ContainsKey(uid) &&
            rowA[uid].Equals(rowB[uid]));

    private static Row MergeRows(Row destination, Row row, IReadOnlyList<string> uniqueFields, IConflictRule? conflictRule)
    {
        var keys = destination.Keys.ToList();
        foreach (string key in keys)
        {
            if (!uniqueFields.Contains(key))
            {
                if (string.IsNullOrWhiteSpace(destination[key]))
                    destination[key] = row[key];
                if (!destination[key].Equals(row[key]) && !string.IsNullOrWhiteSpace(row[key]))
                    destination[key] = conflictRule?.Resolve(destination, row, key) ?? "Unresolved Conflict";
            }
        }

        return destination;
    }
}
