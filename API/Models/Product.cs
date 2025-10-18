namespace API.Models;

public enum ProductTypeEnum { FOOD, DRINK, ALCOHOL, OTHER }

public class Product
{
    public Guid Id { get; set; }
    public string Name  { get; set; } = null!;
    public string Description { get; set; } = null!;
    public float Price { get; set; }
    public bool IsActive { get; set; }
    public ProductTypeEnum ProductType { get; set; }

    public Guid StandId { get; set; }
    public Stand Stand { get; set; } = null!;
}
