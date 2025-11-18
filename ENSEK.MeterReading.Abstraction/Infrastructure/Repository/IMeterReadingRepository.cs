using ENSEK.MeterReading.Domain.Entities;

namespace ENSEK.MeterReading.Abstraction.Infrastructure.Repository
{
    public interface IMeterReadingRepository
    {
        Task<AccountMeterReading> GetLatestReadingByAccountIdAsync(int accountId);
        Task<bool> ExistsAsync(int accountId, DateTime meterReadingDateTime);
        Task AddAsync(AccountMeterReading meterReading);
        Task AddRangeAsync(IEnumerable<AccountMeterReading> meterReadings);
        Task<int> SaveChangesAsync();
    }
}
