using System.Text.Json.Serialization;

namespace GoogleSheetsAot.OAuth2;

/// <summary>Maps trực tiếp từ file JSON tải về Google Cloud Console.</summary>
public sealed class ServiceAccountCredential
{
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("project_id")]
    public string? ProjectId { get; init; }

    [JsonPropertyName("private_key_id")]
    public string? PrivateKeyId { get; init; }

    /// <summary>PEM PKCS#8: -----BEGIN PRIVATE KEY-----</summary>
    [JsonPropertyName("private_key")]
    public required string PrivateKey { get; init; }

    [JsonPropertyName("client_email")]
    public required string ClientEmail { get; init; }

    [JsonPropertyName("client_id")]
    public string? ClientId { get; init; }

    [JsonPropertyName("token_uri")]
    public string TokenUri { get; init; } = "https://oauth2.googleapis.com/token";
}
