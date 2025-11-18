namespace ENSEK.MeterReading.Domain.InternalModels
{
    // DTO for MeterReading CSV parsing
    public class MeterReadingCsvRecord
    {
        public int AccountId { get; set; }
        public string MeterReadingDateTime { get; set; }
        public string MeterReadValue { get; set; }
    }
}
