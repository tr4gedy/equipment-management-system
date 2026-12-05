using EquipmentTracker.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace EquipmentTracker.Api.Data;

public sealed class EquipmentDbContext(DbContextOptions<EquipmentDbContext> options) : DbContext(options)
{
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EquipmentAsset> Assets => Set<EquipmentAsset>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Location>(e =>
        {
            e.ToTable("locations"); e.HasKey(x => x.Id);
            e.Property(x => x.Building).HasMaxLength(100).IsRequired();
            e.Property(x => x.Room).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(300);
        });
        modelBuilder.Entity<Employee>(e =>
        {
            e.ToTable("employees"); e.HasKey(x => x.Id);
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Department).HasMaxLength(150).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
        });
        modelBuilder.Entity<EquipmentAsset>(e =>
        {
            e.ToTable("equipment_assets"); e.HasKey(x => x.Id);
            e.Property(x => x.InventoryNumber).HasMaxLength(100).IsRequired();
            e.Property(x => x.SerialNumber).HasMaxLength(120).IsRequired();
            e.Property(x => x.ModelName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Specifications).HasColumnType("jsonb").IsRequired();
            e.HasIndex(x => x.InventoryNumber).IsUnique(); e.HasIndex(x => x.SerialNumber).IsUnique();
            e.HasOne(x => x.Location).WithMany(x => x.Assets).HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ResponsibleEmployee).WithMany(x => x.ResponsibleAssets).HasForeignKey(x => x.ResponsibleEmployeeId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MaintenanceRecord>(e =>
        {
            e.ToTable("maintenance_records"); e.HasKey(x => x.Id);
            e.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Cost).HasColumnType("numeric(12,2)");
            e.Property(x => x.PerformedBy).HasMaxLength(150).IsRequired();
            e.HasOne(x => x.Asset).WithMany(x => x.MaintenanceHistory).HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
