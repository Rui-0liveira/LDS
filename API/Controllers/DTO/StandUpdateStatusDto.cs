namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class StandUpdateStatusDto
{
    [Required(ErrorMessage = "Status is required.")]
    [EnumDataType(typeof(StandStatusEnum), ErrorMessage = "Invalid stand status.")]
    public StandStatusEnum Status { get; set; }
}