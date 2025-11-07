namespace API.Models;

/// <summary>
/// Product type enumeration
/// </summary>
public enum ProductTypeEnum { FOOD, DRINK, ALCOHOL, OTHER }

/// <summary>
/// Product model
/// </summary>
public class Product
{
    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Product name
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Product description
    /// </summary>
    public string Description { get; set; } = null!;

    /// <summary>
    /// Product price
    /// </summary>
    public float Price { get; set; }

    /// <summary>
    /// Indicates if the product is active
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Product type
    /// </summary>
    public ProductTypeEnum ProductType { get; set; }

    /// <summary>
    /// Associated Stand identifier
    /// </summary>
    public Guid StandId { get; set; }

    /// <summary>
    /// Associated Stand
    /// </summary>
    public Stand Stand { get; set; } = null!;
}
