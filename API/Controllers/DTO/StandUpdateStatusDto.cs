namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for updating the status of a stand.
/// </summary>
public class StandUpdateStatusDto
{
    /// <summary>
    /// The new status of the stand.
    /// </summary>
    [Required(ErrorMessage = "Status is required.")]
    [EnumDataType(typeof(StandStatusEnum), ErrorMessage = "Invalid stand status.")]
    public StandStatusEnum Status { get; set; }
}