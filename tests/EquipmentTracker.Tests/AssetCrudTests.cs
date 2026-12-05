using EquipmentTracker.Api.Contracts;
using EquipmentTracker.Api.Data;
using EquipmentTracker.Api.Domain;
using EquipmentTracker.Api.Modules.Assets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EquipmentTracker.Tests;

public sealed class AssetCrudTests
{
    private static EquipmentDbContext CreateDb() => new(new DbContextOptionsBuilder<EquipmentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task DeleteLocationAndEmployee_WhenAssigned_ReturnConflict()
    {
        await using var db = CreateDb();
        var service = new AssetRegistryService(db, NullLogger<AssetRegistryService>.Instance);
        var location = (await service.CreateLocationAsync(new("HQ", "101", null), "test")).Value!;
        var employee = (await service.CreateEmployeeAsync(new("Test User", "IT", "test@example.local"), "test")).Value!;
        await service.CreateAssetAsync(new(EquipmentCategory.Computer, "INV-CRUD", "SN-CRUD", "Test PC", "{}", location.Id, employee.Id), "test");

        var locationDelete = await service.DeleteLocationAsync(location.Id, "test");
        var employeeDelete = await service.DeleteEmployeeAsync(employee.Id, "test");

        Assert.False(locationDelete.IsSuccess);
        Assert.Equal("LOCATION_IN_USE", locationDelete.Error?.Code);
        Assert.Equal(409, locationDelete.Error?.StatusCode);
        Assert.False(employeeDelete.IsSuccess);
        Assert.Equal("EMPLOYEE_IN_USE", employeeDelete.Error?.Code);
        Assert.Equal(409, employeeDelete.Error?.StatusCode);
    }

    [Fact]
    public async Task UpdateAsset_ChangesStatusAndRejectsDuplicateInventory()
    {
        await using var db = CreateDb();
        var service = new AssetRegistryService(db, NullLogger<AssetRegistryService>.Instance);
        var location = (await service.CreateLocationAsync(new("HQ", "102", null), "test")).Value!;
        var employee = (await service.CreateEmployeeAsync(new("Another User", "IT", "another@example.local"), "test")).Value!;
        var first = (await service.CreateAssetAsync(new(EquipmentCategory.Computer, "INV-A", "SN-A", "PC A", "{}", location.Id, employee.Id), "test")).Value!;
        await service.CreateAssetAsync(new(EquipmentCategory.Peripheral, "INV-B", "SN-B", "PC B", "{}", location.Id, employee.Id), "test");

        var updated = await service.UpdateAssetAsync(first.Id, new(EquipmentCategory.Computer, EquipmentStatus.Available, "INV-A2", "SN-A2", "PC A updated", "{}", location.Id, employee.Id), "test");
        var duplicate = await service.UpdateAssetAsync(first.Id, new(EquipmentCategory.Computer, EquipmentStatus.Available, "INV-B", "SN-A2", "PC A", "{}", location.Id, employee.Id), "test");

        Assert.True(updated.IsSuccess);
        Assert.Equal(EquipmentStatus.Available, updated.Value!.Status);
        Assert.False(duplicate.IsSuccess);
        Assert.Equal("DUPLICATE_ASSET", duplicate.Error?.Code);
    }
}
