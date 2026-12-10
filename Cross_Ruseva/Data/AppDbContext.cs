using Cross_Ruseva.Models;
using Microsoft.EntityFrameworkCore;

namespace Cross_Ruseva.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<EquipmentDataset> Datasets => Set<EquipmentDataset>();
        public DbSet<OperatingTimeRecord> OperatingTimes => Set<OperatingTimeRecord>();
        public DbSet<ReliabilityMetrics> Metrics => Set<ReliabilityMetrics>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // 1 ко многим (Один датасет - много записей наработок) + каскадное удаление
            modelBuilder.Entity<EquipmentDataset>()
                .HasMany(d => d.OperatingTimes)
                .WithOne(t => t.Dataset)
                .HasForeignKey(t => t.DatasetId)
                .OnDelete(DeleteBehavior.Cascade);

            // 1 к 1 (Один датасет - одна запись метрик) + каскадное удаление
            modelBuilder.Entity<EquipmentDataset>()
                .HasOne(d => d.Metrics)
                .WithOne(m => m.Dataset)
                .HasForeignKey<ReliabilityMetrics>(m => m.DatasetId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
