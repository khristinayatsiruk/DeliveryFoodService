using FoodDelivery.Application.Delivery.Couriers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/couriers")]
public sealed class AdminCouriersController : ControllerBase
{
    private readonly ICourierService _couriers;

    public AdminCouriersController(ICourierService couriers)
    {
        _couriers = couriers;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CourierDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _couriers.GetAllAsync(cancellationToken));

    [HttpPost]
    [ProducesResponseType<CourierDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CourierDto>> Create(CreateCourierRequest request, CancellationToken cancellationToken)
    {
        var courier = await _couriers.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAll), null, courier);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CourierDto>> Update(Guid id, UpdateCourierRequest request, CancellationToken cancellationToken) =>
        Ok(await _couriers.UpdateAsync(id, request, cancellationToken));
}
