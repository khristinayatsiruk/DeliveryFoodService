using FoodDelivery.Application.Catalog;
using FoodDelivery.Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/restaurants")]
public sealed class AdminRestaurantsController : ControllerBase
{
    private readonly IAdminCatalogService _adminCatalog;

    public AdminRestaurantsController(IAdminCatalogService adminCatalog)
    {
        _adminCatalog = adminCatalog;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<RestaurantSummaryDto>>> Search([FromQuery] RestaurantFilter filter, CancellationToken cancellationToken) =>
        Ok(await _adminCatalog.SearchAsync(filter with { RestaurantIds = null }, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RestaurantDetailsDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await _adminCatalog.GetDetailsAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType<RestaurantDetailsDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<RestaurantDetailsDto>> Create(RestaurantRequest request, CancellationToken cancellationToken)
    {
        var restaurant = await _adminCatalog.CreateRestaurantAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = restaurant.Id }, restaurant);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RestaurantDetailsDto>> Update(Guid id, RestaurantRequest request, CancellationToken cancellationToken) =>
        Ok(await _adminCatalog.UpdateRestaurantAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await _adminCatalog.DeactivateRestaurantAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/categories")]
    [ProducesResponseType<MenuCategoryDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<MenuCategoryDto>> CreateCategory(Guid id, MenuCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await _adminCatalog.CreateCategoryAsync(id, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id }, category);
    }

    [HttpPut("{id:guid}/categories/{categoryId:guid}")]
    public async Task<ActionResult<MenuCategoryDto>> UpdateCategory(Guid id, Guid categoryId, MenuCategoryRequest request, CancellationToken cancellationToken) =>
        Ok(await _adminCatalog.UpdateCategoryAsync(id, categoryId, request, cancellationToken));

    [HttpDelete("{id:guid}/categories/{categoryId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCategory(Guid id, Guid categoryId, CancellationToken cancellationToken)
    {
        await _adminCatalog.DeleteCategoryAsync(id, categoryId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/dishes")]
    [ProducesResponseType<DishDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<DishDto>> CreateDish(Guid id, DishRequest request, CancellationToken cancellationToken)
    {
        var dish = await _adminCatalog.CreateDishAsync(id, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id }, dish);
    }
}
