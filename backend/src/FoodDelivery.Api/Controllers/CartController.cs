using FoodDelivery.Application.Cart;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Customer")]
[Route("api/cart")]
public sealed class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    [HttpGet]
    public async Task<ActionResult<CartDto>> Get(CancellationToken cancellationToken) =>
        Ok(await _cartService.GetAsync(cancellationToken));

    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> AddItem(AddCartItemRequest request, CancellationToken cancellationToken) =>
        Ok(await _cartService.AddItemAsync(request, cancellationToken));

    [HttpPut("items/{id:guid}")]
    public async Task<ActionResult<CartDto>> UpdateItem(Guid id, UpdateCartItemRequest request, CancellationToken cancellationToken) =>
        Ok(await _cartService.UpdateItemAsync(id, request, cancellationToken));

    [HttpDelete("items/{id:guid}")]
    public async Task<ActionResult<CartDto>> RemoveItem(Guid id, CancellationToken cancellationToken) =>
        Ok(await _cartService.RemoveItemAsync(id, cancellationToken));

    [HttpPost("from-order/{orderId:guid}")]
    public async Task<ActionResult<RepeatToCartResult>> RepeatOrder(Guid orderId, CancellationToken cancellationToken) =>
        Ok(await _cartService.RepeatOrderAsync(orderId, cancellationToken));

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Clear(CancellationToken cancellationToken)
    {
        await _cartService.ClearAsync(cancellationToken);
        return NoContent();
    }
}
