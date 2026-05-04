namespace Database_Final.Server.Configuration;

public sealed class DevAuthSettings
{
    public const string SectionName = "DevAuth";

    public bool AllowHeaderFallback { get; init; } = true;

    public int DefaultUserId { get; init; } = 0;

    public int DefaultBusinessId { get; init; } = 0;

    public string DefaultEmail { get; init; } = string.Empty;
}
