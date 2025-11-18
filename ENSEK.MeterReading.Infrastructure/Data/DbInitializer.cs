using ENSEK.MeterReading.Abstraction.Service;
using ENSEK.MeterReading.Domain.Entities;
using ENSEK.MeterReading.Domain.InternalModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ENSEK.MeterReading.Infrastructure.Data
{
    public class DbInitializer
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DbInitializer> _logger;
        private readonly ICsvParserService _csvParser;

        public DbInitializer(
            ApplicationDbContext context,
            ILogger<DbInitializer> logger,
            ICsvParserService csvParser)
        {
            _context = context;
            _logger = logger;
            _csvParser = csvParser;
        }

        public async Task InitializeAsync()
        {
            try
            {
                // Apply any pending migrations
                await _context.Database.MigrateAsync();
                _logger.LogInformation("Database migrations applied successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while migrating the database");
                throw;
            }
        }

        public async Task SeedAsync(string csvFilePath)
        {
            try
            {
                // Check if accounts already exist
                if (await _context.Accounts.AnyAsync())
                {
                    _logger.LogInformation("Database already seeded");
                    return;
                }

                // Read and parse CSV file
                using var stream = File.OpenRead(csvFilePath);
                var accountRecords = await _csvParser.ParseCsvAsync<AccountCsvRecord>(stream);

                // Map to domain entities
                var accounts = accountRecords.Select(record => new Account
                {
                    AccountId = record.AccountId,
                    FirstName = record.FirstName,
                    LastName = record.LastName
                }).ToList();

                // Add to database
                await _context.Accounts.AddRangeAsync(accounts);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Database seeded with {Count} accounts", accounts.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while seeding the database");
                throw;
            }
        }
    }
}
