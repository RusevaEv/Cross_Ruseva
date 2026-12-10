using System.Text.Json.Serialization;

namespace Cross_Ruseva.Models
{
    public class OperatingTimeRecord
    {
        public int Id { get; set; }
        public int DatasetId { get; set; }
        public double TimeValue { get; set; }

        // навигационное свойство к родительскому датасету
        [JsonIgnore]
        public EquipmentDataset? Dataset { get; set; }
    }
}
