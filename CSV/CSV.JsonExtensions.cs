using System.Text.Json;
using System.Text.Json.Serialization;

namespace Csv;

public static class CsvJsonExtensions
{
    extension(CSV csv)
    {
        public string ToJsonString(JsonSerializerOptions? options = null)
        {
            var serializerOptions = options ?? DefaultOptions;
            var payload = new CsvJsonDocument(csv.Heading, csv._data);
            return JsonSerializer.Serialize(payload, serializerOptions);
        }
    }

    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        WriteIndented = true
    };

    private sealed record CsvJsonDocument(
        [property: JsonPropertyName("heading")] string Heading,
        [property: JsonPropertyName("data")] List<Row> Data);
}
