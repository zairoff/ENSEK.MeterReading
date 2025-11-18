using ENSEK.MeterReading.Abstraction.Infrastructure.Repository;
using ENSEK.MeterReading.Domain.Entities;
using ENSEK.MeterReading.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ENSEK.MeterReading.Infrastructure.Repositories
{
    public class MeterReadingRepository : IMeterReadingRepository
    {
        private readonly ApplicationDbContext _context;

        public MeterReadingRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AccountMeterReading> GetLatestReadingByAccountIdAsync(int accountId)
        {
            return await _context.MeterReadings
                .Where(mr => mr.AccountId == accountId)
                .OrderByDescending(mr => mr.MeterReadingDateTime)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> ExistsAsync(int accountId, DateTime meterReadingDateTime)
        {
            return await _context.MeterReadings
                .AnyAsync(mr => mr.AccountId == accountId &&
                               mr.MeterReadingDateTime == meterReadingDateTime);
        }

        public async Task AddAsync(AccountMeterReading meterReading)
        {
            await _context.MeterReadings.AddAsync(meterReading);
        }

        public async Task AddRangeAsync(IEnumerable<AccountMeterReading> meterReadings)
        {
            await _context.MeterReadings.AddRangeAsync(meterReadings);
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
