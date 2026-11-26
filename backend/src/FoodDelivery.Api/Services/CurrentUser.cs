using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Infrastructure.Security;

namespace FoodDelivery.Api.Services;

public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public Guid Id => Guid.TryParse(FindClaim(JwtClaimNames.Subject), out var id) ? id : Guid.Empty;

    public UserRole Role => Enum.TryParse<UserRole>(FindClaim(JwtClaimNames.Role), out var role) ? role : UserRole.Customer;

    private string? FindClaim(string type) => _httpContextAccessor.HttpContext?.User.FindFirst(type)?.Value;
}
