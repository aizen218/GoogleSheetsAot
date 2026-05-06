using System.Text.Json.Serialization;

namespace GoogleSheetsAot.Sheets.Models;

// ── Shared primitives ─────────────────────────────────────────────────────────

public sealed class GridRange
{
    [JsonPropertyName("sheetId")]
    public int SheetId { get; init; }

    [JsonPropertyName("startRowIndex")]
    public int? StartRowIndex { get; init; }

    [JsonPropertyName("endRowIndex")]
    public int? EndRowIndex { get; init; }

    [JsonPropertyName("startColumnIndex")]
    public int? StartColumnIndex { get; init; }

    [JsonPropertyName("endColumnIndex")]
    public int? EndColumnIndex { get; init; }
}

public sealed class DimensionRange
{
    [JsonPropertyName("sheetId")]
    public int SheetId { get; init; }

    /// <summary>"ROWS" hoặc "COLUMNS"</summary>
    [JsonPropertyName("dimension")]
    public string Dimension { get; init; } = "ROWS";

    [JsonPropertyName("startIndex")]
    public int StartIndex { get; init; }

    [JsonPropertyName("endIndex")]
    public int EndIndex { get; init; }
}

// ── Formatting types ──────────────────────────────────────────────────────────

/// <summary>Màu RGBA, mỗi giá trị từ 0.0 đến 1.0</summary>
public sealed class SheetsColor
{
    [JsonPropertyName("red")]
    public float Red { get; init; }

    [JsonPropertyName("green")]
    public float Green { get; init; }

    [JsonPropertyName("blue")]
    public float Blue { get; init; }

    [JsonPropertyName("alpha")]
    public float? Alpha { get; init; }

    public static SheetsColor FromRgb(float r, float g, float b) =>
        new() { Red = r, Green = g, Blue = b };

    // Màu hay dùng
    public static SheetsColor White      => FromRgb(1f, 1f, 1f);
    public static SheetsColor Black      => FromRgb(0f, 0f, 0f);
    public static SheetsColor LightGray  => FromRgb(0.9f, 0.9f, 0.9f);
    public static SheetsColor LightBlue  => FromRgb(0.68f, 0.85f, 0.9f);
    public static SheetsColor LightGreen => FromRgb(0.85f, 0.92f, 0.83f);
    public static SheetsColor LightRed   => FromRgb(0.96f, 0.80f, 0.80f);
    public static SheetsColor Yellow     => FromRgb(1f, 1f, 0f);
}

public sealed class TextFormat
{
    [JsonPropertyName("bold")]
    public bool? Bold { get; init; }

    [JsonPropertyName("italic")]
    public bool? Italic { get; init; }

    [JsonPropertyName("underline")]
    public bool? Underline { get; init; }

    [JsonPropertyName("strikethrough")]
    public bool? Strikethrough { get; init; }

    [JsonPropertyName("fontSize")]
    public int? FontSize { get; init; }

    [JsonPropertyName("fontFamily")]
    public string? FontFamily { get; init; }

    [JsonPropertyName("foregroundColor")]
    public SheetsColor? ForegroundColor { get; init; }
}

/// <summary>
/// Type: TEXT | NUMBER | CURRENCY | PERCENT | DATE | TIME | DATE_TIME | SCIENTIFIC
/// Pattern: e.g. "#,##0.00", "dd/MM/yyyy"
/// </summary>
public sealed class NumberFormat
{
    [JsonPropertyName("type")]
    public string Type { get; init; } = "TEXT";

    [JsonPropertyName("pattern")]
    public string? Pattern { get; init; }
}

public sealed class UserEnteredFormat
{
    [JsonPropertyName("backgroundColor")]
    public SheetsColor? BackgroundColor { get; init; }

    [JsonPropertyName("textFormat")]
    public TextFormat? TextFormat { get; init; }

    /// <summary>LEFT | CENTER | RIGHT</summary>
    [JsonPropertyName("horizontalAlignment")]
    public string? HorizontalAlignment { get; init; }

    /// <summary>TOP | MIDDLE | BOTTOM</summary>
    [JsonPropertyName("verticalAlignment")]
    public string? VerticalAlignment { get; init; }

    /// <summary>OVERFLOW_CELL | LEGACY_WRAP | CLIP | WRAP</summary>
    [JsonPropertyName("wrapStrategy")]
    public string? WrapStrategy { get; init; }

    [JsonPropertyName("numberFormat")]
    public NumberFormat? NumberFormat { get; init; }
}

public sealed class CellData
{
    [JsonPropertyName("userEnteredFormat")]
    public UserEnteredFormat? UserEnteredFormat { get; init; }
}

public sealed class DimensionProperties
{
    [JsonPropertyName("pixelSize")]
    public int? PixelSize { get; init; }

    [JsonPropertyName("hiddenByUser")]
    public bool? HiddenByUser { get; init; }
}

// ── Sort ──────────────────────────────────────────────────────────────────────

public sealed class SortSpec
{
    /// <summary>0-based column index</summary>
    [JsonPropertyName("dimensionIndex")]
    public int DimensionIndex { get; init; }

    /// <summary>ASCENDING | DESCENDING</summary>
    [JsonPropertyName("sortOrder")]
    public string SortOrder { get; init; } = "ASCENDING";
}

// ── Individual batchUpdate request types ─────────────────────────────────────

public sealed class AddSheetRequestBody
{
    [JsonPropertyName("properties")]
    public required SheetProperties Properties { get; init; }
}

public sealed class DeleteSheetRequestBody
{
    [JsonPropertyName("sheetId")]
    public int SheetId { get; init; }
}

public sealed class UpdateSheetPropertiesRequestBody
{
    [JsonPropertyName("properties")]
    public required SheetProperties Properties { get; init; }

    [JsonPropertyName("fields")]
    public string Fields { get; init; } = "*";
}

public sealed class DuplicateSheetRequestBody
{
    [JsonPropertyName("sourceSheetId")]
    public int SourceSheetId { get; init; }

    [JsonPropertyName("insertSheetIndex")]
    public int? InsertSheetIndex { get; init; }

    [JsonPropertyName("newSheetName")]
    public string? NewSheetName { get; init; }
}

public sealed class InsertDimensionRequestBody
{
    [JsonPropertyName("range")]
    public required DimensionRange Range { get; init; }

    [JsonPropertyName("inheritFromBefore")]
    public bool InheritFromBefore { get; init; }
}

public sealed class DeleteDimensionRequestBody
{
    [JsonPropertyName("range")]
    public required DimensionRange Range { get; init; }
}

public sealed class AutoResizeDimensionsRequestBody
{
    [JsonPropertyName("dimensions")]
    public required DimensionRange Dimensions { get; init; }
}

public sealed class UpdateDimensionPropertiesRequestBody
{
    [JsonPropertyName("range")]
    public required DimensionRange Range { get; init; }

    [JsonPropertyName("properties")]
    public required DimensionProperties Properties { get; init; }

    [JsonPropertyName("fields")]
    public string Fields { get; init; } = "pixelSize";
}

public sealed class MergeCellsRequestBody
{
    [JsonPropertyName("range")]
    public required GridRange Range { get; init; }

    /// <summary>MERGE_ALL | MERGE_COLUMNS | MERGE_ROWS</summary>
    [JsonPropertyName("mergeType")]
    public string MergeType { get; init; } = "MERGE_ALL";
}

public sealed class UnmergeCellsRequestBody
{
    [JsonPropertyName("range")]
    public required GridRange Range { get; init; }
}

public sealed class RepeatCellRequestBody
{
    [JsonPropertyName("range")]
    public required GridRange Range { get; init; }

    [JsonPropertyName("cell")]
    public required CellData Cell { get; init; }

    [JsonPropertyName("fields")]
    public string Fields { get; init; } = "userEnteredFormat";
}

public sealed class SortRangeRequestBody
{
    [JsonPropertyName("range")]
    public required GridRange Range { get; init; }

    [JsonPropertyName("sortSpecs")]
    public required List<SortSpec> SortSpecs { get; init; }
}

public sealed class UpdateSpreadsheetPropertiesRequestBody
{
    [JsonPropertyName("properties")]
    public required SpreadsheetProperties Properties { get; init; }

    [JsonPropertyName("fields")]
    public string Fields { get; init; } = "title";
}

// ── Union request wrapper ─────────────────────────────────────────────────────

/// <summary>
/// Mỗi object trong mảng "requests" chứa đúng một field.
/// STJ với WhenWritingNull sẽ tự bỏ qua các field null.
/// </summary>
public sealed class SpreadsheetRequest
{
    [JsonPropertyName("addSheet")]
    public AddSheetRequestBody? AddSheet { get; init; }

    [JsonPropertyName("deleteSheet")]
    public DeleteSheetRequestBody? DeleteSheet { get; init; }

    [JsonPropertyName("updateSheetProperties")]
    public UpdateSheetPropertiesRequestBody? UpdateSheetProperties { get; init; }

    [JsonPropertyName("duplicateSheet")]
    public DuplicateSheetRequestBody? DuplicateSheet { get; init; }

    [JsonPropertyName("insertDimension")]
    public InsertDimensionRequestBody? InsertDimension { get; init; }

    [JsonPropertyName("deleteDimension")]
    public DeleteDimensionRequestBody? DeleteDimension { get; init; }

    [JsonPropertyName("autoResizeDimensions")]
    public AutoResizeDimensionsRequestBody? AutoResizeDimensions { get; init; }

    [JsonPropertyName("updateDimensionProperties")]
    public UpdateDimensionPropertiesRequestBody? UpdateDimensionProperties { get; init; }

    [JsonPropertyName("mergeCells")]
    public MergeCellsRequestBody? MergeCells { get; init; }

    [JsonPropertyName("unmergeCells")]
    public UnmergeCellsRequestBody? UnmergeCells { get; init; }

    [JsonPropertyName("repeatCell")]
    public RepeatCellRequestBody? RepeatCell { get; init; }

    [JsonPropertyName("sortRange")]
    public SortRangeRequestBody? SortRange { get; init; }

    [JsonPropertyName("updateSpreadsheetProperties")]
    public UpdateSpreadsheetPropertiesRequestBody? UpdateSpreadsheetProperties { get; init; }
}

// ── batchUpdate envelope ──────────────────────────────────────────────────────

public sealed class BatchUpdateSpreadsheetRequest
{
    [JsonPropertyName("requests")]
    public required List<SpreadsheetRequest> Requests { get; init; }

    [JsonPropertyName("includeSpreadsheetInResponse")]
    public bool IncludeSpreadsheetInResponse { get; init; }
}

public sealed class SpreadsheetReply
{
    [JsonPropertyName("addSheet")]
    public AddSheetReply? AddSheet { get; init; }

    [JsonPropertyName("duplicateSheet")]
    public DuplicateSheetReply? DuplicateSheet { get; init; }
}

public sealed class AddSheetReply
{
    [JsonPropertyName("properties")]
    public SheetProperties? Properties { get; init; }
}

public sealed class DuplicateSheetReply
{
    [JsonPropertyName("properties")]
    public SheetProperties? Properties { get; init; }
}

public sealed class BatchUpdateSpreadsheetResponse
{
    [JsonPropertyName("spreadsheetId")]
    public string? SpreadsheetId { get; init; }

    [JsonPropertyName("replies")]
    public List<SpreadsheetReply>? Replies { get; init; }
}

// ── batchClear (values namespace) ────────────────────────────────────────────

public sealed class BatchClearRequest
{
    [JsonPropertyName("ranges")]
    public required List<string> Ranges { get; init; }
}

public sealed class BatchClearResponse
{
    [JsonPropertyName("spreadsheetId")]
    public string? SpreadsheetId { get; init; }

    [JsonPropertyName("clearedRanges")]
    public List<string>? ClearedRanges { get; init; }
}
