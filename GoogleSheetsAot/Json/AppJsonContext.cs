using System.Text.Json;
using System.Text.Json.Serialization;
using GoogleSheetsAot.OAuth2;
using GoogleSheetsAot.Sheets.Models;

namespace GoogleSheetsAot.Json;

[JsonSerializable(typeof(OAuthToken))]
[JsonSerializable(typeof(OAuthError))]
[JsonSerializable(typeof(ServiceAccountCredential))]
// Values API
[JsonSerializable(typeof(ValueRange))]
[JsonSerializable(typeof(BatchGetResponse))]
[JsonSerializable(typeof(UpdateValuesRequest))]
[JsonSerializable(typeof(UpdateValuesResponse))]
[JsonSerializable(typeof(BatchUpdateValuesRequest))]
[JsonSerializable(typeof(BatchUpdateValuesResponse))]
[JsonSerializable(typeof(BatchClearRequest))]
[JsonSerializable(typeof(BatchClearResponse))]
// Spreadsheet info & create
[JsonSerializable(typeof(SpreadsheetInfo))]
[JsonSerializable(typeof(SpreadsheetProperties))]
[JsonSerializable(typeof(SheetInfo))]
[JsonSerializable(typeof(SheetProperties))]
[JsonSerializable(typeof(GridProperties))]
[JsonSerializable(typeof(CreateSpreadsheetRequest))]
[JsonSerializable(typeof(CopySheetToRequest))]
// BatchUpdate models
[JsonSerializable(typeof(GridRange))]
[JsonSerializable(typeof(DimensionRange))]
[JsonSerializable(typeof(SheetsColor))]
[JsonSerializable(typeof(TextFormat))]
[JsonSerializable(typeof(NumberFormat))]
[JsonSerializable(typeof(UserEnteredFormat))]
[JsonSerializable(typeof(CellData))]
[JsonSerializable(typeof(DimensionProperties))]
[JsonSerializable(typeof(SortSpec))]
[JsonSerializable(typeof(AddSheetRequestBody))]
[JsonSerializable(typeof(DeleteSheetRequestBody))]
[JsonSerializable(typeof(UpdateSheetPropertiesRequestBody))]
[JsonSerializable(typeof(DuplicateSheetRequestBody))]
[JsonSerializable(typeof(InsertDimensionRequestBody))]
[JsonSerializable(typeof(DeleteDimensionRequestBody))]
[JsonSerializable(typeof(AutoResizeDimensionsRequestBody))]
[JsonSerializable(typeof(UpdateDimensionPropertiesRequestBody))]
[JsonSerializable(typeof(MergeCellsRequestBody))]
[JsonSerializable(typeof(UnmergeCellsRequestBody))]
[JsonSerializable(typeof(RepeatCellRequestBody))]
[JsonSerializable(typeof(SortRangeRequestBody))]
[JsonSerializable(typeof(UpdateSpreadsheetPropertiesRequestBody))]
[JsonSerializable(typeof(SpreadsheetRequest))]
[JsonSerializable(typeof(SpreadsheetReply))]
[JsonSerializable(typeof(AddSheetReply))]
[JsonSerializable(typeof(DuplicateSheetReply))]
[JsonSerializable(typeof(BatchUpdateSpreadsheetRequest))]
[JsonSerializable(typeof(BatchUpdateSpreadsheetResponse))]
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = false,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
internal sealed partial class AppJsonContext : JsonSerializerContext;
