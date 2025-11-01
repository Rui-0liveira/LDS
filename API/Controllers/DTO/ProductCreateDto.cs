namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class ProductCreateDto
{
    [Required(ErrorMessage = "O nome do produto é obrigatório.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 256 caracteres.")]
    [UniqueProductName]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "A descrição é obrigatória.")]
    [StringLength(1000, ErrorMessage = "A descrição não pode exceder 1000 caracteres.")]
    public string Description { get; set; } = null!;

    [Range(0.01, 10000, ErrorMessage = "O preço deve estar entre 0,01 e 10.000.")]
    public float Price { get; set; }

    [Required(ErrorMessage = "O tipo de produto é obrigatório.")]
    [EnumDataType(typeof(ProductTypeEnum), ErrorMessage = "Tipo de produto inválido.")]
    public ProductTypeEnum ProductType { get; set; }
}
