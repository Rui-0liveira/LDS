using Microsoft.AspNetCore.Authorization;

namespace API.Authorization;

public class AdminIdMatchRequirement : IAuthorizationRequirement
{
    public string RouteParameterName { get; }

    public AdminIdMatchRequirement(string routeParameterName)
    {
        RouteParameterName = routeParameterName;
    }
}
