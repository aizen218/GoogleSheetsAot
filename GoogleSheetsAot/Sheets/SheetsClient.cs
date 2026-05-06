using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using GoogleSheetsAot.Json;
using GoogleSheetsAot.OAuth2;
using GoogleSheetsAot.Sheets.Models;

namespace GoogleSheetsAot.Sheets;

/// <summary>
/// Google Sheets API v4 client — read and write cells.
/// AOT-friendly: only HttpClient + STJ source generation, no reflection.
/// Chấp nhận bất kỳ ITokenProvider nào: ServiceAccountClient hoặc GoogleOAuth2Client.
/// </summary>
public sealed class SheetsClient(ITokenProvider auth, HttpClient http)
{
    private const string Base = "https://sheets.googleapis.com/v4/spreadsheets";

    // ── Read ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Read a single range, e.g. "Sheet1!A1:C10"
    /// Returns a 2D list [row][col] or empty list if no data.
    /// </summary>
    public async Task<List<List<string>>> ReadAsync(
        string spreadsheetId,
        string range,
        CancellationToken ct = default)
    {
        var url = $"{Base}/{Uri.EscapeDataString(spreadsheetId)}/values/{Uri.EscapeDataString(range)}";
        var resp = await SendAsync(HttpMethod.Get, url, body: null, ct);
        var vr   = JsonSerializer.Deserialize(resp, AppJsonContext.Default.ValueRange);
        return vr?.Values ?? [];
    }

    /// <summary>
    /// Read multiple ranges in one request (batchGet).
    /// Returns a dictionary of range → 2D data.
    /// </summary>
    public async Task<Dictionary<string, List<List<string>>>> ReadBatchAsync(
        string spreadsheetId,
        IEnumerable<string> ranges,
        CancellationToken ct = default)
    {
        var qs  = string.Join("&", ranges.Select(r => $"ranges={Uri.EscapeDataString(r)}"));
        var url = $"{Base}/{Uri.EscapeDataString(spreadsheetId)}/values:batchGet?{qs}";
        var resp = await SendAsync(HttpMethod.Get, url, body: null, ct);
        var bgr  = JsonSerializer.Deserialize(resp, AppJsonContext.Default.BatchGetResponse);

        var result = new Dictionary<string, List<List<string>>>(StringComparer.Ordinal);
        if (bgr?.ValueRanges is not null)
            foreach (var vr in bgr.ValueRanges)
                if (vr.Range is not null)
                    result[vr.Range] = vr.Values ?? [];

        return result;
    }

    // ── Write ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Write data to a single range.
    /// <paramref name="values"/> is row-major: values[row][col].
    /// </summary>
    public async Task<UpdateValuesResponse> WriteAsync(
        string spreadsheetId,
        string range,
        List<List<string>> values,
        string valueInputOption = "USER_ENTERED",
        CancellationToken ct = default)
    {
        var url = $"{Base}/{Uri.EscapeDataString(spreadsheetId)}/values/{Uri.EscapeDataString(range)}" +
                  $"?valueInputOption={valueInputOption}";

        var body = new UpdateValuesRequest { Range = range, Values = values };
        var json = JsonSerializer.Serialize(body, AppJsonContext.Default.UpdateValuesRequest);

        var resp = await SendAsync(HttpMethod.Put, url, json, ct);
        return JsonSerializer.Deserialize(resp, AppJsonContext.Default.UpdateValuesResponse)
               ?? throw new InvalidOperationException("Empty write response.");
    }

    /// <summary>
    /// Write data to multiple ranges in one request (batchUpdate).
    /// </summary>
    public async Task<BatchUpdateValuesResponse> WriteBatchAsync(
        string spreadsheetId,
        List<UpdateValuesRequest> updates,
        string valueInputOption = "USER_ENTERED",
        CancellationToken ct = default)
    {
        var url = $"{Base}/{Uri.EscapeDataString(spreadsheetId)}/values:batchUpdate";

        var body = new BatchUpdateValuesRequest
        {
            ValueInputOption = valueInputOption,
            Data             = updates,
        };
        var json = JsonSerializer.Serialize(body, AppJsonContext.Default.BatchUpdateValuesRequest);

        var resp = await SendAsync(HttpMethod.Post, url, json, ct);
        return JsonSerializer.Deserialize(resp, AppJsonContext.Default.BatchUpdateValuesResponse)
               ?? throw new InvalidOperationException("Empty batchUpdate response.");
    }

    /// <summary>
    /// Append rows after the last row with data in the given range.
    /// </summary>
    public async Task<UpdateValuesResponse> AppendAsync(
        string spreadsheetId,
        string range,
        List<List<string>> values,
        string valueInputOption = "USER_ENTERED",
        CancellationToken ct = default)
    {
        var url = $"{Base}/{Uri.EscapeDataString(spreadsheetId)}/values/{Uri.EscapeDataString(range)}:append" +
                  $"?valueInputOption={valueInputOption}&insertDataOption=INSERT_ROWS";

        var body = new UpdateValuesRequest { Range = range, Values = values };
        var json = JsonSerializer.Serialize(body, AppJsonContext.Default.UpdateValuesRequest);

        var resp = await SendAsync(HttpMethod.Post, url, json, ct);
        return JsonSerializer.Deserialize(resp, AppJsonContext.Default.UpdateValuesResponse)
               ?? throw new InvalidOperationException("Empty append response.");
    }

    /// <summary>
    /// Clear all values in a range.
    /// </summary>
    public async Task ClearAsync(
        string spreadsheetId,
        string range,
        CancellationToken ct = default)
    {
        var url = $"{Base}/{Uri.EscapeDataString(spreadsheetId)}/values/{Uri.EscapeDataString(range)}:clear";
        await SendAsync(HttpMethod.Post, url, "{}", ct);
    }

    /// <summary>Xóa dữ liệu nhiều range cùng lúc.</summary>
    public async Task<BatchClearResponse> ClearBatchAsync(
        string spreadsheetId,
        List<string> ranges,
        CancellationToken ct = default)
    {
        var url  = $"{Base}/{Uri.EscapeDataString(spreadsheetId)}/values:batchClear";
        var body = new BatchClearRequest { Ranges = ranges };
        var json = JsonSerializer.Serialize(body, AppJsonContext.Default.BatchClearRequest);
        var resp = await SendAsync(HttpMethod.Post, url, json, ct);
        return JsonSerializer.Deserialize(resp, AppJsonContext.Default.BatchClearResponse)
               ?? throw new InvalidOperationException("Empty batchClear response.");
    }

    // ── Internal HTTP helper ──────────────────────────────────────────────────

    private async Task<string> SendAsync(
        HttpMethod method, string url, string? body, CancellationToken ct)
    {
        var accessToken = await auth.GetAccessTokenAsync(ct);

        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        var response = await http.SendAsync(request, ct);
        var content  = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Sheets API error [{response.StatusCode}]: {content}", null, response.StatusCode);

        return content;
    }
}
