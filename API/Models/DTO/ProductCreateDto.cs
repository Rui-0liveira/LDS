namespace API.Models;

public class ProductCreateDto
{
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public float Price { get; set; }
    public bool IsActive { get; set; }
    public ProductTypeEnum ProductType { get; set; }
}
