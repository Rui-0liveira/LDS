namespace API.Models;

public class JwtSettings
{
    public string Key { get; set; } = "replace_this_with_a_long_secret_key";
    public string Issuer { get; set; } = "LDS";
    public string Audience { get; set; } = "LDSUsers";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}
