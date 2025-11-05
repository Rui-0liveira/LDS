namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for changing the status of an order.
/// </summary>
public class ChangeOrderStatusDto
{
    /// <summary>
    /// The new status of the order.
    /// </summary>
    [Required(ErrorMessage = "Status is required.")]
    [EnumDataType(typeof(OrderStatusEnum), ErrorMessage = "Invalid order status.")]
    public OrderStatusEnum Status { get; set; }
}