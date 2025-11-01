namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class ChangeOrderStatusDto
{
    [Required(ErrorMessage = "O status é obrigatório.")]
    [EnumDataType(typeof(OrderStatusEnum), ErrorMessage = "Status de pedido inválido.")]
    public OrderStatusEnum Status { get; set; }
}