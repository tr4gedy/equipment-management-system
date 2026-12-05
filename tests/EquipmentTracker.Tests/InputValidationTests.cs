using EquipmentTracker.Api.Contracts;
using EquipmentTracker.Api.Data;
using EquipmentTracker.Api.Domain;
using EquipmentTracker.Api.Modules.Assets;
using EquipmentTracker.Api.Modules.Maintenance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EquipmentTracker.Tests;

public sealed class InputValidationTests
{
    private static EquipmentDbContext CreateDb() => new(new DbContextOptionsBuilder<EquipmentDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    [Fact]
    public async Task CreateAsset_WhenCategoryIsUndefined_ReturnsValidationError()
    {
        await using var db = CreateDb();
        var service = new AssetRegistryService(db, NullLogger<AssetRegistryService>.Instance);

        var result = await service.CreateAssetAsync(
            new((EquipmentCategory)999, "INV-1", "SN-1", "Model", "{}", Guid.NewGuid(), Guid.NewGuid()),
            "test");

        Assert.False(result.IsSuccess);
        Assert.Equal("VALIDATION_ERROR", result.Error?.Code);
        Assert.Equal(400, result.Error?.StatusCode);
    }

    [Fact]
    public async Task RegisterMaintenance_WhenTypeIsUndefined_ReturnsValidationError()
    {
        await using var db = CreateDb();
        var service = new MaintenanceService(db, NullLogger<MaintenanceService>.Instance);

        var result = await service.RegisterMaintenanceAsync(
            Guid.NewGuid(),
            new((MaintenanceType)999, "Inspection", null, "tester", null, null, false),
            "test");

        Assert.False(result.IsSuccess);
        Assert.Equal("VALIDATION_ERROR", result.Error?.Code);
        Assert.Equal(400, result.Error?.StatusCode);
    }
}
