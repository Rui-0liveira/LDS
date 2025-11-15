using Microsoft.AspNetCore.Authorization;
namespace API.Authorization;

/// <summary>
/// Authorization requirement that checks for matching IDAdmin in route and JWT claim.
/// </summary>
public class AdminIdMatchRequirement : IAuthorizationRequirement
{
    /// <summary>
    /// Name of the route parameter to check for matching IDAdmin.
    /// </summary>
    public string RouteParameterName { get; }

    /// <summary>
    /// Constructor for AdminIdMatchRequirement.
    /// </summary>
    /// <param name="routeParameterName"></param>
    public AdminIdMatchRequirement(string routeParameterName)
    {
        RouteParameterName = routeParameterName;
    }
}
