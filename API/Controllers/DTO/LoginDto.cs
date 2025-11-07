namespace API.Models;

/// <summary>
/// Data Transfer Object for user login.
/// </summary>
public class LoginDto
{
    /// <summary>
    /// The email of the user.
    /// </summary>
    public string Email { get; set; } = null!;
    
    /// <summary>
    /// The password of the user.
    /// </summary>
    public string Password { get; set; } = null!;
}
