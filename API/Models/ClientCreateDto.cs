namespace API.Models;

public class ClientCreateDto
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string Age { get; set; } = null!;
}