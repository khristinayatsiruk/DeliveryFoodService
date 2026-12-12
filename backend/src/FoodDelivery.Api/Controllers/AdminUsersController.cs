using FoodDelivery.Application.Admin;
using FoodDelivery.Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public sealed class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _users;
    private readonly IAdminDashboardService _dashboard;

    public AdminUsersController(IAdminUserService users, IAdminDashboardService dashboard)
    {
        _users = users;
        _dashboard = dashboard;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<AdminDashboardDto>> GetDashboard(CancellationToken cancellationToken) =>
        Ok(await _dashboard.GetAsync(cancellationToken));

    [HttpGet("users")]
    public async Task<ActionResult<PagedResult<AdminUserDto>>> Search([FromQuery] AdminUserFilter filter, CancellationToken cancellationToken) =>
        Ok(await _users.SearchAsync(filter, cancellationToken));

    [HttpGet("users/{id:guid}")]
    public async Task<ActionResult<AdminUserDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await _users.GetAsync(id, cancellationToken));

    [HttpPut("users/{id:guid}/loyalty-card")]
    public async Task<ActionResult<AdminUserDto>> SetLoyaltyCard(Guid id, SetLoyaltyCardRequest request, CancellationToken cancellationToken) =>
        Ok(await _users.SetLoyaltyCardAsync(id, request.Card, cancellationToken));

    [HttpPost("users/{id:guid}/bonus")]
    public async Task<ActionResult<AdminUserDto>> AdjustBonus(Guid id, AdjustBonusRequest request, CancellationToken cancellationToken) =>
        Ok(await _users.AdjustBonusAsync(id, request, cancellationToken));
}
