using EquipmentTracker.Api.Contracts;
using EquipmentTracker.Api.Data;
using EquipmentTracker.Api.Domain;
using EquipmentTracker.Api.Modules.Assets;
using EquipmentTracker.Api.Modules.Maintenance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EquipmentTracker.Tests;

public sealed class AssetRegistryUnitTests
{
    private static EquipmentDbContext CreateDb() => new(new DbContextOptionsBuilder<EquipmentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task CreateAsset_WhenInventoryNumberDuplicates_Returns409()
    {
        await using var db = CreateDb();
        var service = new AssetRegistryService(db, NullLogger<AssetRegistryService>.Instance);
        var location = (await service.CreateLocationAsync(new("Main", "101", null), "unit")).Value!;
        var employee = (await service.CreateEmployeeAsync(new("Ivan Petrov", "IT", "ivan@example.local"), "unit")).Value!;
        var first = await service.CreateAssetAsync(new(EquipmentCategory.Computer, "INV-1", "SN-1", "Desktop", "{}", location.Id, employee.Id), "unit");
        var duplicate = await service.CreateAssetAsync(new(EquipmentCategory.Peripheral, "INV-1", "SN-2", "Monitor", "{}", location.Id, employee.Id), "unit");
        Assert.True(first.IsSuccess);
        Assert.False(duplicate.IsSuccess);
        Assert.Equal("DUPLICATE_ASSET", duplicate.Error?.Code);
        Assert.Equal(409, duplicate.Error?.StatusCode);
    }

    [Fact]
    public async Task RegisterMaintenance_WhenAssetDecommissioned_Returns409()
    {
        await using var db = CreateDb();
        var registry = new AssetRegistryService(db, NullLogger<AssetRegistryService>.Instance);
        var maintenance = new MaintenanceService(db, NullLogger<MaintenanceService>.Instance);
        var location = (await registry.CreateLocationAsync(new("Main", "202", null), "unit")).Value!;
        var employee = (await registry.CreateEmployeeAsync(new("Anna Smirnova", "Ops", "anna@example.local"), "unit")).Value!;
        var asset = (await registry.CreateAssetAsync(new(EquipmentCategory.Component, "INV-2", "SN-2", "SSD", "{}", location.Id, employee.Id), "unit")).Value!;
        var entity = await db.Assets.FirstAsync(a => a.Id == asset.Id);
        entity.Status = EquipmentStatus.Decommissioned;
        await db.SaveChangesAsync();
        var result = await maintenance.RegisterMaintenanceAsync(asset.Id, new(MaintenanceType.Repair, "Repair attempt", 100m, "admin", null, null, false), "unit");
        Assert.False(result.IsSuccess);
        Assert.Equal("INVALID_ASSET_STATE", result.Error?.Code);
        Assert.Equal(409, result.Error?.StatusCode);
    }
}
