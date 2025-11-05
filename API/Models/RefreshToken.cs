namespace API.Models;

/// <summary>
/// Refresh token model
/// </summary>
public class RefreshToken
{
    /// <summary>
    /// Refresh token identifier
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Refresh token string
    /// </summary>
    public string Token { get; set; } = null!;

    /// <summary>
    /// Associated User identifier
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// User type (e.g., "Client", "Admin")
    /// </summary>
    public string? UserType { get; set; }

    /// <summary>
    /// Token expiration date and time
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Indicates if the token has been revoked
    /// </summary>
    public bool Revoked { get; set; }
}
