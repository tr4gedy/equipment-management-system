namespace EquipmentTracker.Api.Domain;

public enum EquipmentCategory { Computer = 1, Component = 2, Peripheral = 3 }
public enum EquipmentStatus { Available = 1, InUse = 2, InMaintenance = 3, Decommissioned = 4 }
public enum MaintenanceType { Inspection = 1, Repair = 2, ComponentSwap = 3, Relocation = 4 }

public sealed class Location
{
    public Guid Id { get; set; }
    public string Building { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<EquipmentAsset> Assets { get; set; } = [];
}

public sealed class Employee
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<EquipmentAsset> ResponsibleAssets { get; set; } = [];
}

public sealed class EquipmentAsset
{
    public Guid Id { get; set; }
    public EquipmentCategory Category { get; set; }
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Available;
    public string InventoryNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string Specifications { get; set; } = "{}";
    public Guid LocationId { get; set; }
    public Location? Location { get; set; }
    public Guid ResponsibleEmployeeId { get; set; }
    public Employee? ResponsibleEmployee { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public List<MaintenanceRecord> MaintenanceHistory { get; set; } = [];
}

public sealed class MaintenanceRecord
{
    public Guid Id { get; set; }
    public Guid AssetId { get; set; }
    public EquipmentAsset? Asset { get; set; }
    public MaintenanceType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal? Cost { get; set; }
    public string PerformedBy { get; set; } = string.Empty;
    public Guid? PreviousLocationId { get; set; }
    public Guid? NewLocationId { get; set; }
    public DateTimeOffset PerformedAtUtc { get; set; }
}
