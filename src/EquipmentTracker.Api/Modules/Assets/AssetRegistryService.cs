using EquipmentTracker.Api.Contracts;
using EquipmentTracker.Api.Data;
using EquipmentTracker.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace EquipmentTracker.Api.Modules.Assets;

public sealed class AssetRegistryService(EquipmentDbContext db, ILogger<AssetRegistryService> logger) : IAssetRegistryService
{
    public async Task<OperationResult<LocationDto>> CreateLocationAsync(CreateLocationRequest request, string correlationId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Building) || string.IsNullOrWhiteSpace(request.Room))
            return OperationResult<LocationDto>.Failure("VALIDATION_ERROR", "Building and Room are required.", 400);
        var location = new Location { Id = Guid.NewGuid(), Building = request.Building.Trim(), Room = request.Room.Trim(), Description = Normalize(request.Description) };
        db.Locations.Add(location);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Created location {LocationId} ({CorrelationId})", location.Id, correlationId);
        return OperationResult<LocationDto>.Success(Map(location));
    }

    public async Task<OperationResult<LocationDto>> UpdateLocationAsync(Guid id, UpdateLocationRequest request, string correlationId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Building) || string.IsNullOrWhiteSpace(request.Room))
            return OperationResult<LocationDto>.Failure("VALIDATION_ERROR", "Building and Room are required.", 400);
        var location = await db.Locations.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (location is null) return OperationResult<LocationDto>.Failure("LOCATION_NOT_FOUND", "Location not found.", 404);
        location.Building = request.Building.Trim();
        location.Room = request.Room.Trim();
        location.Description = Normalize(request.Description);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Updated location {LocationId} ({CorrelationId})", id, correlationId);
        return OperationResult<LocationDto>.Success(Map(location));
    }

    public async Task<OperationResult<bool>> DeleteLocationAsync(Guid id, string correlationId, CancellationToken ct = default)
    {
        var location = await db.Locations.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (location is null) return OperationResult<bool>.Failure("LOCATION_NOT_FOUND", "Location not found.", 404);
        if (await db.Assets.AnyAsync(a => a.LocationId == id, ct))
            return OperationResult<bool>.Failure("LOCATION_IN_USE", "Cannot delete location while equipment assets are assigned to it.", 409);
        db.Locations.Remove(location);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Deleted location {LocationId} ({CorrelationId})", id, correlationId);
        return OperationResult<bool>.Success(true);
    }

    public async Task<IReadOnlyList<LocationDto>> GetLocationsAsync(CancellationToken ct = default) =>
        await db.Locations.AsNoTracking().OrderBy(l => l.Building).ThenBy(l => l.Room)
            .Select(l => new LocationDto(l.Id, l.Building, l.Room, l.Description)).ToListAsync(ct);

    public async Task<OperationResult<EmployeeDto>> CreateEmployeeAsync(CreateEmployeeRequest request, string correlationId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Email))
            return OperationResult<EmployeeDto>.Failure("VALIDATION_ERROR", "FullName and Email are required.", 400);
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Employees.AnyAsync(e => e.Email == email, ct))
            return OperationResult<EmployeeDto>.Failure("DUPLICATE_EMAIL", "Employee with this email already exists.", 409);
        var employee = new Employee { Id = Guid.NewGuid(), FullName = request.FullName.Trim(), Department = string.IsNullOrWhiteSpace(request.Department) ? "General" : request.Department.Trim(), Email = email };
        db.Employees.Add(employee);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Created employee {EmployeeId} ({CorrelationId})", employee.Id, correlationId);
        return OperationResult<EmployeeDto>.Success(Map(employee));
    }

    public async Task<OperationResult<EmployeeDto>> UpdateEmployeeAsync(Guid id, UpdateEmployeeRequest request, string correlationId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Email))
            return OperationResult<EmployeeDto>.Failure("VALIDATION_ERROR", "FullName and Email are required.", 400);
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (employee is null) return OperationResult<EmployeeDto>.Failure("EMPLOYEE_NOT_FOUND", "Employee not found.", 404);
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Employees.AnyAsync(e => e.Id != id && e.Email == email, ct))
            return OperationResult<EmployeeDto>.Failure("DUPLICATE_EMAIL", "Email is already used by another employee.", 409);
        employee.FullName = request.FullName.Trim();
        employee.Department = string.IsNullOrWhiteSpace(request.Department) ? "General" : request.Department.Trim();
        employee.Email = email;
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Updated employee {EmployeeId} ({CorrelationId})", id, correlationId);
        return OperationResult<EmployeeDto>.Success(Map(employee));
    }

    public async Task<OperationResult<bool>> DeleteEmployeeAsync(Guid id, string correlationId, CancellationToken ct = default)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (employee is null) return OperationResult<bool>.Failure("EMPLOYEE_NOT_FOUND", "Employee not found.", 404);
        if (await db.Assets.AnyAsync(a => a.ResponsibleEmployeeId == id, ct))
            return OperationResult<bool>.Failure("EMPLOYEE_IN_USE", "Cannot delete employee while equipment assets are assigned to them.", 409);
        db.Employees.Remove(employee);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Deleted employee {EmployeeId} ({CorrelationId})", id, correlationId);
        return OperationResult<bool>.Success(true);
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetEmployeesAsync(CancellationToken ct = default) =>
        await db.Employees.AsNoTracking().OrderBy(e => e.FullName)
            .Select(e => new EmployeeDto(e.Id, e.FullName, e.Department, e.Email)).ToListAsync(ct);

    public async Task<OperationResult<AssetDto>> CreateAssetAsync(CreateAssetRequest request, string correlationId, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(request.Category))
            return OperationResult<AssetDto>.Failure("VALIDATION_ERROR", "Equipment category is invalid.", 400);
        if (string.IsNullOrWhiteSpace(request.InventoryNumber) || string.IsNullOrWhiteSpace(request.SerialNumber) || string.IsNullOrWhiteSpace(request.ModelName))
            return OperationResult<AssetDto>.Failure("VALIDATION_ERROR", "InventoryNumber, SerialNumber, and ModelName are required.", 400);
        if (request.InventoryNumber.Trim().Length > 100 || request.SerialNumber.Trim().Length > 120 || request.ModelName.Trim().Length > 200)
            return OperationResult<AssetDto>.Failure("VALIDATION_ERROR", "InventoryNumber, SerialNumber, or ModelName exceeds the allowed length.", 400);
        var inventory = request.InventoryNumber.Trim();
        var serial = request.SerialNumber.Trim();
        if (await db.Assets.AnyAsync(a => a.InventoryNumber == inventory || a.SerialNumber == serial, ct))
            return OperationResult<AssetDto>.Failure("DUPLICATE_ASSET", "Asset with the same inventoryNumber or serialNumber already exists.", 409);
        var location = await db.Locations.FindAsync([request.LocationId], ct);
        if (location is null) return OperationResult<AssetDto>.Failure("LOCATION_NOT_FOUND", "Specified location does not exist.", 404);
        var employee = await db.Employees.FindAsync([request.ResponsibleEmployeeId], ct);
        if (employee is null) return OperationResult<AssetDto>.Failure("EMPLOYEE_NOT_FOUND", "Specified responsible employee does not exist.", 404);
        var now = DateTimeOffset.UtcNow;
        var asset = new EquipmentAsset { Id = Guid.NewGuid(), Category = request.Category, Status = EquipmentStatus.InUse, InventoryNumber = inventory, SerialNumber = serial, ModelName = request.ModelName.Trim(), Specifications = string.IsNullOrWhiteSpace(request.SpecificationsJson) ? "{}" : request.SpecificationsJson.Trim(), LocationId = location.Id, Location = location, ResponsibleEmployeeId = employee.Id, ResponsibleEmployee = employee, CreatedAtUtc = now, UpdatedAtUtc = now };
        db.Assets.Add(asset);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Registered asset {AssetId} ({CorrelationId})", asset.Id, correlationId);
        return OperationResult<AssetDto>.Success(Map(asset));
    }

    public async Task<OperationResult<AssetDto>> UpdateAssetAsync(Guid id, UpdateAssetRequest request, string correlationId, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(request.Category) || !Enum.IsDefined(request.Status))
            return OperationResult<AssetDto>.Failure("VALIDATION_ERROR", "Equipment category or status is invalid.", 400);
        if (string.IsNullOrWhiteSpace(request.InventoryNumber) || string.IsNullOrWhiteSpace(request.SerialNumber) || string.IsNullOrWhiteSpace(request.ModelName))
            return OperationResult<AssetDto>.Failure("VALIDATION_ERROR", "InventoryNumber, SerialNumber, and ModelName are required.", 400);
        if (request.InventoryNumber.Trim().Length > 100 || request.SerialNumber.Trim().Length > 120 || request.ModelName.Trim().Length > 200)
            return OperationResult<AssetDto>.Failure("VALIDATION_ERROR", "InventoryNumber, SerialNumber, or ModelName exceeds the allowed length.", 400);
        var asset = await db.Assets.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (asset is null) return OperationResult<AssetDto>.Failure("ASSET_NOT_FOUND", "Asset not found.", 404);
        var inventory = request.InventoryNumber.Trim();
        var serial = request.SerialNumber.Trim();
        if (await db.Assets.AnyAsync(a => a.Id != id && (a.InventoryNumber == inventory || a.SerialNumber == serial), ct))
            return OperationResult<AssetDto>.Failure("DUPLICATE_ASSET", "Another asset already uses this inventoryNumber or serialNumber.", 409);
        var location = await db.Locations.FirstOrDefaultAsync(l => l.Id == request.LocationId, ct);
        if (location is null) return OperationResult<AssetDto>.Failure("LOCATION_NOT_FOUND", "Specified location does not exist.", 404);
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == request.ResponsibleEmployeeId, ct);
        if (employee is null) return OperationResult<AssetDto>.Failure("EMPLOYEE_NOT_FOUND", "Specified responsible employee does not exist.", 404);
        asset.Category = request.Category;
        asset.Status = request.Status;
        asset.InventoryNumber = inventory;
        asset.SerialNumber = serial;
        asset.ModelName = request.ModelName.Trim();
        asset.Specifications = string.IsNullOrWhiteSpace(request.SpecificationsJson) ? "{}" : request.SpecificationsJson.Trim();
        asset.LocationId = location.Id;
        asset.ResponsibleEmployeeId = employee.Id;
        asset.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Updated asset {AssetId} ({CorrelationId})", id, correlationId);
        return OperationResult<AssetDto>.Success(Map(asset));
    }

    public async Task<OperationResult<bool>> DeleteAssetAsync(Guid id, string correlationId, CancellationToken ct = default)
    {
        var asset = await db.Assets.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (asset is null) return OperationResult<bool>.Failure("ASSET_NOT_FOUND", "Asset not found.", 404);
        db.Assets.Remove(asset);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Deleted asset {AssetId} ({CorrelationId})", id, correlationId);
        return OperationResult<bool>.Success(true);
    }

    public async Task<IReadOnlyList<AssetDto>> GetAssetsAsync(EquipmentCategory? category, EquipmentStatus? status, CancellationToken ct = default)
    {
        var query = db.Assets.AsNoTracking().Include(a => a.Location).Include(a => a.ResponsibleEmployee).AsQueryable();
        if (category.HasValue) query = query.Where(a => a.Category == category.Value);
        if (status.HasValue) query = query.Where(a => a.Status == status.Value);
        return (await query.OrderBy(a => a.InventoryNumber).ToListAsync(ct)).Select(Map).ToList();
    }

    public async Task<AssetDto?> GetAssetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var asset = await db.Assets.AsNoTracking().Include(a => a.Location).Include(a => a.ResponsibleEmployee).FirstOrDefaultAsync(a => a.Id == id, ct);
        return asset is null ? null : Map(asset);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static LocationDto Map(Location l) => new(l.Id, l.Building, l.Room, l.Description);
    private static EmployeeDto Map(Employee e) => new(e.Id, e.FullName, e.Department, e.Email);
    private static AssetDto Map(EquipmentAsset a) => new(a.Id, a.Category, a.Status, a.InventoryNumber, a.SerialNumber, a.ModelName, a.Specifications, a.LocationId, a.Location is null ? string.Empty : $"{a.Location.Building} / {a.Location.Room}", a.ResponsibleEmployeeId, a.ResponsibleEmployee?.FullName ?? string.Empty, a.CreatedAtUtc, a.UpdatedAtUtc);
}
