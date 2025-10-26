using System;

namespace API.Models;

public class RefreshToken
{
    public Guid Id { get; set; }
    public string Token { get; set; } = null!;
    public Guid UserId { get; set; }
    public string? UserType { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool Revoked { get; set; }
}
