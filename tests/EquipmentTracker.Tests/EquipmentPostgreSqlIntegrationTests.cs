using EquipmentTracker.Api.Contracts;
using EquipmentTracker.Api.Data;
using EquipmentTracker.Api.Domain;
using EquipmentTracker.Api.Modules.Assets;
using EquipmentTracker.Api.Modules.Maintenance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.PostgreSql;

namespace EquipmentTracker.Tests;

public sealed class EquipmentPostgreSqlIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder().WithImage("postgres:17-alpine").WithDatabase("equipment_test_db").WithUsername("postgres").WithPassword("test_password").Build();
    public async Task InitializeAsync() { await postgres.StartAsync(); await using var db = CreateDb(); await db.Database.EnsureCreatedAsync(); }
    public async Task DisposeAsync() => await postgres.DisposeAsync();
    private EquipmentDbContext CreateDb() => new(new DbContextOptionsBuilder<EquipmentDbContext>().UseNpgsql(postgres.GetConnectionString()).Options);

    [Fact]
    public async Task Lifecycle_CreateAssetAndMaintenancePersists()
    {
        await using var db = CreateDb();
        var registry = new AssetRegistryService(db, NullLogger<AssetRegistryService>.Instance);
        var maintenance = new MaintenanceService(db, NullLogger<MaintenanceService>.Instance);
        var roomA = (await registry.CreateLocationAsync(new("HQ", "Room 10", "Main office"), "test")).Value!;
        var roomB = (await registry.CreateLocationAsync(new("HQ", "Room 25", "Service desk"), "test")).Value!;
        var employee = (await registry.CreateEmployeeAsync(new("Dmitry Volkov", "IT Support", "d.volkov@example.local"), "test")).Value!;
        var asset = (await registry.CreateAssetAsync(new(EquipmentCategory.Computer, "INV-PG-100", "SN-PG-100", "ThinkPad", "{\"ramGb\":32}", roomA.Id, employee.Id), "test")).Value!;
        var record = await maintenance.RegisterMaintenanceAsync(asset.Id, new(MaintenanceType.Relocation, "Moved for diagnostics", 0m, "admin", roomB.Id, null, true), "test");
        Assert.True(record.IsSuccess);
        Assert.Equal(EquipmentStatus.InMaintenance, record.Value!.ResultingAssetStatus);
        Assert.Equal(roomB.Id, record.Value.LocationId);
        Assert.Equal(roomB.Id, (await registry.GetAssetByIdAsync(asset.Id))!.LocationId);
        Assert.Single(await maintenance.GetHistoryAsync(asset.Id));
    }
}
