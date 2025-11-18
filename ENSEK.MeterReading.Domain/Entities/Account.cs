namespace ENSEK.MeterReading.Domain.Entities
{
    public class Account
    {
        public int AccountId { get; set; }

        public string FirstName { get; set; }

        public string LastName { get; set; }

        public ICollection<AccountMeterReading> MeterReadings { get; set; }
    }
}
