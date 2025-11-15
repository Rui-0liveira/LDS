namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for editing a stand.
/// </summary>
public class StandEditDto
{
    /// <summary>
    /// The name of the stand owner.
    /// </summary>
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 256 characters.")]
    public string? Name { get; set; }

    /// <summary>
    /// The email of the stand owner.
    /// </summary>
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Email must be between 2 and 256 characters.")]
    [UniqueEmail]
    public string? Email { get; set; }

    /// <summary>
    /// The password for the stand owner account.
    /// </summary>
    [StringLength(256, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 256 characters.")]
    public string? Password { get; set; }

    /// <summary>
    /// The type of the stand.
    /// </summary>
    [EnumDataType(typeof(StandTypeEnum), ErrorMessage = "Invalid stand type.")]
    public StandTypeEnum? Type { get; set; }
}
