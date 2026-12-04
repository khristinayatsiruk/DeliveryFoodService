using FoodDelivery.Infrastructure.Security;
using Microsoft.AspNetCore.SignalR;

namespace FoodDelivery.Api.Hubs;

public sealed class SubjectUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User?.FindFirst(JwtClaimNames.Subject)?.Value;
}
