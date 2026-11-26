using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Common.Abstractions;

public interface IJwtTokenGenerator
{
    AccessToken Generate(User user);
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);
