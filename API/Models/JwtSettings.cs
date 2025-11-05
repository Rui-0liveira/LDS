namespace API.Models;

/// <summary>
/// JWT settings model
/// </summary>
public class JwtSettings
{
    /// <summary>
    /// JWT secret key
    /// </summary>
    public string Key { get; set; } = "replace_this_with_a_long_secret_key";

    /// <summary>
    /// JWT issuer
    /// </summary>
    public string Issuer { get; set; } = "LDS";

    /// <summary>
    /// JWT audience
    /// </summary>
    public string Audience { get; set; } = "LDSUsers";

    /// <summary>
    /// Access token expiration time in minutes
    /// </summary>
    public int AccessTokenMinutes { get; set; } = 15;

    /// <summary>
    /// Refresh token expiration time in days
    /// </summary>
    public int RefreshTokenDays { get; set; } = 7;
}
