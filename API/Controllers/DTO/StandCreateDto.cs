namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for creating a new stand.
/// </summary>
public class StandCreateDto
{
    /// <summary>
    /// The type of the stand.
    /// </summary>
    [Required(ErrorMessage = "Type is required.")]
    [EnumDataType(typeof(StandTypeEnum), ErrorMessage = "Invalid stand type.")]
    public StandTypeEnum Type { get; set; }

    /// <summary>
    /// The location latitude of the stand.
    /// </summary>
    [Required(ErrorMessage = "Location (latitude) is required.")]
    public double Location_Lat { get; set; }

    /// <summary>
    /// The location longitude of the stand.
    /// </summary>
    [Required(ErrorMessage = "Location (longitude) is required.")]
    public double Location_Lng { get; set; }

    /// <summary>
    /// The name of the stand owner.
    /// </summary>
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 256 characters.")]
    public string Name { get; set; } = null!;

    /// <summary>
    /// The email of the stand owner.
    /// </summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Email must be between 2 and 256 characters.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    /// <summary>
    /// The password for the stand owner account.
    /// </summary>
    [Required(ErrorMessage = "Password is required.")]
    [StringLength(256, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 256 characters.")]
    public string Password { get; set; } = null!;
}
