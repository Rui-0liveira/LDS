namespace API.Models;

/// <summary>
/// Data Transfer Object for authentication response containing access and refresh tokens.
/// </summary>
public class AuthResponseDto
{
    /// <summary>
    /// Access token for authenticated requests.
    /// </summary>
    public string Access { get; set; } = null!;

    /// <summary>
    /// Refresh token for obtaining new access tokens.
    /// </summary>
    public string Refresh { get; set; } = null!;
}
