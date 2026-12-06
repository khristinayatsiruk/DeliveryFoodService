using FoodDelivery.Application.Catalog;
using FoodDelivery.Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
public sealed class RestaurantsController : ControllerBase
{
    private readonly ICatalogService _catalogService;

    public RestaurantsController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<RestaurantSummaryDto>>> Search([FromQuery] RestaurantFilter filter, CancellationToken cancellationToken) =>
        Ok(await _catalogService.SearchAsync(filter with { RestaurantIds = null }, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RestaurantDetailsDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await _catalogService.GetDetailsAsync(id, cancellationToken));

    [HttpGet("{id:guid}/reviews")]
    public async Task<ActionResult<PagedResult<ReviewDto>>> GetReviews(Guid id, [FromQuery] PageRequest page, CancellationToken cancellationToken) =>
        Ok(await _catalogService.GetReviewsAsync(id, page, cancellationToken));

    [HttpPost("{id:guid}/reviews")]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ReviewDto>> AddReview(Guid id, CreateReviewRequest request, CancellationToken cancellationToken)
    {
        var review = await _catalogService.AddReviewAsync(id, request, cancellationToken);
        return CreatedAtAction(nameof(GetReviews), new { id }, review);
    }
}
