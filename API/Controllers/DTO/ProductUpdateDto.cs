namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for updating an existing product.
/// </summary>
public class ProductUpdateDto
{
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 256 characters.")]
    public string Name { get; set; } = null!;

    [StringLength(1000, ErrorMessage = "Description must not exceed 1000 characters.")]
    public string Description { get; set; } = null!;

    [Range(0.01, 10000, ErrorMessage = "Price must be between 0.01 and 10,000.")]
    public float Price { get; set; }

    [EnumDataType(typeof(ProductTypeEnum), ErrorMessage = "Invalid product type.")]
    public ProductTypeEnum ProductType { get; set; }
}