using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace API.Authorization;

public class AdminIdMatchHandler : AuthorizationHandler<AdminIdMatchRequirement>
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AdminIdMatchHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminIdMatchRequirement requirement)
    {
        // Get IDAdmin claim from JWT
        var idAdminClaim = context.User.Claims.FirstOrDefault(c => c.Type == "IDAdmin");
        if (idAdminClaim == null)
        {
            // No IDAdmin claim means user cannot access this resource
            return Task.CompletedTask;
        }

        // Get route parameter value
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            return Task.CompletedTask;
        }

        var routeData = httpContext.GetRouteData();
        if (!routeData.Values.TryGetValue(requirement.RouteParameterName, out var routeValue))
        {
            // No route parameter found, fail authorization
            return Task.CompletedTask;
        }

        var routeIdString = routeValue?.ToString();
        if (string.IsNullOrWhiteSpace(routeIdString))
        {
            return Task.CompletedTask;
        }

        // Get the user's role
        var roleClaim = context.User.Claims.FirstOrDefault(c => c.Type == "role");
        
        // For stand endpoints: Stand user must access their own standId
        if (requirement.RouteParameterName == "standId")
        {
            // Only Stand role can access stand endpoints with matching IDAdmin
            if (roleClaim?.Value == "Stand" && 
                idAdminClaim.Value.Equals(routeIdString, StringComparison.OrdinalIgnoreCase))
            {
                context.Succeed(requirement);
            }
        }
        // For event endpoints: Event user must access their own eventId
        else if (requirement.RouteParameterName == "eventId")
        {
            // Only Event role can access event endpoints with matching IDAdmin
            if (roleClaim?.Value == "Event" && 
                idAdminClaim.Value.Equals(routeIdString, StringComparison.OrdinalIgnoreCase))
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}
