namespace FoodDelivery.Application.Users;

public interface IProfileService
{
    Task<UserDto> GetAsync(CancellationToken cancellationToken = default);
    Task<UserDto> UpdateAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AddressDto>> GetAddressesAsync(CancellationToken cancellationToken = default);
    Task<AddressDto> AddAddressAsync(AddressRequest request, CancellationToken cancellationToken = default);
    Task<AddressDto> UpdateAddressAsync(Guid addressId, AddressRequest request, CancellationToken cancellationToken = default);
    Task DeleteAddressAsync(Guid addressId, CancellationToken cancellationToken = default);
}
