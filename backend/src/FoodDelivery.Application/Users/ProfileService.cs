using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Users;

public sealed class ProfileService : IProfileService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUser _currentUser;

    public ProfileService(
        IUserRepository users,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ICurrentUser currentUser)
    {
        _users = users;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _currentUser = currentUser;
    }

    public async Task<UserDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var user = await LoadCurrentUserAsync(withAddresses: false, cancellationToken);
        return UserDto.From(user);
    }

    public async Task<UserDto> UpdateAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await LoadCurrentUserAsync(withAddresses: false, cancellationToken);

        user.FullName = request.FullName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return UserDto.From(user);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await LoadCurrentUserAsync(withAddresses: false, cancellationToken);

        if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new BadRequestException("Current password is incorrect.");
        }

        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AddressDto>> GetAddressesAsync(CancellationToken cancellationToken = default)
    {
        var user = await LoadCurrentUserAsync(withAddresses: true, cancellationToken);
        return user.Addresses
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.Label)
            .Select(AddressDto.From)
            .ToList();
    }

    public async Task<AddressDto> AddAddressAsync(AddressRequest request, CancellationToken cancellationToken = default)
    {
        var user = await LoadCurrentUserAsync(withAddresses: true, cancellationToken);

        var address = user.AddAddress(
            request.Label.Trim(),
            request.Street.Trim(),
            request.City.Trim(),
            request.Latitude,
            request.Longitude,
            request.IsDefault);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return AddressDto.From(address);
    }

    public async Task<AddressDto> UpdateAddressAsync(Guid addressId, AddressRequest request, CancellationToken cancellationToken = default)
    {
        var user = await LoadCurrentUserAsync(withAddresses: true, cancellationToken);
        var address = FindAddress(user, addressId);

        address.Label = request.Label.Trim();
        address.Street = request.Street.Trim();
        address.City = request.City.Trim();
        address.Latitude = request.Latitude;
        address.Longitude = request.Longitude;

        if (request.IsDefault)
        {
            user.SetDefaultAddress(address.Id);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return AddressDto.From(address);
    }

    public async Task DeleteAddressAsync(Guid addressId, CancellationToken cancellationToken = default)
    {
        var user = await LoadCurrentUserAsync(withAddresses: true, cancellationToken);

        if (!user.RemoveAddress(addressId))
        {
            throw new NotFoundException("Address not found.");
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<User> LoadCurrentUserAsync(bool withAddresses, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        var user = withAddresses
            ? await _users.GetWithAddressesAsync(_currentUser.Id, cancellationToken)
            : await _users.GetByIdAsync(_currentUser.Id, cancellationToken);

        return user ?? throw new NotFoundException("User not found.");
    }

    private static Address FindAddress(User user, Guid addressId) =>
        user.Addresses.FirstOrDefault(a => a.Id == addressId)
        ?? throw new NotFoundException("Address not found.");
}
