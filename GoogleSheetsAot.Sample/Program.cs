using GoogleSheetsAot.OAuth2;
using GoogleSheetsAot.Sheets;
using GoogleSheetsAot.Sheets.Models;

const string serviceAccountJson = "service-account.json";
const string spreadsheetId      = "YOUR_SPREADSHEET_ID";

var http          = new HttpClient();
var auth          = await ServiceAccountClient.FromFileAsync(serviceAccountJson, http);
var sheets        = new SheetsClient(auth, http);
var spreadsheet   = new SpreadsheetClient(auth, http);

Console.WriteLine("=== Google Sheets AOT — Full Demo ===\n");

// ────────────────────────────────────────────────────────────────────────────
// 1. Lấy thông tin spreadsheet
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("[1] GetInfo");
var info = await spreadsheet.GetInfoAsync(spreadsheetId);
Console.WriteLine($"    Title : {info.Properties?.Title}");
Console.WriteLine($"    Sheets: {string.Join(", ", info.Sheets?.Select(s => $"{s.Properties?.Title}(id={s.Properties?.SheetId})") ?? [])}");

// SheetId của tab đầu tiên (cần cho các thao tác batchUpdate)
var firstSheetId = info.Sheets?[0].Properties?.SheetId ?? 0;

// ────────────────────────────────────────────────────────────────────────────
// 2. Tạo spreadsheet mới
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[2] Create new spreadsheet");
var newSheet = await spreadsheet.CreateAsync("AOT Demo Sheet");
Console.WriteLine($"    Created: {newSheet.SpreadsheetId}");
Console.WriteLine($"    URL    : {newSheet.SpreadsheetUrl}");

// ────────────────────────────────────────────────────────────────────────────
// 3. Thêm / đổi tên / duplicate / xóa sheet tab
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[3] Sheet tab management");

var newTab = await spreadsheet.AddSheetAsync(spreadsheetId, "Data 2025");
Console.WriteLine($"    Added tab: '{newTab.Title}' (sheetId={newTab.SheetId})");

await spreadsheet.RenameSheetAsync(spreadsheetId, newTab.SheetId, "Sales 2025");
Console.WriteLine("    Renamed → 'Sales 2025'");

var dupTab = await spreadsheet.DuplicateSheetAsync(spreadsheetId, firstSheetId, "Sheet1 Copy");
Console.WriteLine($"    Duplicated: '{dupTab.Title}' (sheetId={dupTab.SheetId})");

await spreadsheet.DeleteSheetAsync(spreadsheetId, dupTab.SheetId);
Console.WriteLine("    Deleted duplicated tab");

// ────────────────────────────────────────────────────────────────────────────
// 4. Ghi dữ liệu mẫu
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[4] Write sample data");
await sheets.WriteAsync(spreadsheetId, "Sheet1!A1:D6",
[
    ["Name",  "Department", "Score", "Grade"],
    ["Alice", "Engineering", "95",   "A"],
    ["Bob",   "Marketing",   "82",   "B"],
    ["Carol", "Engineering", "77",   "C"],
    ["Dave",  "Marketing",   "91",   "A"],
    ["Eve",   "Engineering", "68",   "D"],
]);
Console.WriteLine("    Written 6 rows");

// ────────────────────────────────────────────────────────────────────────────
// 5. Đọc lại
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[5] Read Sheet1!A1:D6");
var rows = await sheets.ReadAsync(spreadsheetId, "Sheet1!A1:D6");
foreach (var row in rows)
    Console.WriteLine("    " + string.Join(" | ", row));

// ────────────────────────────────────────────────────────────────────────────
// 6. Append thêm hàng
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[6] Append");
await sheets.AppendAsync(spreadsheetId, "Sheet1!A:D",
[
    ["Frank", "HR", "88", "B"],
]);
Console.WriteLine("    Appended 1 row");

// ────────────────────────────────────────────────────────────────────────────
// 7. Batch read
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[7] Batch read");
var batchData = await sheets.ReadBatchAsync(spreadsheetId,
    ["Sheet1!A1:D1", "Sheet1!B2:D7"]);
foreach (var (range, data) in batchData)
{
    Console.WriteLine($"    {range}:");
    foreach (var row in data)
        Console.WriteLine("      " + string.Join(" | ", row));
}

// ────────────────────────────────────────────────────────────────────────────
// 8. Xóa nhiều range cùng lúc (batchClear)
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[8] Batch clear Sheet1!F1:G5");
var cleared = await sheets.ClearBatchAsync(spreadsheetId, ["Sheet1!F1:G5"]);
Console.WriteLine($"    Cleared: {string.Join(", ", cleared.ClearedRanges ?? [])}");

// ────────────────────────────────────────────────────────────────────────────
// 9. Insert / Delete rows & columns
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[9] Insert 2 rows at index 1 (row 2)");
await spreadsheet.InsertRowsAsync(spreadsheetId, firstSheetId, startIndex: 1, count: 2);

Console.WriteLine("    Delete the 2 rows just inserted");
await spreadsheet.DeleteRowsAsync(spreadsheetId, firstSheetId, startIndex: 1, endIndex: 3);

Console.WriteLine("    Insert 1 column at index 4 (column E)");
await spreadsheet.InsertColumnsAsync(spreadsheetId, firstSheetId, startIndex: 4, count: 1);

Console.WriteLine("    Delete that column");
await spreadsheet.DeleteColumnsAsync(spreadsheetId, firstSheetId, startIndex: 4, endIndex: 5);

// ────────────────────────────────────────────────────────────────────────────
// 10. Auto resize + set column width
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[10] Auto resize columns A-D");
await spreadsheet.AutoResizeColumnsAsync(spreadsheetId, firstSheetId, 0, 4);

Console.WriteLine("    Set column A width = 200px");
await spreadsheet.SetColumnWidthAsync(spreadsheetId, firstSheetId, 0, 1, 200);

Console.WriteLine("    Set row 1 height = 40px");
await spreadsheet.SetRowHeightAsync(spreadsheetId, firstSheetId, 0, 1, 40);

// ────────────────────────────────────────────────────────────────────────────
// 11. Freeze hàng đầu
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[11] Freeze row 1");
await spreadsheet.FreezeAsync(spreadsheetId, firstSheetId, frozenRows: 1);

// ────────────────────────────────────────────────────────────────────────────
// 12. Merge cells
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[12] Merge E1:F1, then unmerge");
await sheets.WriteAsync(spreadsheetId, "Sheet1!E1:F1", [["Merged Header", ""]]);
await spreadsheet.MergeCellsAsync(spreadsheetId, firstSheetId, 0, 1, 4, 6);
Console.WriteLine("    Merged E1:F1");

await spreadsheet.UnmergeCellsAsync(spreadsheetId, firstSheetId, 0, 1, 4, 6);
Console.WriteLine("    Unmerged");

// ────────────────────────────────────────────────────────────────────────────
// 13. Format cells — header row: in đậm, nền xanh nhạt, căn giữa
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[13] Format header row (bold, light blue bg, center)");
await spreadsheet.FormatCellsAsync(
    spreadsheetId,
    sheetId  : firstSheetId,
    startRow : 0, endRow : 1,
    startCol : 0, endCol : 4,
    format   : new UserEnteredFormat
    {
        BackgroundColor     = SheetsColor.LightBlue,
        HorizontalAlignment = "CENTER",
        TextFormat          = new TextFormat { Bold = true, FontSize = 11 },
    });

// ────────────────────────────────────────────────────────────────────────────
// 14. Sort theo cột Score (index 2) giảm dần, bỏ qua hàng header
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[14] Sort by Score descending (skip header)");
await spreadsheet.SortRangeAsync(
    spreadsheetId,
    sheetId  : firstSheetId,
    startRow : 1, endRow : 10,
    startCol : 0, endCol : 4,
    sortSpecs: [new SortSpec { DimensionIndex = 2, SortOrder = "DESCENDING" }]);

// ────────────────────────────────────────────────────────────────────────────
// 15. Batch write nhiều range
// ────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n[15] Batch write timestamp to E1");
await sheets.WriteBatchAsync(spreadsheetId,
[
    new UpdateValuesRequest
    {
        Range  = "Sheet1!E1",
        Values = [[$"Updated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}"]],
    },
]);

// ────────────────────────────────────────────────────────────────────────────
// 16. Copy sheet tab sang spreadsheet mới (nếu có 2 spreadsheet)
// ────────────────────────────────────────────────────────────────────────────
// Console.WriteLine("\n[16] Copy Sheet1 to new spreadsheet");
// var copied = await spreadsheet.CopySheetToAsync(
//     spreadsheetId, firstSheetId, newSheet.SpreadsheetId!);
// Console.WriteLine($"    Copied as '{copied.Title}' in {newSheet.SpreadsheetId}");

Console.WriteLine("\nAll done.");
