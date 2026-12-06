using FoodDelivery.Application.Cabinet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Customer")]
[Route("api/cabinet")]
public sealed class CabinetController : ControllerBase
{
    private readonly ICabinetService _cabinet;

    public CabinetController(ICabinetService cabinet)
    {
        _cabinet = cabinet;
    }

    [HttpGet]
    public async Task<ActionResult<CabinetOverviewDto>> GetOverview(CancellationToken cancellationToken) =>
        Ok(await _cabinet.GetOverviewAsync(cancellationToken));
}
