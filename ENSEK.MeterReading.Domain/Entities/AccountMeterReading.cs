namespace ENSEK.MeterReading.Domain.Entities
{
    /// <summary>
    /// Represents a meter reading for an account
    /// </summary>
    public class AccountMeterReading
    {
        public int Id { get; set; }

        public int AccountId { get; set; }

        public Account Account { get; set; }

        public DateTime MeterReadingDateTime { get; set; }

        /// <summary>
        /// Meter reading value - must be 5 digits (NNNNN format)
        /// Stored as string to preserve leading zeros
        /// </summary>
        public string MeterReadValue { get; set; }
    }
}
