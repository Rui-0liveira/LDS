using System.Reflection.Metadata;
namespace API.Models;

/// <summary>
/// Admin role enumeration
/// </summary>
public enum AdminRoleEnum { APP, EVENT }

/// <summary>
/// Admin model
/// </summary>
public class Admin : User
{
    /// <summary>
    /// Admin role
    /// </summary>
    public AdminRoleEnum Role { get; set; }
}