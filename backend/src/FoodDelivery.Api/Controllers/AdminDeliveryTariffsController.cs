using FoodDelivery.Application.Delivery;
using FoodDelivery.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/delivery-tariffs")]
public sealed class AdminDeliveryTariffsController : ControllerBase
{
    private readonly IDeliveryTariffService _tariffs;

    public AdminDeliveryTariffsController(IDeliveryTariffService tariffs)
    {
        _tariffs = tariffs;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<DeliveryTariffDto>> GetAll() => Ok(_tariffs.GetAll());

    [HttpPut("{deliveryType}")]
    public async Task<ActionResult<DeliveryTariffDto>> Update(DeliveryType deliveryType, UpdateDeliveryTariffRequest request, CancellationToken cancellationToken) =>
        Ok(await _tariffs.UpdateAsync(deliveryType, request, cancellationToken));
}
