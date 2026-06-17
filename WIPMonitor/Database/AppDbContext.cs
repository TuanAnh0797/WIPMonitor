using System;
using Microsoft.EntityFrameworkCore;
using WIPMonitor.Models.Database;
using WIPMonitor.Models.Enums;

namespace WIPMonitor.Database;

public class AppDbContext : DbContext
{
    // ===== Tài khoản =====
    public DbSet<User> Users => Set<User>();
    public DbSet<RememberUser> RememberUser => Set<RememberUser>();

    // ===== Cấu hình line / station =====
    public DbSet<LineSetting> Lines => Set<LineSetting>();
    public DbSet<StationSetting> Stations => Set<StationSetting>();

    // ===== Master & tồn =====
    public DbSet<DoorCabinetMap> DoorCabinetMaps => Set<DoorCabinetMap>();
    public DbSet<Stock> Stocks => Set<Stock>();

    // ===== Cấu hình chung =====
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ===== USER =====
        modelBuilder.Entity<User>().HasKey(e => e.UserID);
        modelBuilder.Entity<RememberUser>().HasKey(e => e.Id);

        // ===== LINE =====
        modelBuilder.Entity<LineSetting>().HasKey(e => e.Id);
        modelBuilder.Entity<LineSetting>()
            .HasIndex(e => e.DisplayOrder)
            .HasDatabaseName("IX_Line_DisplayOrder");

        // ===== STATION =====
        modelBuilder.Entity<StationSetting>().HasKey(e => e.Id);

        // Quan hệ Line 1 - N Station, xóa line thì xóa luôn station
        modelBuilder.Entity<StationSetting>()
            .HasOne(s => s.Line)
            .WithMany(l => l.Stations)
            .HasForeignKey(s => s.LineId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StationSetting>()
            .HasIndex(e => e.LineId)
            .HasDatabaseName("IX_Station_LineId");

        // ===== DOOR-CABINET MAP =====
        modelBuilder.Entity<DoorCabinetMap>().HasKey(e => e.Id);
        modelBuilder.Entity<DoorCabinetMap>()
            .Property(e => e.CabinetModel).HasMaxLength(100);
        // Mỗi model cabinet chỉ có 1 dòng master (10 cột door bên trong)
        modelBuilder.Entity<DoorCabinetMap>()
            .HasIndex(e => e.CabinetModel)
            .IsUnique()
            .HasDatabaseName("IX_DoorCabinetMap_Cabinet");

        // ===== STOCK =====
        modelBuilder.Entity<Stock>().HasKey(e => e.Id);

        // Serial duy nhất toàn hệ thống
        modelBuilder.Entity<Stock>()
            .HasIndex(e => e.Serial)
            .IsUnique()
            .HasDatabaseName("IX_Stock_Serial");

        // Index phục vụ tính tồn theo line + loại + trạng thái
        modelBuilder.Entity<Stock>()
            .HasIndex(e => new { e.SourceLineId, e.ProductType, e.Status })
            .HasDatabaseName("IX_Stock_Line_Type_Status");

        modelBuilder.Entity<Stock>()
            .HasIndex(e => e.Model)
            .HasDatabaseName("IX_Stock_Model");

        // ===== APPSETTING =====
        modelBuilder.Entity<AppSetting>().HasKey(e => e.Key);
        modelBuilder.Entity<AppSetting>().HasData(
            new AppSetting { Key = "MaxFontSize", Value = "48" },
            new AppSetting { Key = "TimeFontSize", Value = "9" },
            new AppSetting { Key = "CabinetPageDefault", Value = "10" },
            new AppSetting { Key = "SerialRatio", Value = "7" },
            new AppSetting { Key = "ModelRatio", Value = "3" },
            new AppSetting { Key = "ModelPageSize", Value = "5" }
        );

        // ===== SEED USER ADMIN MẶC ĐỊNH: PE / 1 =====
        modelBuilder.Entity<User>().HasData(
            new User
            {
                UserID = "PE",
                UserName = "PE",
                PassWord = "1",
                Role = "Admin"
            }
        );

        // ===== KHÔNG seed Line/Station mặc định =====
        // (Trước đây seed sẵn Line 1 + 3 trạm. Đã bỏ để môi trường thật tự cấu hình.)
        // Nếu muốn seed lại 1 line mẫu, thêm modelBuilder.Entity<LineSetting>().HasData(...) ở đây.
    }
}
