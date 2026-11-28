using FoodDelivery.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Route("api/cuisines")]
public sealed class CuisinesController : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<string>> GetAll() => Ok(Enum.GetNames<Cuisine>());
}
