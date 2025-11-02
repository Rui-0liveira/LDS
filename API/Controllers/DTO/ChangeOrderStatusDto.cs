namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class ChangeOrderStatusDto
{
    [Required(ErrorMessage = "Status is required.")]
    [EnumDataType(typeof(OrderStatusEnum), ErrorMessage = "Invalid order status.")]
    public OrderStatusEnum Status { get; set; }
}