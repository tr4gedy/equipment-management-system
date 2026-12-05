using EquipmentTracker.Api.Domain;

namespace EquipmentTracker.Api.Contracts;

public sealed record CreateLocationRequest(string Building, string Room, string? Description);
public sealed record UpdateLocationRequest(string Building, string Room, string? Description);
public sealed record LocationDto(Guid Id, string Building, string Room, string? Description);
public sealed record CreateEmployeeRequest(string FullName, string Department, string Email);
public sealed record UpdateEmployeeRequest(string FullName, string Department, string Email);
public sealed record EmployeeDto(Guid Id, string FullName, string Department, string Email);
public sealed record CreateAssetRequest(EquipmentCategory Category, string InventoryNumber, string SerialNumber, string ModelName, string? SpecificationsJson, Guid LocationId, Guid ResponsibleEmployeeId);
public sealed record UpdateAssetRequest(EquipmentCategory Category, EquipmentStatus Status, string InventoryNumber, string SerialNumber, string ModelName, string? SpecificationsJson, Guid LocationId, Guid ResponsibleEmployeeId);
public sealed record AssetDto(Guid Id, EquipmentCategory Category, EquipmentStatus Status, string InventoryNumber, string SerialNumber, string ModelName, string SpecificationsJson, Guid LocationId, string LocationLabel, Guid ResponsibleEmployeeId, string ResponsibleEmployeeName, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
public sealed record RegisterMaintenanceRequest(MaintenanceType Type, string Description, decimal? Cost, string PerformedBy, Guid? NewLocationId, Guid? NewResponsibleEmployeeId, bool MarkAsInMaintenance);
public sealed record MaintenanceRecordDto(Guid Id, Guid AssetId, MaintenanceType Type, string Description, decimal? Cost, string PerformedBy, EquipmentStatus ResultingAssetStatus, Guid LocationId, Guid ResponsibleEmployeeId, DateTimeOffset PerformedAtUtc);
public sealed record ApiError(string Code, string Message, int StatusCode);
public sealed record OperationResult<T>(bool IsSuccess, T? Value, ApiError? Error)
{
    public static OperationResult<T> Success(T value) => new(true, value, null);
    public static OperationResult<T> Failure(string code, string message, int statusCode) => new(false, default, new(code, message, statusCode));
}

public interface IAssetRegistryService
{
    Task<IReadOnlyList<LocationDto>> GetLocationsAsync(CancellationToken ct = default);
    Task<OperationResult<LocationDto>> CreateLocationAsync(CreateLocationRequest request, string correlationId, CancellationToken ct = default);
    Task<OperationResult<LocationDto>> UpdateLocationAsync(Guid id, UpdateLocationRequest request, string correlationId, CancellationToken ct = default);
    Task<OperationResult<bool>> DeleteLocationAsync(Guid id, string correlationId, CancellationToken ct = default);
    Task<IReadOnlyList<EmployeeDto>> GetEmployeesAsync(CancellationToken ct = default);
    Task<OperationResult<EmployeeDto>> CreateEmployeeAsync(CreateEmployeeRequest request, string correlationId, CancellationToken ct = default);
    Task<OperationResult<EmployeeDto>> UpdateEmployeeAsync(Guid id, UpdateEmployeeRequest request, string correlationId, CancellationToken ct = default);
    Task<OperationResult<bool>> DeleteEmployeeAsync(Guid id, string correlationId, CancellationToken ct = default);
    Task<OperationResult<AssetDto>> CreateAssetAsync(CreateAssetRequest request, string correlationId, CancellationToken ct = default);
    Task<OperationResult<AssetDto>> UpdateAssetAsync(Guid id, UpdateAssetRequest request, string correlationId, CancellationToken ct = default);
    Task<OperationResult<bool>> DeleteAssetAsync(Guid id, string correlationId, CancellationToken ct = default);
    Task<IReadOnlyList<AssetDto>> GetAssetsAsync(EquipmentCategory? category, EquipmentStatus? status, CancellationToken ct = default);
    Task<AssetDto?> GetAssetByIdAsync(Guid id, CancellationToken ct = default);
}

public interface IMaintenanceService
{
    Task<OperationResult<MaintenanceRecordDto>> RegisterMaintenanceAsync(Guid assetId, RegisterMaintenanceRequest request, string correlationId, CancellationToken ct = default);
    Task<IReadOnlyList<MaintenanceRecordDto>> GetHistoryAsync(Guid assetId, CancellationToken ct = default);
}
