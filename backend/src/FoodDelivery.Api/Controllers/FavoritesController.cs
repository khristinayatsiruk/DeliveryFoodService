using FoodDelivery.Application.Catalog;
using FoodDelivery.Application.Favorites;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Customer")]
[Route("api/favorites")]
public sealed class FavoritesController : ControllerBase
{
    private readonly IFavoritesService _favorites;

    public FavoritesController(IFavoritesService favorites)
    {
        _favorites = favorites;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RestaurantSummaryDto>>> Get(CancellationToken cancellationToken) =>
        Ok(await _favorites.GetAsync(cancellationToken));

    [HttpGet("ids")]
    public async Task<ActionResult<IReadOnlyList<Guid>>> GetIds(CancellationToken cancellationToken) =>
        Ok(await _favorites.GetIdsAsync(cancellationToken));

    [HttpPut("{restaurantId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Add(Guid restaurantId, CancellationToken cancellationToken)
    {
        await _favorites.AddAsync(restaurantId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{restaurantId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remove(Guid restaurantId, CancellationToken cancellationToken)
    {
        await _favorites.RemoveAsync(restaurantId, cancellationToken);
        return NoContent();
    }
}
