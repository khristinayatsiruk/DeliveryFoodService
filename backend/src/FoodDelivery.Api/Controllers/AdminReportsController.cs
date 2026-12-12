using FoodDelivery.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/reports")]
public sealed class AdminReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public AdminReportsController(IReportService reports)
    {
        _reports = reports;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<ReportDescriptor>> GetAvailable() => Ok(_reports.GetAvailable());

    [HttpGet("{code}")]
    public async Task<ActionResult<ReportDto>> Generate(string code, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken) =>
        Ok(await _reports.GenerateAsync(code, from, to, cancellationToken));

    [HttpGet("{code}/csv")]
    public async Task<IActionResult> ExportCsv(string code, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken)
    {
        var file = await _reports.ExportCsvAsync(code, from, to, cancellationToken);
        return File(file.Content, "text/csv; charset=utf-8", file.FileName);
    }
}
