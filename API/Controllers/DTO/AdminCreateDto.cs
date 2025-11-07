namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for creating an admin.
/// </summary>
public class AdminCreateDto
{
    /// <summary>
    /// The unique identifier of the admin (optional).
    /// </summary>
    public Guid? Id { get; set; }

    /// <summary>
    /// The name of the admin.
    /// </summary>
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(256, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 256 characters.")]
    public string Name { get; set; } = null!;

    /// <summary>
    /// The email of the admin.
    /// </summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(256, MinimumLength = 1, ErrorMessage = "Email must be between 1 and 256 characters.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    /// <summary>
    /// The password of the admin.
    /// </summary>
    [Required(ErrorMessage = "Password is required.")]
    [StringLength(256, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 256 characters.")]
    public string Password { get; set; } = null!;

    /// <summary>
    /// The role of the admin (APP or EVENT).
    /// </summary>
    [Required(ErrorMessage = "Role is required.")]
    [RegularExpression("^(APP|EVENT)$", ErrorMessage = "Role must be 'APP' or 'EVENT'.")]
    public string Role { get; set; } = null!;
}