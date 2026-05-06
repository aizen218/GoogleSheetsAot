using System.Text.Json.Serialization;

namespace GoogleSheetsAot.Sheets.Models;

/// <summary>
/// Represents data from a Sheets API values.get / values.batchGet response.
/// </summary>
public sealed class ValueRange
{
    [JsonPropertyName("range")]
    public string? Range { get; init; }

    [JsonPropertyName("majorDimension")]
    public string MajorDimension { get; init; } = "ROWS";

    /// <summary>Row-major 2D array. Outer = rows, inner = columns.</summary>
    [JsonPropertyName("values")]
    public List<List<string>>? Values { get; init; }
}

public sealed class BatchGetResponse
{
    [JsonPropertyName("spreadsheetId")]
    public string? SpreadsheetId { get; init; }

    [JsonPropertyName("valueRanges")]
    public List<ValueRange>? ValueRanges { get; init; }
}

/// <summary>Request body for values.update (single range write).</summary>
public sealed class UpdateValuesRequest
{
    [JsonPropertyName("range")]
    public required string Range { get; init; }

    [JsonPropertyName("majorDimension")]
    public string MajorDimension { get; init; } = "ROWS";

    [JsonPropertyName("values")]
    public required List<List<string>> Values { get; init; }
}

public sealed class UpdateValuesResponse
{
    [JsonPropertyName("spreadsheetId")]
    public string? SpreadsheetId { get; init; }

    [JsonPropertyName("updatedRange")]
    public string? UpdatedRange { get; init; }

    [JsonPropertyName("updatedRows")]
    public int UpdatedRows { get; init; }

    [JsonPropertyName("updatedColumns")]
    public int UpdatedColumns { get; init; }

    [JsonPropertyName("updatedCells")]
    public int UpdatedCells { get; init; }
}

/// <summary>Request body for values.batchUpdate (multi-range write).</summary>
public sealed class BatchUpdateValuesRequest
{
    [JsonPropertyName("valueInputOption")]
    public string ValueInputOption { get; init; } = "USER_ENTERED";

    [JsonPropertyName("data")]
    public required List<UpdateValuesRequest> Data { get; init; }
}

public sealed class BatchUpdateValuesResponse
{
    [JsonPropertyName("spreadsheetId")]
    public string? SpreadsheetId { get; init; }

    [JsonPropertyName("totalUpdatedRows")]
    public int TotalUpdatedRows { get; init; }

    [JsonPropertyName("totalUpdatedColumns")]
    public int TotalUpdatedColumns { get; init; }

    [JsonPropertyName("totalUpdatedCells")]
    public int TotalUpdatedCells { get; init; }

    [JsonPropertyName("responses")]
    public List<UpdateValuesResponse>? Responses { get; init; }
}
