using FoodDelivery.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/dishes")]
public sealed class AdminDishesController : ControllerBase
{
    private readonly IAdminCatalogService _adminCatalog;

    public AdminDishesController(IAdminCatalogService adminCatalog)
    {
        _adminCatalog = adminCatalog;
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DishDto>> Update(Guid id, DishRequest request, CancellationToken cancellationToken) =>
        Ok(await _adminCatalog.UpdateDishAsync(id, request, cancellationToken));

    [HttpPatch("{id:guid}/availability")]
    public async Task<ActionResult<DishDto>> SetAvailability(Guid id, DishAvailabilityRequest request, CancellationToken cancellationToken) =>
        Ok(await _adminCatalog.SetDishAvailabilityAsync(id, request.IsAvailable, cancellationToken));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _adminCatalog.DeleteDishAsync(id, cancellationToken);
        return NoContent();
    }
}
