namespace GoogleSheetsAot.OAuth2;

public interface ITokenProvider
{
    ValueTask<string> GetAccessTokenAsync(CancellationToken ct = default);
}
