using System.Reflection.Metadata;

namespace API.Models;

public enum AdminRoleEnum { APP, EVENT }

public class Admin : User
{
    public AdminRoleEnum Role { get; set; }
}