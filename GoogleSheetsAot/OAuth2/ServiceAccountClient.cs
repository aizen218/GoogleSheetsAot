using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GoogleSheetsAot.Json;

namespace GoogleSheetsAot.OAuth2;

/// <summary>
/// Xác thực bằng Google Service Account JSON (không cần browser).
/// Tự tạo JWT RS256, đổi lấy access token, tự refresh khi hết hạn.
/// AOT-friendly: RSA + STJ source generation, không reflection.
/// </summary>
public sealed class ServiceAccountClient : ITokenProvider
{
    private readonly ServiceAccountCredential _cred;
    private readonly HttpClient _http;
    private readonly string _scope;

    private string? _accessToken;
    private DateTimeOffset _expiresAt;

    public ServiceAccountClient(
        ServiceAccountCredential credential,
        HttpClient http,
        string scope = OAuthConfig.SheetsScope)
    {
        _cred  = credential;
        _http  = http;
        _scope = scope;
    }

    // ── Factory: load thẳng từ file JSON ─────────────────────────────────────

    public static async Task<ServiceAccountClient> FromFileAsync(
        string jsonPath,
        HttpClient http,
        string scope = OAuthConfig.SheetsScope,
        CancellationToken ct = default)
    {
        var json = await File.ReadAllTextAsync(jsonPath, ct);
        var cred = JsonSerializer.Deserialize(json, AppJsonContext.Default.ServiceAccountCredential)
                   ?? throw new InvalidOperationException("Không parse được file service account.");

        if (cred.Type != "service_account")
            throw new InvalidOperationException(
                $"File không phải service_account (type='{cred.Type}'). " +
                "Dùng GoogleOAuth2Client cho OAuth2 thông thường.");

        return new ServiceAccountClient(cred, http, scope);
    }

    // ── ITokenProvider ────────────────────────────────────────────────────────

    public async ValueTask<string> GetAccessTokenAsync(CancellationToken ct = default)
    {
        if (_accessToken is not null && DateTimeOffset.UtcNow < _expiresAt.AddSeconds(-60))
            return _accessToken;

        var (token, expiresIn) = await FetchTokenAsync(ct);
        _accessToken = token;
        _expiresAt   = DateTimeOffset.UtcNow.AddSeconds(expiresIn);
        return _accessToken;
    }

    // ── JWT + token exchange ──────────────────────────────────────────────────

    private async Task<(string token, int expiresIn)> FetchTokenAsync(CancellationToken ct)
    {
        var jwt = CreateJwt();

        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
            ["assertion"]  = jwt,
        };

        var resp = await _http.PostAsync(
            _cred.TokenUri,
            new FormUrlEncodedContent(form),
            ct);

        var body = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
        {
            var err = JsonSerializer.Deserialize(body, AppJsonContext.Default.OAuthError);
            throw new InvalidOperationException(
                $"Service account token error [{resp.StatusCode}]: {err?.Error} — {err?.ErrorDescription}\n{body}");
        }

        var token = JsonSerializer.Deserialize(body, AppJsonContext.Default.OAuthToken)
                    ?? throw new InvalidOperationException("Empty token response.");

        return (token.AccessToken, token.ExpiresIn > 0 ? token.ExpiresIn : 3600);
    }

    private string CreateJwt()
    {
        var now = DateTimeOffset.UtcNow;
        var iat = now.ToUnixTimeSeconds();
        var exp = now.AddSeconds(3600).ToUnixTimeSeconds();

        // Header
        var header = Base64UrlEncode(
            Encoding.UTF8.GetBytes("{\"alg\":\"RS256\",\"typ\":\"JWT\"}"));

        // Payload
        var payloadJson =
            $"{{" +
            $"\"iss\":\"{_cred.ClientEmail}\"," +
            $"\"scope\":\"{_scope}\"," +
            $"\"aud\":\"{_cred.TokenUri}\"," +
            $"\"iat\":{iat}," +
            $"\"exp\":{exp}" +
            $"}}";
        var payload = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));

        var signingInput = $"{header}.{payload}";

        // Sign RS256
        using var rsa = RSA.Create();
        rsa.ImportFromPem(_cred.PrivateKey);

        var signature = rsa.SignData(
            Encoding.ASCII.GetBytes(signingInput),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        return $"{signingInput}.{Base64UrlEncode(signature)}";
    }

    private static string Base64UrlEncode(byte[] data) =>
        Convert.ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
}
