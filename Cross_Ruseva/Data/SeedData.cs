using Cross_Ruseva.Models;
using Cross_Ruseva.Services;
using Microsoft.EntityFrameworkCore;

namespace Cross_Ruseva.Data
{
    public static class SeedData
    {
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using var context = new AppDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<AppDbContext>>());

            if (context.Database.GetMigrations().Any())
            {
                context.Database.Migrate();
            }
            else
            {
                context.Database.EnsureCreated();
            }

            // если в базе уже есть данные, повторно не заполняем
            if (context.Datasets.Any())
            {
                return;
            }

            var initialTimes = new[] { 420.0, 480.0, 510.0, 535.0, 560.0, 590.0, 610.0, 645.0 };

            var pumpDataset = new EquipmentDataset
            {
                Name = "Насос НПВ-100 (износ)",
                OperatingTimes = initialTimes
                    .Select(t => new OperatingTimeRecord { TimeValue = t })
                    .ToList()
            };

            context.Datasets.Add(pumpDataset);
            context.SaveChanges(); // сохраняем, чтобы SQLite выдал Id

            var pumpMetrics = FitEngine.EstimateWeibull(pumpDataset);
            context.Metrics.Add(pumpMetrics);
            context.SaveChanges();
        }
    }
}
