namespace Cross_Ruseva.Models
{
    public class EquipmentDataset
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsSynthetic { get; set; } = false;

        // связь 1 ко многим — каждая наработка хранится отдельной строкой в таблице OperatingTimes
        public List<OperatingTimeRecord> OperatingTimes { get; set; } = new();

        // Связь 1 к 1 — расчетные параметры надежности для этой выборки
        public ReliabilityMetrics? Metrics { get; set; }

        // средняя наработка на отказ
        public double CalculateMeanTimeToFailure()
        {
            if (OperatingTimes.Count == 0) return 0;
            return Math.Round(OperatingTimes.Average(t => t.TimeValue), 2);
        }
    }
}
