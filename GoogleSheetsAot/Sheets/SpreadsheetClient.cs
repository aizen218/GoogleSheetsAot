using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using GoogleSheetsAot.Json;
using GoogleSheetsAot.OAuth2;
using GoogleSheetsAot.Sheets.Models;

namespace GoogleSheetsAot.Sheets;

/// <summary>
/// Các thao tác cấu trúc của Google Sheets API v4:
/// metadata, tạo spreadsheet, quản lý sheet tabs, hàng/cột, định dạng, merge, sort…
/// AOT-friendly: HttpClient + STJ source generation.
/// </summary>
public sealed class SpreadsheetClient(ITokenProvider auth, HttpClient http)
{
    private const string Base   = "https://sheets.googleapis.com/v4/spreadsheets";
    private const string DriveBase = "https://www.googleapis.com/drive/v3";

    // ── Spreadsheet info & create ─────────────────────────────────────────────

    /// <summary>
    /// Lấy thông tin spreadsheet: title, danh sách sheet tabs, số hàng/cột, freeze, v.v.
    /// </summary>
    public async Task<SpreadsheetInfo> GetInfoAsync(
        string spreadsheetId,
        CancellationToken ct = default)
    {
        var url  = $"{Base}/{Uri.EscapeDataString(spreadsheetId)}";
        var json = await SendAsync(HttpMethod.Get, url, null, ct);
        return JsonSerializer.Deserialize(json, AppJsonContext.Default.SpreadsheetInfo)
               ?? throw new InvalidOperationException("Empty response.");
    }

    /// <summary>
    /// Tạo spreadsheet mới. Trả về SpreadsheetInfo có chứa SpreadsheetId và SpreadsheetUrl.
    /// </summary>
    public async Task<SpreadsheetInfo> CreateAsync(
        string title,
        CancellationToken ct = default)
    {
        var body = new CreateSpreadsheetRequest
        {
            Properties = new SpreadsheetProperties { Title = title },
        };
        var json     = JsonSerializer.Serialize(body, AppJsonContext.Default.CreateSpreadsheetRequest);
        var response = await SendAsync(HttpMethod.Post, Base, json, ct);
        return JsonSerializer.Deserialize(response, AppJsonContext.Default.SpreadsheetInfo)
               ?? throw new InvalidOperationException("Empty response.");
    }

    // ── Sheet tab management ──────────────────────────────────────────────────

    /// <summary>Thêm sheet tab mới. Trả về SheetProperties của tab vừa tạo.</summary>
    public async Task<SheetProperties> AddSheetAsync(
        string spreadsheetId,
        string title,
        int? index = null,
        CancellationToken ct = default)
    {
        var props = new SheetProperties { Title = title, Index = index ?? 0 };
        var reply = await BatchUpdateOneAsync(
            spreadsheetId,
            new SpreadsheetRequest { AddSheet = new AddSheetRequestBody { Properties = props } },
            ct);
        return reply.AddSheet?.Properties
               ?? throw new InvalidOperationException("No addSheet reply.");
    }

    /// <summary>Xóa sheet tab theo sheetId (số, không phải tên).</summary>
    public async Task DeleteSheetAsync(
        string spreadsheetId,
        int sheetId,
        CancellationToken ct = default)
    {
        await BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest { DeleteSheet = new DeleteSheetRequestBody { SheetId = sheetId } }],
            ct);
    }

    /// <summary>Đổi tên sheet tab.</summary>
    public async Task RenameSheetAsync(
        string spreadsheetId,
        int sheetId,
        string newTitle,
        CancellationToken ct = default)
    {
        var props = new SheetProperties { SheetId = sheetId, Title = newTitle };
        await BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                UpdateSheetProperties = new UpdateSheetPropertiesRequestBody
                {
                    Properties = props,
                    Fields     = "title",
                },
            }],
            ct);
    }

    /// <summary>Nhân đôi (duplicate) một sheet tab. Trả về SheetProperties của tab mới.</summary>
    public async Task<SheetProperties> DuplicateSheetAsync(
        string spreadsheetId,
        int sourceSheetId,
        string? newTitle = null,
        int? insertIndex = null,
        CancellationToken ct = default)
    {
        var reply = await BatchUpdateOneAsync(
            spreadsheetId,
            new SpreadsheetRequest
            {
                DuplicateSheet = new DuplicateSheetRequestBody
                {
                    SourceSheetId    = sourceSheetId,
                    NewSheetName     = newTitle,
                    InsertSheetIndex = insertIndex,
                },
            },
            ct);
        return reply.DuplicateSheet?.Properties
               ?? throw new InvalidOperationException("No duplicateSheet reply.");
    }

    /// <summary>
    /// Copy một sheet sang spreadsheet khác. Trả về SheetProperties của sheet đã copy.
    /// </summary>
    public async Task<SheetProperties> CopySheetToAsync(
        string spreadsheetId,
        int sheetId,
        string destinationSpreadsheetId,
        CancellationToken ct = default)
    {
        var url  = $"{Base}/{Uri.EscapeDataString(spreadsheetId)}/sheets/{sheetId}:copyTo";
        var body = new CopySheetToRequest { DestinationSpreadsheetId = destinationSpreadsheetId };
        var json = JsonSerializer.Serialize(body, AppJsonContext.Default.CopySheetToRequest);
        var resp = await SendAsync(HttpMethod.Post, url, json, ct);
        return JsonSerializer.Deserialize(resp, AppJsonContext.Default.SheetProperties)
               ?? throw new InvalidOperationException("Empty response.");
    }

    // ── Rows & Columns ────────────────────────────────────────────────────────

    /// <summary>Chèn hàng trống. startIndex là 0-based.</summary>
    public async Task InsertRowsAsync(
        string spreadsheetId,
        int sheetId,
        int startIndex,
        int count,
        bool inheritFromBefore = false,
        CancellationToken ct = default)
    {
        await InsertDimensionAsync(spreadsheetId, sheetId, "ROWS",
            startIndex, startIndex + count, inheritFromBefore, ct);
    }

    /// <summary>Xóa hàng. startIndex inclusive, endIndex exclusive (0-based).</summary>
    public async Task DeleteRowsAsync(
        string spreadsheetId,
        int sheetId,
        int startIndex,
        int endIndex,
        CancellationToken ct = default)
    {
        await DeleteDimensionAsync(spreadsheetId, sheetId, "ROWS", startIndex, endIndex, ct);
    }

    /// <summary>Chèn cột trống. startIndex là 0-based.</summary>
    public async Task InsertColumnsAsync(
        string spreadsheetId,
        int sheetId,
        int startIndex,
        int count,
        bool inheritFromBefore = false,
        CancellationToken ct = default)
    {
        await InsertDimensionAsync(spreadsheetId, sheetId, "COLUMNS",
            startIndex, startIndex + count, inheritFromBefore, ct);
    }

    /// <summary>Xóa cột. startIndex inclusive, endIndex exclusive (0-based).</summary>
    public async Task DeleteColumnsAsync(
        string spreadsheetId,
        int sheetId,
        int startIndex,
        int endIndex,
        CancellationToken ct = default)
    {
        await DeleteDimensionAsync(spreadsheetId, sheetId, "COLUMNS", startIndex, endIndex, ct);
    }

    /// <summary>Tự động resize cột theo nội dung.</summary>
    public async Task AutoResizeColumnsAsync(
        string spreadsheetId,
        int sheetId,
        int startIndex,
        int endIndex,
        CancellationToken ct = default)
    {
        await BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                AutoResizeDimensions = new AutoResizeDimensionsRequestBody
                {
                    Dimensions = new DimensionRange
                    {
                        SheetId    = sheetId,
                        Dimension  = "COLUMNS",
                        StartIndex = startIndex,
                        EndIndex   = endIndex,
                    },
                },
            }],
            ct);
    }

    /// <summary>Tự động resize hàng theo nội dung.</summary>
    public async Task AutoResizeRowsAsync(
        string spreadsheetId,
        int sheetId,
        int startIndex,
        int endIndex,
        CancellationToken ct = default)
    {
        await BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                AutoResizeDimensions = new AutoResizeDimensionsRequestBody
                {
                    Dimensions = new DimensionRange
                    {
                        SheetId    = sheetId,
                        Dimension  = "ROWS",
                        StartIndex = startIndex,
                        EndIndex   = endIndex,
                    },
                },
            }],
            ct);
    }

    /// <summary>Đặt chiều rộng cột (pixel).</summary>
    public async Task SetColumnWidthAsync(
        string spreadsheetId,
        int sheetId,
        int startIndex,
        int endIndex,
        int pixelSize,
        CancellationToken ct = default)
    {
        await SetDimensionSizeAsync(spreadsheetId, sheetId, "COLUMNS",
            startIndex, endIndex, pixelSize, ct);
    }

    /// <summary>Đặt chiều cao hàng (pixel).</summary>
    public async Task SetRowHeightAsync(
        string spreadsheetId,
        int sheetId,
        int startIndex,
        int endIndex,
        int pixelSize,
        CancellationToken ct = default)
    {
        await SetDimensionSizeAsync(spreadsheetId, sheetId, "ROWS",
            startIndex, endIndex, pixelSize, ct);
    }

    // ── Freeze ────────────────────────────────────────────────────────────────

    /// <summary>Đóng băng hàng/cột đầu. Truyền 0 để bỏ freeze.</summary>
    public async Task FreezeAsync(
        string spreadsheetId,
        int sheetId,
        int frozenRows = 0,
        int frozenColumns = 0,
        CancellationToken ct = default)
    {
        var props = new SheetProperties
        {
            SheetId         = sheetId,
            GridProperties  = new GridProperties
            {
                FrozenRowCount    = frozenRows,
                FrozenColumnCount = frozenColumns,
            },
        };
        await BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                UpdateSheetProperties = new UpdateSheetPropertiesRequestBody
                {
                    Properties = props,
                    Fields     = "gridProperties.frozenRowCount,gridProperties.frozenColumnCount",
                },
            }],
            ct);
    }

    // ── Merge / Unmerge ───────────────────────────────────────────────────────

    /// <summary>
    /// Merge các ô trong vùng chỉ định.
    /// mergeType: "MERGE_ALL" | "MERGE_COLUMNS" | "MERGE_ROWS"
    /// </summary>
    public async Task MergeCellsAsync(
        string spreadsheetId,
        int sheetId,
        int startRow,
        int endRow,
        int startCol,
        int endCol,
        string mergeType = "MERGE_ALL",
        CancellationToken ct = default)
    {
        await BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                MergeCells = new MergeCellsRequestBody
                {
                    MergeType = mergeType,
                    Range     = MakeGridRange(sheetId, startRow, endRow, startCol, endCol),
                },
            }],
            ct);
    }

    /// <summary>Bỏ merge các ô trong vùng chỉ định.</summary>
    public async Task UnmergeCellsAsync(
        string spreadsheetId,
        int sheetId,
        int startRow,
        int endRow,
        int startCol,
        int endCol,
        CancellationToken ct = default)
    {
        await BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                UnmergeCells = new UnmergeCellsRequestBody
                {
                    Range = MakeGridRange(sheetId, startRow, endRow, startCol, endCol),
                },
            }],
            ct);
    }

    // ── Formatting ────────────────────────────────────────────────────────────

    /// <summary>
    /// Áp dụng định dạng cho vùng ô.
    /// Dùng <see cref="UserEnteredFormat"/> để set màu nền, chữ đậm, font size, v.v.
    /// </summary>
    public async Task FormatCellsAsync(
        string spreadsheetId,
        int sheetId,
        int startRow,
        int endRow,
        int startCol,
        int endCol,
        UserEnteredFormat format,
        string fields = "userEnteredFormat",
        CancellationToken ct = default)
    {
        await BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                RepeatCell = new RepeatCellRequestBody
                {
                    Range  = MakeGridRange(sheetId, startRow, endRow, startCol, endCol),
                    Cell   = new CellData { UserEnteredFormat = format },
                    Fields = fields,
                },
            }],
            ct);
    }

    // ── Sort ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Sắp xếp dữ liệu trong vùng theo một hoặc nhiều cột.
    /// <paramref name="sortSpecs"/> là danh sách (columnIndex, sortOrder).
    /// </summary>
    public async Task SortRangeAsync(
        string spreadsheetId,
        int sheetId,
        int startRow,
        int endRow,
        int startCol,
        int endCol,
        List<SortSpec> sortSpecs,
        CancellationToken ct = default)
    {
        await BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                SortRange = new SortRangeRequestBody
                {
                    Range     = MakeGridRange(sheetId, startRow, endRow, startCol, endCol),
                    SortSpecs = sortSpecs,
                },
            }],
            ct);
    }

    // ── Power user: raw batchUpdate ───────────────────────────────────────────

    /// <summary>
    /// Gửi raw batchUpdate request. Dùng khi cần thao tác chưa được wrapper ở trên hỗ trợ.
    /// </summary>
    public async Task<BatchUpdateSpreadsheetResponse> BatchUpdateAsync(
        string spreadsheetId,
        List<SpreadsheetRequest> requests,
        CancellationToken ct = default)
    {
        var url  = $"{Base}/{Uri.EscapeDataString(spreadsheetId)}:batchUpdate";
        var body = new BatchUpdateSpreadsheetRequest { Requests = requests };
        var json = JsonSerializer.Serialize(body, AppJsonContext.Default.BatchUpdateSpreadsheetRequest);
        var resp = await SendAsync(HttpMethod.Post, url, json, ct);
        return JsonSerializer.Deserialize(resp, AppJsonContext.Default.BatchUpdateSpreadsheetResponse)
               ?? throw new InvalidOperationException("Empty response.");
    }

    // ── Internals ─────────────────────────────────────────────────────────────

    private async Task<SpreadsheetReply> BatchUpdateOneAsync(
        string spreadsheetId,
        SpreadsheetRequest request,
        CancellationToken ct)
    {
        var result = await BatchUpdateAsync(spreadsheetId, [request], ct);
        return result.Replies?.FirstOrDefault() ?? new SpreadsheetReply();
    }

    private Task InsertDimensionAsync(
        string spreadsheetId, int sheetId, string dimension,
        int startIndex, int endIndex, bool inheritFromBefore, CancellationToken ct)
    {
        return BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                InsertDimension = new InsertDimensionRequestBody
                {
                    Range = new DimensionRange
                    {
                        SheetId    = sheetId,
                        Dimension  = dimension,
                        StartIndex = startIndex,
                        EndIndex   = endIndex,
                    },
                    InheritFromBefore = inheritFromBefore,
                },
            }],
            ct);
    }

    private Task DeleteDimensionAsync(
        string spreadsheetId, int sheetId, string dimension,
        int startIndex, int endIndex, CancellationToken ct)
    {
        return BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                DeleteDimension = new DeleteDimensionRequestBody
                {
                    Range = new DimensionRange
                    {
                        SheetId    = sheetId,
                        Dimension  = dimension,
                        StartIndex = startIndex,
                        EndIndex   = endIndex,
                    },
                },
            }],
            ct);
    }

    private Task SetDimensionSizeAsync(
        string spreadsheetId, int sheetId, string dimension,
        int startIndex, int endIndex, int pixelSize, CancellationToken ct)
    {
        return BatchUpdateAsync(spreadsheetId,
            [new SpreadsheetRequest
            {
                UpdateDimensionProperties = new UpdateDimensionPropertiesRequestBody
                {
                    Range = new DimensionRange
                    {
                        SheetId    = sheetId,
                        Dimension  = dimension,
                        StartIndex = startIndex,
                        EndIndex   = endIndex,
                    },
                    Properties = new DimensionProperties { PixelSize = pixelSize },
                    Fields     = "pixelSize",
                },
            }],
            ct);
    }

    private static GridRange MakeGridRange(
        int sheetId, int startRow, int endRow, int startCol, int endCol) =>
        new()
        {
            SheetId           = sheetId,
            StartRowIndex     = startRow,
            EndRowIndex       = endRow,
            StartColumnIndex  = startCol,
            EndColumnIndex    = endCol,
        };

    private async Task<string> SendAsync(
        HttpMethod method, string url, string? body, CancellationToken ct)
    {
        var accessToken = await auth.GetAccessTokenAsync(ct);
        var request     = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        if (body is not null)
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");

        var response = await http.SendAsync(request, ct);
        var content  = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Sheets API error [{response.StatusCode}]: {content}", null, response.StatusCode);

        return content;
    }
}
