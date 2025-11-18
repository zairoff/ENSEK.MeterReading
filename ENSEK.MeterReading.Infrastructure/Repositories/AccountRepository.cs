using ENSEK.MeterReading.Abstraction.Infrastructure.Repository;
using ENSEK.MeterReading.Domain.Entities;
using ENSEK.MeterReading.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ENSEK.MeterReading.Infrastructure.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly ApplicationDbContext _context;

        public AccountRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Account> GetByIdAsync(int accountId)
        {
            return await _context.Accounts
                .Include(a => a.MeterReadings)
                .FirstOrDefaultAsync(a => a.AccountId == accountId);
        }

        public async Task<bool> ExistsAsync(int accountId)
        {
            return await _context.Accounts
                .AnyAsync(a => a.AccountId == accountId);
        }

        public async Task<IEnumerable<Account>> GetAllAsync()
        {
            return await _context.Accounts
                .Include(a => a.MeterReadings)
                .ToListAsync();
        }

        public async Task AddRangeAsync(IEnumerable<Account> accounts)
        {
            await _context.Accounts.AddRangeAsync(accounts);
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
