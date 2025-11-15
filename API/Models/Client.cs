using System.Reflection.Metadata;
namespace API.Models;

/// <summary>
/// Client model
/// </summary>
public class Client : User
{
    /// <summary>
    /// Client age
    /// </summary>
    public int Age { get; set; }
}