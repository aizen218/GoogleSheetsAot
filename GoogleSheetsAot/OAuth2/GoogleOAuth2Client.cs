using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;
using GoogleSheetsAot.Json;

namespace GoogleSheetsAot.OAuth2;

/// <summary>
/// OAuth 2.0 Authorization Code flow with PKCE for installed/desktop apps.
/// AOT-friendly: no reflection, uses HttpClient + STJ source generation.
/// </summary>
public sealed class GoogleOAuth2Client(OAuthConfig config, HttpClient http) : ITokenProvider
{
    private OAuthToken? _token;

    // ── Token access ──────────────────────────────────────────────────────────

    public bool HasToken => _token is not null;

    public async ValueTask<string> GetAccessTokenAsync(CancellationToken ct = default)
    {
        if (_token is null)
            throw new InvalidOperationException("Not authenticated. Call AuthorizeAsync() first.");

        if (_token.IsExpired && _token.RefreshToken is not null)
            _token = await RefreshAsync(_token.RefreshToken, ct);

        return _token.AccessToken;
    }

    // ── Authorization Code + PKCE flow ────────────────────────────────────────

    public async Task AuthorizeAsync(CancellationToken ct = default)
    {
        var (verifier, challenge) = GeneratePkce();
        var state = RandomState();

        var authUrl = BuildAuthUrl(challenge, state);

        // Start local HTTP listener before opening browser
        using var listener = new HttpListener();
        listener.Prefixes.Add(OAuthConfig.RedirectUri + "/");
        listener.Start();

        OpenBrowser(authUrl);
        Console.WriteLine($"Browser opened. Waiting for Google callback...\n{authUrl}");

        var code = await WaitForCodeAsync(listener, state, ct);
        _token = await ExchangeCodeAsync(code, verifier, ct);

        Console.WriteLine("Authorization successful.");
    }

    // ── Refresh ───────────────────────────────────────────────────────────────

    private async Task<OAuthToken> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["grant_type"]    = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"]     = config.ClientId,
            ["client_secret"] = config.ClientSecret,
        };

        return await PostTokenAsync(form, refreshToken, ct);
    }

    // ── Revoke ────────────────────────────────────────────────────────────────

    public async Task RevokeAsync(CancellationToken ct = default)
    {
        if (_token is null) return;

        var token = _token.RefreshToken ?? _token.AccessToken;
        var url = $"{OAuthConfig.RevokeEndpoint}?token={Uri.EscapeDataString(token)}";
        var resp = await http.PostAsync(url, null, ct);
        resp.EnsureSuccessStatusCode();
        _token = null;
    }

    // ── Token persistence (simple JSON file) ─────────────────────────────────

    private static readonly string TokenFile =
        Path.Combine(AppContext.BaseDirectory, ".oauth_token.json");

    public async Task SaveTokenAsync(CancellationToken ct = default)
    {
        if (_token is null) return;
        var json = JsonSerializer.Serialize(_token, AppJsonContext.Default.OAuthToken);
        await File.WriteAllTextAsync(TokenFile, json, ct);
    }

    public async Task<bool> LoadTokenAsync(CancellationToken ct = default)
    {
        if (!File.Exists(TokenFile)) return false;
        try
        {
            var json = await File.ReadAllTextAsync(TokenFile, ct);
            var token = JsonSerializer.Deserialize(json, AppJsonContext.Default.OAuthToken);
            if (token is null) return false;
            _token = token;
            return true;
        }
        catch { return false; }
    }

    // ── Internals ─────────────────────────────────────────────────────────────

    private string BuildAuthUrl(string challenge, string state)
    {
        var q = HttpUtility.ParseQueryString(string.Empty);
        q["client_id"]             = config.ClientId;
        q["redirect_uri"]          = OAuthConfig.RedirectUri;
        q["response_type"]         = "code";
        q["scope"]                 = OAuthConfig.SheetsScope;
        q["code_challenge"]        = challenge;
        q["code_challenge_method"] = "S256";
        q["state"]                 = state;
        q["access_type"]           = "offline";
        q["prompt"]                = "consent";
        return $"{OAuthConfig.AuthEndpoint}?{q}";
    }

    private static async Task<string> WaitForCodeAsync(
        HttpListener listener, string expectedState, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromMinutes(5));

        var context = await listener.GetContextAsync().WaitAsync(cts.Token);
        var query   = context.Request.QueryString;

        var error = query["error"];
        if (error is not null)
        {
            await RespondAsync(context, "Authorization denied: " + error);
            throw new InvalidOperationException($"OAuth error: {error}");
        }

        var state = query["state"];
        if (state != expectedState)
        {
            await RespondAsync(context, "State mismatch — possible CSRF.");
            throw new InvalidOperationException("OAuth state mismatch.");
        }

        var code = query["code"] ?? throw new InvalidOperationException("No code returned.");
        await RespondAsync(context, "Authorization successful! You can close this tab.");
        return code;
    }

    private static Task RespondAsync(HttpListenerContext ctx, string message)
    {
        var body = Encoding.UTF8.GetBytes(
            $"<html><body style='font-family:sans-serif;padding:2rem'><h2>{message}</h2></body></html>");
        ctx.Response.ContentType     = "text/html; charset=utf-8";
        ctx.Response.ContentLength64 = body.Length;
        ctx.Response.OutputStream.Write(body);
        ctx.Response.OutputStream.Close();
        return Task.CompletedTask;
    }

    private async Task<OAuthToken> ExchangeCodeAsync(
        string code, string verifier, CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["grant_type"]    = "authorization_code",
            ["code"]          = code,
            ["redirect_uri"]  = OAuthConfig.RedirectUri,
            ["client_id"]     = config.ClientId,
            ["client_secret"] = config.ClientSecret,
            ["code_verifier"] = verifier,
        };
        return await PostTokenAsync(form, null, ct);
    }

    private async Task<OAuthToken> PostTokenAsync(
        Dictionary<string, string> form, string? existingRefreshToken, CancellationToken ct)
    {
        var resp = await http.PostAsync(
            OAuthConfig.TokenEndpoint,
            new FormUrlEncodedContent(form),
            ct);

        var body = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
        {
            var err = JsonSerializer.Deserialize(body, AppJsonContext.Default.OAuthError);
            throw new InvalidOperationException(
                $"Token error [{resp.StatusCode}]: {err?.Error} — {err?.ErrorDescription}");
        }

        var token = JsonSerializer.Deserialize(body, AppJsonContext.Default.OAuthToken)
            ?? throw new InvalidOperationException("Empty token response.");

        // Patch: refresh_token is not returned on refresh, keep the old one
        var refreshToken = token.RefreshToken ?? existingRefreshToken;
        token = new OAuthToken
        {
            AccessToken  = token.AccessToken,
            TokenType    = token.TokenType,
            ExpiresIn    = token.ExpiresIn,
            RefreshToken = refreshToken,
            Scope        = token.Scope,
            ExpiresAt    = DateTimeOffset.UtcNow.AddSeconds(token.ExpiresIn),
        };

        return token;
    }

    // ── PKCE helpers ──────────────────────────────────────────────────────────

    private static (string verifier, string challenge) GeneratePkce()
    {
        var bytes   = RandomNumberGenerator.GetBytes(64);
        var verifier = Base64UrlEncode(bytes);
        var hash    = SHA256.HashData(Encoding.ASCII.GetBytes(verifier));
        var challenge = Base64UrlEncode(hash);
        return (verifier, challenge);
    }

    private static string RandomState() =>
        Base64UrlEncode(RandomNumberGenerator.GetBytes(16));

    private static string Base64UrlEncode(byte[] data) =>
        Convert.ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static void OpenBrowser(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { Console.WriteLine($"Open this URL in your browser:\n{url}"); }
    }
}
