namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for creating a new product.
/// </summary>
public class ProductCreateDto
{
    /// <summary>
    /// The name of the product.
    /// </summary>
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 256 characters.")]
    public string Name { get; set; } = null!;

    /// <summary>
    /// The description of the product.
    /// </summary>
    [Required(ErrorMessage = "Description is required.")]
    [StringLength(1000, ErrorMessage = "Description must not exceed 1000 characters.")]
    public string Description { get; set; } = null!;

    /// <summary>
    /// The price of the product.
    /// </summary>
    [Required(ErrorMessage = "Price is required.")]
    [Range(0.01, 10000, ErrorMessage = "Price must be between 0.01 and 10,000.")]
    public float Price { get; set; }

    /// <summary>
    /// The type of the product.
    /// </summary>
    [Required(ErrorMessage = "Product type is required.")]
    [EnumDataType(typeof(ProductTypeEnum), ErrorMessage = "Invalid product type.")]
    public ProductTypeEnum ProductType { get; set; }
}
