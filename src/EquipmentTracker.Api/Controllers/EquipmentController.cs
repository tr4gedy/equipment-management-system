using EquipmentTracker.Api.Contracts;
using EquipmentTracker.Api.Domain;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentTracker.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class EquipmentController(IAssetRegistryService assets, IMaintenanceService maintenance) : ControllerBase
{
    private string CorrelationId => Request.Headers.TryGetValue("X-Correlation-Id", out var value) && !string.IsNullOrWhiteSpace(value) ? value.ToString() : HttpContext.TraceIdentifier;

    [HttpGet("locations")]
    public async Task<ActionResult<IReadOnlyList<LocationDto>>> GetLocations(CancellationToken ct) => Ok(await assets.GetLocationsAsync(ct));

    [HttpPost("locations")]
    public async Task<IActionResult> CreateLocation(CreateLocationRequest request, CancellationToken ct)
    {
        var result = await assets.CreateLocationAsync(request, CorrelationId, ct);
        return result.IsSuccess ? CreatedAtAction(nameof(GetLocations), result.Value) : Failure(result.Error!);
    }

    [HttpPut("locations/{id:guid}")]
    public async Task<IActionResult> UpdateLocation(Guid id, UpdateLocationRequest request, CancellationToken ct)
    {
        var result = await assets.UpdateLocationAsync(id, request, CorrelationId, ct);
        return result.IsSuccess ? Ok(result.Value) : Failure(result.Error!);
    }

    [HttpDelete("locations/{id:guid}")]
    public async Task<IActionResult> DeleteLocation(Guid id, CancellationToken ct)
    {
        var result = await assets.DeleteLocationAsync(id, CorrelationId, ct);
        return result.IsSuccess ? NoContent() : Failure(result.Error!);
    }

    [HttpGet("employees")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetEmployees(CancellationToken ct) => Ok(await assets.GetEmployeesAsync(ct));

    [HttpPost("employees")]
    public async Task<IActionResult> CreateEmployee(CreateEmployeeRequest request, CancellationToken ct)
    {
        var result = await assets.CreateEmployeeAsync(request, CorrelationId, ct);
        return result.IsSuccess ? CreatedAtAction(nameof(GetEmployees), result.Value) : Failure(result.Error!);
    }

    [HttpPut("employees/{id:guid}")]
    public async Task<IActionResult> UpdateEmployee(Guid id, UpdateEmployeeRequest request, CancellationToken ct)
    {
        var result = await assets.UpdateEmployeeAsync(id, request, CorrelationId, ct);
        return result.IsSuccess ? Ok(result.Value) : Failure(result.Error!);
    }

    [HttpDelete("employees/{id:guid}")]
    public async Task<IActionResult> DeleteEmployee(Guid id, CancellationToken ct)
    {
        var result = await assets.DeleteEmployeeAsync(id, CorrelationId, ct);
        return result.IsSuccess ? NoContent() : Failure(result.Error!);
    }

    [HttpPost("assets")]
    public async Task<IActionResult> CreateAsset(CreateAssetRequest request, CancellationToken ct)
    {
        var result = await assets.CreateAssetAsync(request, CorrelationId, ct);
        return result.IsSuccess ? CreatedAtAction(nameof(GetAssetById), new { id = result.Value!.Id }, result.Value) : Failure(result.Error!);
    }

    [HttpPut("assets/{id:guid}")]
    public async Task<IActionResult> UpdateAsset(Guid id, UpdateAssetRequest request, CancellationToken ct)
    {
        var result = await assets.UpdateAssetAsync(id, request, CorrelationId, ct);
        return result.IsSuccess ? Ok(result.Value) : Failure(result.Error!);
    }

    [HttpDelete("assets/{id:guid}")]
    public async Task<IActionResult> DeleteAsset(Guid id, CancellationToken ct)
    {
        var result = await assets.DeleteAssetAsync(id, CorrelationId, ct);
        return result.IsSuccess ? NoContent() : Failure(result.Error!);
    }

    [HttpGet("assets")]
    public async Task<ActionResult<IReadOnlyList<AssetDto>>> GetAssets([FromQuery] EquipmentCategory? category, [FromQuery] EquipmentStatus? status, CancellationToken ct) => Ok(await assets.GetAssetsAsync(category, status, ct));

    [HttpGet("assets/{id:guid}")]
    public async Task<ActionResult<AssetDto>> GetAssetById(Guid id, CancellationToken ct)
    {
        var result = await assets.GetAssetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("assets/{id:guid}/maintenance")]
    public async Task<IActionResult> RegisterMaintenance(Guid id, RegisterMaintenanceRequest request, CancellationToken ct)
    {
        var result = await maintenance.RegisterMaintenanceAsync(id, request, CorrelationId, ct);
        return result.IsSuccess ? CreatedAtAction(nameof(GetMaintenanceHistory), new { id }, result.Value) : Failure(result.Error!);
    }

    [HttpGet("assets/{id:guid}/maintenance")]
    public async Task<ActionResult<IReadOnlyList<MaintenanceRecordDto>>> GetMaintenanceHistory(Guid id, CancellationToken ct) => Ok(await maintenance.GetHistoryAsync(id, ct));

    private ObjectResult Failure(ApiError error) => Problem(title: error.Code, detail: error.Message, statusCode: error.StatusCode);
}
