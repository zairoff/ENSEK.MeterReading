using ENSEK.MeterReading.Domain.Entities;

namespace ENSEK.MeterReading.Abstraction.Infrastructure.Repository
{
    public interface IAccountRepository
    {
        Task<Account> GetByIdAsync(int accountId);
        Task<bool> ExistsAsync(int accountId);
        Task<IEnumerable<Account>> GetAllAsync();
        Task AddRangeAsync(IEnumerable<Account> accounts);
        Task<int> SaveChangesAsync();
    }
}
