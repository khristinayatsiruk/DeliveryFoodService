using FoodDelivery.Application.Common.Models;
using FoodDelivery.Application.Loyalty;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Customer")]
[Route("api/loyalty")]
public sealed class LoyaltyController : ControllerBase
{
    private readonly ILoyaltyService _loyalty;

    public LoyaltyController(ILoyaltyService loyalty)
    {
        _loyalty = loyalty;
    }

    [HttpGet]
    public async Task<ActionResult<LoyaltySummaryDto>> GetSummary(CancellationToken cancellationToken) =>
        Ok(await _loyalty.GetSummaryAsync(cancellationToken));

    [HttpGet("transactions")]
    public async Task<ActionResult<PagedResult<BonusTransactionDto>>> GetTransactions([FromQuery] PageRequest page, CancellationToken cancellationToken) =>
        Ok(await _loyalty.GetTransactionsAsync(page, cancellationToken));
}
