using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace API.Authorization;

/// <summary>
/// Authorization handler that checks if the IDAdmin claim in the JWT matches the route parameter.
/// </summary>
public class AdminIdMatchHandler : AuthorizationHandler<AdminIdMatchRequirement>
{
    /// <summary>
    /// HTTP context accessor to retrieve route data.
    /// </summary>
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Logger for logging authorization process details.
    /// </summary>
    private readonly ILogger<AdminIdMatchHandler> _logger;

    /// <summary>
    /// Constructor for AdminIdMatchHandler.
    /// </summary>
    /// <param name="httpContextAccessor"></param>
    /// <param name="logger"></param>
    public AdminIdMatchHandler(IHttpContextAccessor httpContextAccessor, ILogger<AdminIdMatchHandler> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    /// <summary>
    /// Handles the authorization requirement.
    /// </summary>
    /// <param name="context"></param>
    /// <param name="requirement"></param>
    /// <returns></returns>
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminIdMatchRequirement requirement)
    {
        // Get IDAdmin claim from JWT
        var idAdminClaim = context.User.Claims.FirstOrDefault(c => c.Type == "IDAdmin");

        // Try to get role from multiple possible claim types
        var roleClaim = context.User.Claims.FirstOrDefault(c =>
            c.Type == "role" ||
            c.Type == System.Security.Claims.ClaimTypes.Role ||
            c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role");

        _logger.LogInformation($"[AUTH] Checking requirement for route param: {requirement.RouteParameterName}");
        _logger.LogInformation($"[AUTH] User role: {roleClaim?.Value ?? "NONE"}");
        _logger.LogInformation($"[AUTH] IDAdmin claim: {idAdminClaim?.Value ?? "NONE"}");
        _logger.LogInformation($"[AUTH] All claims: {string.Join(", ", context.User.Claims.Select(c => $"{c.Type}={c.Value}"))}");

        if (idAdminClaim == null)
        {
            _logger.LogWarning("[AUTH] No IDAdmin claim found in token");
            return Task.CompletedTask;
        }

        // Get route parameter value
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            _logger.LogWarning("[AUTH] HttpContext is null");
            return Task.CompletedTask;
        }

        var routeData = httpContext.GetRouteData();
        if (!routeData.Values.TryGetValue(requirement.RouteParameterName, out var routeValue))
        {
            _logger.LogWarning($"[AUTH] Route parameter '{requirement.RouteParameterName}' not found in route data");
            return Task.CompletedTask;
        }

        var routeIdString = routeValue?.ToString();
        if (string.IsNullOrWhiteSpace(routeIdString))
        {
            _logger.LogWarning("[AUTH] Route ID is empty");
            return Task.CompletedTask;
        }

        _logger.LogInformation($"[AUTH] Route ID from URL: {routeIdString}");

        // For stand endpoints: Stand user must access their own standId
        if (requirement.RouteParameterName == "standId")
        {
            // Only Stand role can access stand endpoints with matching IDAdmin
            if (roleClaim?.Value == "Stand" &&
                idAdminClaim.Value.Equals(routeIdString, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("[AUTH] ✓ Stand authorization succeeded");
                context.Succeed(requirement);
            }
            else
            {
                _logger.LogWarning($"[AUTH] ✗ Stand authorization failed - Role: {roleClaim?.Value}, Match: {idAdminClaim.Value.Equals(routeIdString, StringComparison.OrdinalIgnoreCase)}");
            }
        }
        // For event endpoints: Event user must access their own eventId
        else if (requirement.RouteParameterName == "eventId")
        {
            // Only Event role can access event endpoints with matching IDAdmin
            if (roleClaim?.Value == "Event" &&
                idAdminClaim.Value.Equals(routeIdString, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("[AUTH] ✓ Event authorization succeeded");
                context.Succeed(requirement);
            }
            else
            {
                _logger.LogWarning($"[AUTH] ✗ Event authorization failed - Role: {roleClaim?.Value}, Match: {idAdminClaim.Value.Equals(routeIdString, StringComparison.OrdinalIgnoreCase)}");
            }
        }

        return Task.CompletedTask;
    }
}
