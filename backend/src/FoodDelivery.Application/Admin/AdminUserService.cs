using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Common.Models;
using FoodDelivery.Application.Notifications;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Admin;

public interface IAdminUserService
{
    Task<PagedResult<AdminUserDto>> SearchAsync(AdminUserFilter filter, CancellationToken cancellationToken = default);
    Task<AdminUserDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<AdminUserDto> SetLoyaltyCardAsync(Guid userId, LoyaltyCardType card, CancellationToken cancellationToken = default);
    Task<AdminUserDto> AdjustBonusAsync(Guid userId, AdjustBonusRequest request, CancellationToken cancellationToken = default);
}

public sealed class AdminUserService : IAdminUserService
{
    private static readonly IReadOnlyDictionary<LoyaltyCardType, string> CardNames = new Dictionary<LoyaltyCardType, string>
    {
        [LoyaltyCardType.Standard] = "стандартну",
        [LoyaltyCardType.Regular] = "картку постійного клієнта",
        [LoyaltyCardType.Premium] = "преміум-картку"
    };

    private readonly IAdminQueries _queries;
    private readonly IUserRepository _users;
    private readonly IBonusTransactionRepository _transactions;
    private readonly INotificationSender _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public AdminUserService(
        IAdminQueries queries,
        IUserRepository users,
        IBonusTransactionRepository transactions,
        INotificationSender notifications,
        IUnitOfWork unitOfWork)
    {
        _queries = queries;
        _users = users;
        _transactions = transactions;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public Task<PagedResult<AdminUserDto>> SearchAsync(AdminUserFilter filter, CancellationToken cancellationToken = default) =>
        _queries.SearchUsersAsync(filter, cancellationToken);

    public async Task<AdminUserDto> GetAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await _queries.GetUserAsync(userId, cancellationToken) ?? throw new NotFoundException("User not found.");

    public async Task<AdminUserDto> SetLoyaltyCardAsync(Guid userId, LoyaltyCardType card, CancellationToken cancellationToken = default)
    {
        var user = await LoadCustomerAsync(userId, cancellationToken);
        if (user.LoyaltyCard != card)
        {
            user.LoyaltyCard = card;
            await _notifications.SendAsync(user.Id, NotificationType.Bonus,
                $"Адміністратор встановив вам {CardNames[card]}.", null, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await GetAsync(user.Id, cancellationToken);
    }

    public async Task<AdminUserDto> AdjustBonusAsync(Guid userId, AdjustBonusRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Amount == 0)
        {
            throw new BadRequestException("Amount must not be zero.");
        }

        var user = await LoadCustomerAsync(userId, cancellationToken);
        if (user.BonusBalance + request.Amount < 0)
        {
            throw new BadRequestException("Bonus balance cannot become negative.");
        }

        user.BonusBalance += request.Amount;
        _transactions.Add(new BonusTransaction
        {
            UserId = user.Id,
            Amount = Math.Abs(request.Amount),
            Type = request.Amount > 0 ? BonusTransactionType.Accrual : BonusTransactionType.Redemption
        });

        var verb = request.Amount > 0 ? "Нараховано" : "Списано";
        await _notifications.SendAsync(user.Id, NotificationType.Bonus,
            $"{verb} {Math.Abs(request.Amount):0} бонусів: {request.Reason.Trim()}. Баланс: {user.BonusBalance:0}.", null, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(user.Id, cancellationToken);
    }

    private async Task<User> LoadCustomerAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        return user.Role == UserRole.Customer
            ? user
            : throw new BadRequestException("Loyalty program is available only for customers.");
    }
}
