using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Infrastructure.Auth;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? UserId => _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    
    public string? Username => _httpContextAccessor.HttpContext?.User?.FindFirst("preferred_username")?.Value 
                              ?? _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Name)?.Value;
                              
    public string? Role => _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value 
                          ?? _httpContextAccessor.HttpContext?.User?.FindFirst("role")?.Value;
}
