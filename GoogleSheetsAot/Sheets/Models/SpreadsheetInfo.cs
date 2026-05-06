using System.Text.Json.Serialization;

namespace GoogleSheetsAot.Sheets.Models;

public sealed class SpreadsheetInfo
{
    [JsonPropertyName("spreadsheetId")]
    public string? SpreadsheetId { get; init; }

    [JsonPropertyName("spreadsheetUrl")]
    public string? SpreadsheetUrl { get; init; }

    [JsonPropertyName("properties")]
    public SpreadsheetProperties? Properties { get; init; }

    [JsonPropertyName("sheets")]
    public List<SheetInfo>? Sheets { get; init; }
}

public sealed class SpreadsheetProperties
{
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("locale")]
    public string? Locale { get; init; }

    [JsonPropertyName("timeZone")]
    public string? TimeZone { get; init; }
}

public sealed class SheetInfo
{
    [JsonPropertyName("properties")]
    public SheetProperties? Properties { get; init; }
}

public sealed class SheetProperties
{
    [JsonPropertyName("sheetId")]
    public int SheetId { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("index")]
    public int Index { get; init; }

    [JsonPropertyName("sheetType")]
    public string? SheetType { get; init; }

    [JsonPropertyName("gridProperties")]
    public GridProperties? GridProperties { get; init; }
}

public sealed class GridProperties
{
    [JsonPropertyName("rowCount")]
    public int RowCount { get; init; }

    [JsonPropertyName("columnCount")]
    public int ColumnCount { get; init; }

    [JsonPropertyName("frozenRowCount")]
    public int FrozenRowCount { get; init; }

    [JsonPropertyName("frozenColumnCount")]
    public int FrozenColumnCount { get; init; }
}

// ── Create spreadsheet ────────────────────────────────────────────────────────

public sealed class CreateSpreadsheetRequest
{
    [JsonPropertyName("properties")]
    public required SpreadsheetProperties Properties { get; init; }

    [JsonPropertyName("sheets")]
    public List<SheetInfo>? Sheets { get; init; }
}

// ── Copy sheet to another spreadsheet ────────────────────────────────────────

public sealed class CopySheetToRequest
{
    [JsonPropertyName("destinationSpreadsheetId")]
    public required string DestinationSpreadsheetId { get; init; }
}
