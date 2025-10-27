namespace API.Models;

public class StandEditDto
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
    public StandTypeEnum? Type { get; set; }
}
