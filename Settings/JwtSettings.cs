namespace SmartCare.API.Settings;

public class JwtSettings
{
    public const string RoleClaimType = "role";

    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public int ExpirationMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 14;
}
