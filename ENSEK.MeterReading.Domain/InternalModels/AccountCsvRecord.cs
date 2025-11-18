namespace ENSEK.MeterReading.Domain.InternalModels
{
    // DTO for Account CSV parsing
    public class AccountCsvRecord
    {
        public int AccountId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
    }
}
