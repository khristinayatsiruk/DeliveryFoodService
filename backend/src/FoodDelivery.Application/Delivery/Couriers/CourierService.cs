using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Delivery.Tracking;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery.Couriers;

public interface ICourierService
{
    Task<IReadOnlyList<CourierDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CourierDto> CreateAsync(CreateCourierRequest request, CancellationToken cancellationToken = default);
    Task<CourierDto> UpdateAsync(Guid id, UpdateCourierRequest request, CancellationToken cancellationToken = default);
}

public sealed class CourierService : ICourierService
{
    private static readonly (double Latitude, double Longitude) DefaultPosition = (49.8419, 24.0315);

    private readonly ICourierRepository _couriers;
    private readonly IUserRepository _users;
    private readonly ITrackingQueries _queries;
    private readonly IActiveDeliveryRegistry _registry;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public CourierService(
        ICourierRepository couriers,
        IUserRepository users,
        ITrackingQueries queries,
        IActiveDeliveryRegistry registry,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork)
    {
        _couriers = couriers;
        _users = users;
        _queries = queries;
        _registry = registry;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CourierDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await _queries.GetCouriersAsync(cancellationToken)).Select(WithLivePosition).ToList();

    public async Task<CourierDto> CreateAsync(CreateCourierRequest request, CancellationToken cancellationToken = default)
    {
        var email = User.NormalizeEmail(request.Email);
        if (await _users.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("A user with this email already exists.");
        }

        var user = new User
        {
            Email = email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            FullName = request.FullName.Trim(),
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            Role = UserRole.Courier
        };

        var courier = new Courier
        {
            UserId = user.Id,
            Vehicle = request.Vehicle,
            CurrentLatitude = request.Latitude ?? DefaultPosition.Latitude,
            CurrentLongitude = request.Longitude ?? DefaultPosition.Longitude
        };

        _users.Add(user);
        _couriers.Add(courier);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(courier.Id, cancellationToken);
    }

    public async Task<CourierDto> UpdateAsync(Guid id, UpdateCourierRequest request, CancellationToken cancellationToken = default)
    {
        var courier = await _couriers.GetAsync(id, cancellationToken)
            ?? throw new NotFoundException("Courier not found.");
        var user = await _users.GetByIdAsync(courier.UserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        var busy = _registry.FindByCourier(courier.Id) is not null;
        if (busy && request.IsAvailable != courier.IsAvailable)
        {
            throw new ConflictException("Courier availability cannot be changed during a delivery.");
        }

        user.FullName = request.FullName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        courier.Vehicle = request.Vehicle;
        courier.IsAvailable = busy ? courier.IsAvailable : request.IsAvailable;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(courier.Id, cancellationToken);
    }

    private async Task<CourierDto> GetAsync(Guid id, CancellationToken cancellationToken) =>
        WithLivePosition(await _queries.GetCourierAsync(id, cancellationToken)
            ?? throw new NotFoundException("Courier not found."));

    private CourierDto WithLivePosition(CourierDto courier)
    {
        if (_registry.FindByCourier(courier.Id) is not { } delivery)
        {
            return courier;
        }

        var position = delivery.CurrentPosition;
        return courier with { Latitude = position.Latitude, Longitude = position.Longitude, ActiveOrderId = delivery.OrderId };
    }
}
