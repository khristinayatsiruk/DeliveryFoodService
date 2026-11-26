using FoodDelivery.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile")]
public sealed class ProfileController : ControllerBase
{
    private readonly IProfileService _profileService;

    public ProfileController(IProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet]
    public async Task<ActionResult<UserDto>> Get(CancellationToken cancellationToken) =>
        Ok(await _profileService.GetAsync(cancellationToken));

    [HttpPut]
    public async Task<ActionResult<UserDto>> Update(UpdateProfileRequest request, CancellationToken cancellationToken) =>
        Ok(await _profileService.UpdateAsync(request, cancellationToken));

    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await _profileService.ChangePasswordAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("addresses")]
    public async Task<ActionResult<IReadOnlyList<AddressDto>>> GetAddresses(CancellationToken cancellationToken) =>
        Ok(await _profileService.GetAddressesAsync(cancellationToken));

    [HttpPost("addresses")]
    [ProducesResponseType<AddressDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AddressDto>> AddAddress(AddressRequest request, CancellationToken cancellationToken)
    {
        var address = await _profileService.AddAddressAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAddresses), null, address);
    }

    [HttpPut("addresses/{id:guid}")]
    public async Task<ActionResult<AddressDto>> UpdateAddress(Guid id, AddressRequest request, CancellationToken cancellationToken) =>
        Ok(await _profileService.UpdateAddressAsync(id, request, cancellationToken));

    [HttpDelete("addresses/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAddress(Guid id, CancellationToken cancellationToken)
    {
        await _profileService.DeleteAddressAsync(id, cancellationToken);
        return NoContent();
    }
}
