using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Common.Abstractions;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid Id { get; }
    UserRole Role { get; }
}
