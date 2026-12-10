using Cross_Ruseva.Data;
using Cross_Ruseva.Dtos;
using Cross_Ruseva.Models;
using Cross_Ruseva.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cross_Ruseva.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EquipmentController : ControllerBase
    {
        private readonly AppDbContext _context;

        // внедрение зависимости контекста БД - из MvcMovie
        public EquipmentController(AppDbContext context)
        {
            _context = context;
        }

        // READ - все выборки из БД SQLite для всех
        [HttpGet("datasets")]
        public async Task<IActionResult> GetAllDatasets()
        {
            var datasets = await _context.Datasets
                .Include(d => d.OperatingTimes)
                .Include(d => d.Metrics)
                .ToListAsync();

            return Ok(datasets);
        }

        // READ - одна выборка по int ID для всех
        [HttpGet("datasets/{id:int}")]
        public async Task<IActionResult> GetDatasetById(int id)
        {
            var dataset = await _context.Datasets
                .Include(d => d.OperatingTimes)
                .Include(d => d.Metrics)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (dataset == null)
                return NotFound($"Датасет с ID = {id} не найден.");

            return Ok(dataset);
        }

        // CREATE - создание выборки в БД с валидацией DTO уже не для всех
        [HttpPost("datasets")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateDataset([FromBody] CreateDatasetDto dto)
        {
            var dataset = new EquipmentDataset
            {
                Name = dto.Name,
                OperatingTimes = dto.OperatingTimes
                    .Select(t => new OperatingTimeRecord { TimeValue = t })
                    .ToList()
            };

            _context.Datasets.Add(dataset);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetDatasetById), new { id = dataset.Id }, dataset);
        }

        // UPDATE - обновление выборки в БД по int ID
        [HttpPut("datasets/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateDataset(int id, [FromBody] CreateDatasetDto dto)
        {
            var dataset = await _context.Datasets
                .Include(d => d.OperatingTimes)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (dataset == null)
                return NotFound($"Датасет с ID = {id} не найден.");

            dataset.Name = dto.Name;

            // обновление
            _context.OperatingTimes.RemoveRange(dataset.OperatingTimes);
            dataset.OperatingTimes = dto.OperatingTimes
                .Select(t => new OperatingTimeRecord { TimeValue = t })
                .ToList();

            await _context.SaveChangesAsync();
            return Ok(dataset);
        }

        // DELETE - каскадное удаление выборки (OperatingTimes и Metrics удалятся сами в БД)
        [HttpDelete("datasets/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteDataset(int id)
        {
            var dataset = await _context.Datasets.FindAsync(id);
            if (dataset == null)
                return NotFound($"Датасет с ID = {id} не найден.");

            _context.Datasets.Remove(dataset);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // CREATE (CSV) - загрузка выборки из CSV-файла в БД
        [HttpPost("datasets/upload-csv")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UploadCsv(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Файл не выбран или пуст.");

            var (times, errors) = CsvParser.ParseFailures(file);
            if (errors.Any())
                return BadRequest(new { Message = "Ошибки в CSV-файле", Errors = errors });

            if (times.Count < 3)
                return BadRequest("В файле должно быть минимум 3 положительных значения наработки.");

            var dataset = new EquipmentDataset
            {
                Name = Path.GetFileNameWithoutExtension(file.FileName),
                OperatingTimes = times
                    .Select(t => new OperatingTimeRecord { TimeValue = t })
                    .ToList()
            };

            _context.Datasets.Add(dataset);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetDatasetById), new { id = dataset.Id }, dataset);
        }

        // CREATE (Synthetic) - генерация синтетической выборки Вейбулла и сохранение в БД
        [HttpPost("datasets/generate-synthetic")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GenerateSynthetic([FromBody] GenerateWeibullDto dto)
        {
            var times = DataGeneratorService.GenerateWeibull(dto.Alpha, dto.Beta, dto.Count);
            var dataset = new EquipmentDataset
            {
                Name = dto.Name,
                IsSynthetic = true,
                OperatingTimes = times
                    .Select(t => new OperatingTimeRecord { TimeValue = t })
                    .ToList()
            };

            _context.Datasets.Add(dataset);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetDatasetById), new { id = dataset.Id }, dataset);
        }

        // MATH -  расчет параметров Вейбулла и сохранение в таблицу Metrics
        [HttpPost("datasets/{id:int}/estimate-weibull")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EstimateWeibull(int id)
        {
            var dataset = await _context.Datasets
                .Include(d => d.OperatingTimes)
                .Include(d => d.Metrics)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (dataset == null)
                return NotFound($"Датасет с ID = {id} не найден.");

            if (dataset.Metrics != null)
            {
                _context.Metrics.Remove(dataset.Metrics);
                await _context.SaveChangesAsync();
            }

            var metrics = FitEngine.EstimateWeibull(dataset);
            _context.Metrics.Add(metrics);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Расчет Вейбулла выполнен и сохранен в БД",
                Phase = metrics.GetLifecyclePhase(),
                MTTF = dataset.CalculateMeanTimeToFailure(),
                Metrics = metrics
            });
        }

        // LINQ (Include + Select) - сводный отчет с объединением таблиц из БД
        [HttpGet("reports/summary")]
        [Authorize]
        public async Task<IActionResult> GetSummaryReport()
        {
            var metricsList = await _context.Metrics
                .Include(m => m.Dataset)
                    .ThenInclude(d => d!.OperatingTimes)
                .ToListAsync();

            var report = metricsList
                .Select(m => new
                {
                    DatasetId = m.DatasetId,
                    EquipmentName = m.Dataset?.Name ?? "Неизвестно",
                    MTTF = m.Dataset?.CalculateMeanTimeToFailure() ?? 0,
                    m.Alpha,
                    m.Beta,
                    m.RSquared,
                    LifecyclePhase = m.GetLifecyclePhase(),
                    ReliabilityAt500h = m.CalculateReliability(500)
                })
                .ToList();

            return Ok(report);
        }

        // LINQ (Where на уровне SQL + Select) - критическое оборудование (Beta > 2.0)
        [HttpGet("reports/critical")]
        [Authorize]
        public async Task<IActionResult> GetCriticalEquipment()
        {
            var criticalMetrics = await _context.Metrics
                .Include(m => m.Dataset)
                .Where(m => m.Beta > 2.0)
                .ToListAsync();

            var critical = criticalMetrics
                .Select(m => new
                {
                    DatasetId = m.DatasetId,
                    EquipmentName = m.Dataset?.Name ?? "Неизвестно",
                    m.Beta,
                    Warning = "Критический износ! Требуется планово-предупредительный ремонт."
                })
                .ToList();

            return Ok(critical);
        }
    }
}
