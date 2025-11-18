using ENSEK.MeterReading.Domain.Entities;
using ENSEK.MeterReading.Infrastructure.Data;
using ENSEK.MeterReading.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ENSEK.MeterReading.UnitTests.Repositories
{
    public class AccountRepositoryTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly AccountRepository _repository;

        public AccountRepositoryTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _repository = new AccountRepository(_context);
        }

        [Fact]
        public async Task GetByIdAsync_WhenAccountExists_ShouldReturnAccount()
        {
            // Arrange
            var account = new Account
            {
                AccountId = 2344,
                FirstName = "Tommy",
                LastName = "Test"
            };

            await _context.Accounts.AddAsync(account);
            await _context.SaveChangesAsync();

            // Act
            var result = await _repository.GetByIdAsync(2344);

            // Assert
            result.Should().NotBeNull();
            result!.AccountId.Should().Be(2344);
            result.FirstName.Should().Be("Tommy");
            result.LastName.Should().Be("Test");
        }

        [Fact]
        public async Task GetByIdAsync_WhenAccountDoesNotExist_ShouldReturnNull()
        {
            // Act
            var result = await _repository.GetByIdAsync(9999);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetByIdAsync_ShouldIncludeMeterReadings()
        {
            // Arrange
            var account = new Account
            {
                AccountId = 2344,
                FirstName = "Tommy",
                LastName = "Test"
            };

            var meterReading = new AccountMeterReading
            {
                AccountId = 2344,
                MeterReadingDateTime = DateTime.Now,
                MeterReadValue = "12345"
            };

            await _context.Accounts.AddAsync(account);
            await _context.MeterReadings.AddAsync(meterReading);
            await _context.SaveChangesAsync();

            // Act
            var result = await _repository.GetByIdAsync(2344);

            // Assert
            result.Should().NotBeNull();
            result!.MeterReadings.Should().NotBeEmpty();
            result.MeterReadings.Should().HaveCount(1);
            result.MeterReadings.First().MeterReadValue.Should().Be("12345");
        }

        [Fact]
        public async Task ExistsAsync_WhenAccountExists_ShouldReturnTrue()
        {
            // Arrange
            var account = new Account
            {
                AccountId = 2344,
                FirstName = "Tommy",
                LastName = "Test"
            };

            await _context.Accounts.AddAsync(account);
            await _context.SaveChangesAsync();

            // Act
            var result = await _repository.ExistsAsync(2344);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public async Task ExistsAsync_WhenAccountDoesNotExist_ShouldReturnFalse()
        {
            // Act
            var result = await _repository.ExistsAsync(9999);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task GetAllAsync_WhenNoAccounts_ShouldReturnEmptyList()
        {
            // Act
            var result = await _repository.GetAllAsync();

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task GetAllAsync_WhenAccountsExist_ShouldReturnAllAccounts()
        {
            // Arrange
            var accounts = new List<Account>
            {
                new() { AccountId = 2344, FirstName = "Tommy", LastName = "Test" },
                new() { AccountId = 2345, FirstName = "Barry", LastName = "Test" },
                new() { AccountId = 2346, FirstName = "Sally", LastName = "Test" }
            };

            await _context.Accounts.AddRangeAsync(accounts);
            await _context.SaveChangesAsync();

            // Act
            var result = await _repository.GetAllAsync();

            // Assert
            result.Should().HaveCount(3);
            result.Should().Contain(a => a.AccountId == 2344);
            result.Should().Contain(a => a.AccountId == 2345);
            result.Should().Contain(a => a.AccountId == 2346);
        }

        [Fact]
        public async Task GetAllAsync_ShouldIncludeMeterReadings()
        {
            // Arrange
            var account = new Account
            {
                AccountId = 2344,
                FirstName = "Tommy",
                LastName = "Test"
            };

            var meterReading = new AccountMeterReading
            {
                AccountId = 2344,
                MeterReadingDateTime = DateTime.Now,
                MeterReadValue = "12345"
            };

            await _context.Accounts.AddAsync(account);
            await _context.MeterReadings.AddAsync(meterReading);
            await _context.SaveChangesAsync();

            // Act
            var result = await _repository.GetAllAsync();

            // Assert
            result.Should().HaveCount(1);
            result.First().MeterReadings.Should().NotBeEmpty();
            result.First().MeterReadings.Should().HaveCount(1);
        }

        [Fact]
        public async Task AddRangeAsync_ShouldAddMultipleAccounts()
        {
            // Arrange
            var accounts = new List<Account>
            {
                new() { AccountId = 1001, FirstName = "John", LastName = "Doe" },
                new() { AccountId = 1002, FirstName = "Jane", LastName = "Smith" },
                new() { AccountId = 1003, FirstName = "Bob", LastName = "Johnson" }
            };

            // Act
            await _repository.AddRangeAsync(accounts);
            await _repository.SaveChangesAsync();

            // Assert
            var count = await _context.Accounts.CountAsync();
            count.Should().Be(3);

            var savedAccounts = await _context.Accounts.ToListAsync();
            savedAccounts.Should().Contain(a => a.AccountId == 1001);
            savedAccounts.Should().Contain(a => a.AccountId == 1002);
            savedAccounts.Should().Contain(a => a.AccountId == 1003);
        }

        [Fact]
        public async Task AddRangeAsync_WithEmptyList_ShouldNotAddAnything()
        {
            // Arrange
            var accounts = new List<Account>();

            // Act
            await _repository.AddRangeAsync(accounts);
            await _repository.SaveChangesAsync();

            // Assert
            var count = await _context.Accounts.CountAsync();
            count.Should().Be(0);
        }

        [Fact]
        public async Task SaveChangesAsync_ShouldReturnNumberOfAffectedEntries()
        {
            // Arrange
            var accounts = new List<Account>
            {
                new() { AccountId = 1001, FirstName = "John", LastName = "Doe" },
                new() { AccountId = 1002, FirstName = "Jane", LastName = "Smith" }
            };

            await _repository.AddRangeAsync(accounts);

            // Act
            var result = await _repository.SaveChangesAsync();

            // Assert
            result.Should().Be(2);
        }

        [Fact]
        public async Task AddRangeAsync_WithValidAccounts_ShouldAddAllAccounts()
        {
            // Arrange
            var accounts = new List<Account>
            {
                new() { AccountId = 1001, FirstName = "John", LastName = "Doe" },
                new() { AccountId = 1002, FirstName = "Jane", LastName = "Smith" },
                new() { AccountId = 1003, FirstName = "Bob", LastName = "Johnson" }
            };

            // Act
            await _repository.AddRangeAsync(accounts);
            await _repository.SaveChangesAsync();

            // Assert
            var count = await _context.Accounts.CountAsync();
            count.Should().Be(3);

            var savedAccounts = await _context.Accounts.OrderBy(a => a.AccountId).ToListAsync();
            savedAccounts.Should().HaveCount(3);
            savedAccounts[0].AccountId.Should().Be(1001);
            savedAccounts[1].AccountId.Should().Be(1002);
            savedAccounts[2].AccountId.Should().Be(1003);
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
