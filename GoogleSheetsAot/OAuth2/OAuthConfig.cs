namespace GoogleSheetsAot.OAuth2;

public sealed class OAuthConfig
{
    public required string ClientId { get; init; }
    public required string ClientSecret { get; init; }

    // Google OAuth 2.0 endpoints
    public const string AuthEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
    public const string TokenEndpoint = "https://oauth2.googleapis.com/token";
    public const string RevokeEndpoint = "https://oauth2.googleapis.com/revoke";

    // Scopes needed for Sheets read+write
    public const string SheetsScope = "https://www.googleapis.com/auth/spreadsheets";

    // Local redirect for installed app flow
    public const string RedirectUri = "http://127.0.0.1:5000/callback";
}
