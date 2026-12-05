using EquipmentTracker.Api.Contracts;
using EquipmentTracker.Api.Data;
using EquipmentTracker.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace EquipmentTracker.Api.Modules.Maintenance;

public sealed class MaintenanceService(EquipmentDbContext db, ILogger<MaintenanceService> logger) : IMaintenanceService
{
    public async Task<OperationResult<MaintenanceRecordDto>> RegisterMaintenanceAsync(Guid assetId, RegisterMaintenanceRequest request, string correlationId, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(request.Type))
            return OperationResult<MaintenanceRecordDto>.Failure("VALIDATION_ERROR", "Maintenance type is invalid.", 400);
        if (string.IsNullOrWhiteSpace(request.Description))
            return OperationResult<MaintenanceRecordDto>.Failure("VALIDATION_ERROR", "Maintenance description is required.", 400);
        if (request.Description.Trim().Length > 1000)
            return OperationResult<MaintenanceRecordDto>.Failure("VALIDATION_ERROR", "Maintenance description cannot exceed 1000 characters.", 400);
        if (request.Cost < 0)
            return OperationResult<MaintenanceRecordDto>.Failure("VALIDATION_ERROR", "Maintenance cost cannot be negative.", 400);
        if (request.PerformedBy?.Trim().Length > 150)
            return OperationResult<MaintenanceRecordDto>.Failure("VALIDATION_ERROR", "PerformedBy cannot exceed 150 characters.", 400);
        var asset = await db.Assets.FirstOrDefaultAsync(a => a.Id == assetId, ct);
        if (asset is null) return OperationResult<MaintenanceRecordDto>.Failure("ASSET_NOT_FOUND", $"Asset '{assetId}' was not found.", 404);
        if (asset.Status == EquipmentStatus.Decommissioned) return OperationResult<MaintenanceRecordDto>.Failure("INVALID_ASSET_STATE", "Cannot register maintenance for a decommissioned asset.", 409);
        if (request.NewLocationId is Guid loc && !await db.Locations.AnyAsync(l => l.Id == loc, ct)) return OperationResult<MaintenanceRecordDto>.Failure("LOCATION_NOT_FOUND", "Target location was not found.", 404);
        if (request.NewResponsibleEmployeeId is Guid emp && !await db.Employees.AnyAsync(e => e.Id == emp, ct)) return OperationResult<MaintenanceRecordDto>.Failure("EMPLOYEE_NOT_FOUND", "Target responsible employee was not found.", 404);
        var previousLocation = asset.LocationId;
        asset.LocationId = request.NewLocationId ?? asset.LocationId;
        asset.ResponsibleEmployeeId = request.NewResponsibleEmployeeId ?? asset.ResponsibleEmployeeId;
        asset.Status = request.MarkAsInMaintenance ? EquipmentStatus.InMaintenance : EquipmentStatus.InUse;
        asset.UpdatedAtUtc = DateTimeOffset.UtcNow;
        var record = new MaintenanceRecord { Id = Guid.NewGuid(), AssetId = asset.Id, Type = request.Type, Description = request.Description.Trim(), Cost = request.Cost, PerformedBy = string.IsNullOrWhiteSpace(request.PerformedBy) ? "system" : request.PerformedBy.Trim(), PreviousLocationId = previousLocation, NewLocationId = asset.LocationId, PerformedAtUtc = asset.UpdatedAtUtc };
        db.MaintenanceRecords.Add(record); await db.SaveChangesAsync(ct);
        logger.LogInformation("Maintenance recorded {RecordId} ({CorrelationId})", record.Id, correlationId);
        return OperationResult<MaintenanceRecordDto>.Success(Map(record, asset));
    }

    public async Task<IReadOnlyList<MaintenanceRecordDto>> GetHistoryAsync(Guid assetId, CancellationToken ct = default) =>
        await db.MaintenanceRecords.AsNoTracking().Where(r => r.AssetId == assetId).OrderByDescending(r => r.PerformedAtUtc)
            .Select(r => new MaintenanceRecordDto(r.Id, r.AssetId, r.Type, r.Description, r.Cost, r.PerformedBy, r.Asset == null ? EquipmentStatus.InUse : r.Asset.Status, r.NewLocationId ?? Guid.Empty, r.Asset == null ? Guid.Empty : r.Asset.ResponsibleEmployeeId, r.PerformedAtUtc)).ToListAsync(ct);

    private static MaintenanceRecordDto Map(MaintenanceRecord r, EquipmentAsset a) => new(r.Id, r.AssetId, r.Type, r.Description, r.Cost, r.PerformedBy, a.Status, a.LocationId, a.ResponsibleEmployeeId, r.PerformedAtUtc);
}
