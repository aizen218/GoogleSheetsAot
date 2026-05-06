# Google Sheets API — Minimal AOT-Friendly .NET Client

**Languages:** [English](#english) · [Tiếng Việt](#tiếng-việt)

---

<a id="english"></a>

## English

A small **GoogleSheetsAot** library for the [Google Sheets API v4](https://developers.google.com/sheets/api/reference/rest): `HttpClient` only, **System.Text.Json** with **source generation** (`JsonSerializerContext`), suitable for **Native AOT**. No official Google SDK dependency; JSON avoids reflection-heavy patterns.

Includes **GoogleSheetsAot.Sample**, a console app demonstrating batch read/write, tab operations, formatting, sort, merge, and more.

### Requirements

| Item | Version |
|------|---------|
| .NET SDK | **10.0** (see `TargetFramework` in `.csproj`) |
| Google Cloud | Project with **Google Sheets API** enabled (and **Google Drive API** if you create spreadsheets or use Drive-backed copy flows) |

> If .NET 10 is unavailable on your machine, install the matching SDK—or change `net10.0` in the projects to `net8.0` / `net9.0` if you validate compatibility yourself.

### Repository layout

```
CSharp/
├── README.md
├── GoogleSheetsAot/
│   ├── Json/
│   ├── OAuth2/
│   └── Sheets/
└── GoogleSheetsAot.Sample/
```

There is **no `.sln`** file yet; build using the `.csproj` paths below.

### Build and run the sample

From the directory that contains `README.md`:

```bash
dotnet build GoogleSheetsAot.Sample/GoogleSheetsAot.Sample.csproj -c Release
dotnet run --project GoogleSheetsAot.Sample/GoogleSheetsAot.Sample.csproj
```

Provide `service-account.json` and set `spreadsheetId` in `GoogleSheetsAot.Sample/Program.cs` (or refactor to environment variables).

#### Optional: Native AOT publish

The sample enables `<PublishAot>true</PublishAot>`:

```bash
dotnet publish GoogleSheetsAot.Sample/GoogleSheetsAot.Sample.csproj -c Release -r linux-x64 --self-contained
```

Use `win-x64`, `osx-arm64`, etc. for your target RID. Output: `GoogleSheetsAot.Sample/bin/Release/net10.0/<rid>/publish/`.

### Google Cloud setup

#### 1. Enable APIs

In the [Google Cloud Console](https://console.cloud.google.com/):

1. Select or create a **project**.
2. **APIs & Services → Library** → enable **Google Sheets API** (and **Google Drive API** if needed for spreadsheet creation / Drive operations).

#### 2. Service account (recommended for servers / automation)

1. **Credentials → Service account → JSON key**, download (e.g. `service-account.json`).
2. **Do not commit** secrets; add paths to `.gitignore`.
3. **Share** the target spreadsheet with the service account email `...@...gserviceaccount.com` with appropriate permission.

Default scope: `https://www.googleapis.com/auth/spreadsheets` (`OAuthConfig.SheetsScope`).

#### 3. Desktop OAuth 2.0 (optional)

`GoogleOAuth2Client` uses Authorization Code flow **with PKCE** and redirect **`http://127.0.0.1:5000/callback`**.

Create an OAuth client of type **Desktop** in the console, populate `OAuthConfig` with `ClientId` / `ClientSecret`, then call `AuthorizeAsync()`.

### Quick usage

```csharp
using GoogleSheetsAot.OAuth2;
using GoogleSheetsAot.Sheets;

var http = new HttpClient();
var auth = await ServiceAccountClient.FromFileAsync("service-account.json", http);
var sheets = new SheetsClient(auth, http);
var spreadsheet = new SpreadsheetClient(auth, http);

const string spreadsheetId = "YOUR_SPREADSHEET_ID";

var rows = await sheets.ReadAsync(spreadsheetId, "Sheet1!A1:D10");

var batch = await sheets.ReadBatchAsync(spreadsheetId, ["Sheet1!A1:B2", "Other!C:C"]);

await sheets.WriteAsync(spreadsheetId, "Sheet1!A1", [["a", "b"], ["1", "2"]]);

var info = await spreadsheet.GetInfoAsync(spreadsheetId);
```

Full walkthrough code (batch clear/write, tabs, formatting, sort, merge, …) lives in **`GoogleSheetsAot.Sample/Program.cs`**.

### Main client types

| Type | Responsibility |
|------|----------------|
| **SheetsClient** | Cell values: read/write/append/batch read/write/clear. |
| **SpreadsheetClient** | Metadata & structure: info, create, sheets, rows/cols, freeze, format, sort, resize, merge, … |

Both take a shared **`ITokenProvider`** and **`HttpClient`**:

```csharp
public interface ITokenProvider
{
    ValueTask<string> GetAccessTokenAsync(CancellationToken ct = default);
}
```

Built-in implementations: **`ServiceAccountClient`**, **`GoogleOAuth2Client`**.

### AOT & JSON notes

- Source-generated JSON lives in `Json/AppJsonContext.cs` with models under `Sheets/Models/`.
- Library: `<IsAotCompatible>true</IsAotCompatible>`; sample: `<PublishAot>true</PublishAot>`.
- Failed HTTP responses throw `HttpRequestException` including the Google error body when available.

### Security for public GitHub repos

- Never push `service-account.json`, OAuth client secrets, or sensitive spreadsheet IDs.
- Maintain a `.gitignore` for credential files (e.g. `service-account.json`, `*-credentials.json`).

### License

No `LICENSE` file is bundled yet—you can add one (for example MIT) before going public.

---

<a id="tiếng-việt"></a>

## Tiếng Việt

Repository này chứa thư viện **GoogleSheetsAot**: client gọn cho [Google Sheets API v4](https://developers.google.com/sheets/api/reference/rest) — chỉ dùng `HttpClient` và **System.Text.Json** với **source generation** (`JsonSerializerContext`), phù hợp **Native AOT** (không phụ thuộc official Google client libraries, không reflection JSON).

Kèm project mẫu **GoogleSheetsAot.Sample** minh họa đọc/ghi batch, quản lý tab, định dạng, sort, merge, v.v.

### Yêu cầu

| Thành phần | Phiên bản |
|------------|-----------|
| .NET SDK   | **10.0** (theo `TargetFramework` trong `.csproj`) |
| Tài khoản Google Cloud | Project đã bật **Google Sheets API** (và **Google Drive API** nếu dùng tạo file / copy sheet qua Drive) |

> Nếu máy bạn chưa có .NET 10, cài SDK tương ứng hoặc đổi `net10.0` trong các file project sang `net8.0` / `net9.0` nếu bạn chủ động tương thích.

### Cấu trúc thư mục

```
CSharp/
├── README.md
├── GoogleSheetsAot/
│   ├── Json/
│   ├── OAuth2/
│   └── Sheets/
└── GoogleSheetsAot.Sample/
```

Hiện **chưa có file `.sln`**; build trực tiếp theo đường dẫn `.csproj` bên dưới.

### Build & chạy sample

Từ thư mục gốc chứa `README.md`:

```bash
dotnet build GoogleSheetsAot.Sample/GoogleSheetsAot.Sample.csproj -c Release
dotnet run --project GoogleSheetsAot.Sample/GoogleSheetsAot.Sample.csproj
```

Đặt `service-account.json` và chỉnh `spreadsheetId` trong `GoogleSheetsAot.Sample/Program.cs` trước khi chạy (hoặc refactor sang biến môi trường).

#### Publish Native AOT (tuỳ chọn)

Sample bật `<PublishAot>true</PublishAot>`:

```bash
dotnet publish GoogleSheetsAot.Sample/GoogleSheetsAot.Sample.csproj -c Release -r linux-x64 --self-contained
```

Đổi `linux-x64` thành `win-x64`, `osx-arm64`, … theo máy đích. Binary nằm dưới `GoogleSheetsAot.Sample/bin/Release/net10.0/<rid>/publish/`.

### Cấu hình Google Cloud

#### 1. Bật API

Trong [Google Cloud Console](https://console.cloud.google.com/):

1. Chọn hoặc tạo **project**.
2. **APIs & Services → Library** → bật **Google Sheets API** (và **Google Drive API** nếu cần tạo spreadsheet / thao tác Drive).

#### 2. Service Account (khuyến nghị cho server / automation)

1. **Credentials → Service account → key JSON**, tải về (ví dụ `service-account.json`).
2. **Không commit JSON** vào Git; thêm vào `.gitignore`.
3. **Share** Google Sheet với email `...@...gserviceaccount.com` (quyền phù hợp).

Scope mặc định: `https://www.googleapis.com/auth/spreadsheets` (`OAuthConfig.SheetsScope`).

#### 3. OAuth 2.0 desktop (tuỳ chọn)

`GoogleOAuth2Client`: Authorization Code **+ PKCE**, redirect **`http://127.0.0.1:5000/callback`**.  
Tạo OAuth client kiểu **Desktop** trong Console, điền `ClientId` / `ClientSecret` vào `OAuthConfig`, gọi `AuthorizeAsync()`.

### Sử dụng nhanh

```csharp
using GoogleSheetsAot.OAuth2;
using GoogleSheetsAot.Sheets;

var http = new HttpClient();
var auth = await ServiceAccountClient.FromFileAsync("service-account.json", http);
var sheets = new SheetsClient(auth, http);
var spreadsheet = new SpreadsheetClient(auth, http);

const string spreadsheetId = "YOUR_SPREADSHEET_ID";

var rows = await sheets.ReadAsync(spreadsheetId, "Sheet1!A1:D10");

var batch = await sheets.ReadBatchAsync(spreadsheetId, ["Sheet1!A1:B2", "Other!C:C"]);

await sheets.WriteAsync(spreadsheetId, "Sheet1!A1", [["a", "b"], ["1", "2"]]);

var info = await spreadsheet.GetInfoAsync(spreadsheetId);
```

Toàn bộ demo (batch clear/write, tab, format, sort, merge, …) nằm trong **`GoogleSheetsAot.Sample/Program.cs`**.

### Hai lớp client

| Class | Vai trò |
|-------|---------|
| **SheetsClient** | Giá trị ô: read/write/append/batch read/write/clear. |
| **SpreadsheetClient** | Metadata & cấu trúc: info, create, tab, hàng/cột, freeze, format, sort, resize, merge, … |

Cả hai nhận **`ITokenProvider`** + **`HttpClient`** dùng chung:

```csharp
public interface ITokenProvider
{
    ValueTask<string> GetAccessTokenAsync(CancellationToken ct = default);
}
```

Triển khai có sẵn: **`ServiceAccountClient`**, **`GoogleOAuth2Client`**.

### AOT & JSON

- STJ source gen qua `Json/AppJsonContext.cs` và models trong `Sheets/Models/`.
- Thư viện: `<IsAotCompatible>true</IsAotCompatible>`; sample: `<PublishAot>true</PublishAot>`.
- Lỗi HTTP: `HttpRequestException` với body trả về từ Google.

### Bảo mật khi đẩy lên GitHub

- Không đẩy `service-account.json`, OAuth secrets, hay dữ liệu nhạy cảm.
- Nên có `.gitignore` cho các file credential (ví dụ `service-account.json`, `*-credentials.json`).

### License

Chưa đính kèm license — bạn có thể thêm `LICENSE` (ví dụ MIT) trước khi public nếu muốn điều khoản rõ ràng.
