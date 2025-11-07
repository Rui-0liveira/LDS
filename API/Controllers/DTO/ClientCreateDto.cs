namespace API.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for creating a new client.
/// </summary>
public class ClientCreateDto
{
    /// <summary>
    /// The name of the client.
    /// </summary>
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 256 characters.")]
    public string Name { get; set; } = null!;

    /// <summary>
    /// The email of the client.
    /// </summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(256, ErrorMessage = "Email must be at most 256 characters.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    /// <summary>
    /// The password for the client account.
    /// </summary>
    [Required(ErrorMessage = "Password is required.")]
    [StringLength(256, ErrorMessage = "Password must be at most 256 characters.")]
    public string Password { get; set; } = null!;

    /// <summary>
    /// The age of the client.
    /// </summary>
    [Required(ErrorMessage = "Age is required.")]
    [Range(12, 100, ErrorMessage = "Age must be between 12 and 100.")]
    public int Age { get; set; }  
}