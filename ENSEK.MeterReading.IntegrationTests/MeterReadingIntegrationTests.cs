using ENSEK.MeterReading.Abstraction.Infrastructure.Repository;
using ENSEK.MeterReading.Abstraction.Service;
using ENSEK.MeterReading.Application.Services;
using ENSEK.MeterReading.Domain.Entities;
using ENSEK.MeterReading.Infrastructure.Data;
using ENSEK.MeterReading.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using System.Text;
using Xunit;

namespace ENSEK.MeterReading.IntegrationTests
{
    /// <summary>
    /// Integration tests for the full meter reading upload workflow
    /// </summary>
    public class MeterReadingIntegrationTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly IAccountRepository _accountRepository;
        private readonly IMeterReadingRepository _meterReadingRepository;
        private readonly ICsvParserService _csvParser;
        private readonly IMeterReadingService _meterReadingService;
        private readonly ILogger<MeterReadingService> _logger;

        public MeterReadingIntegrationTests()
        {
            // Setup in-memory database with a unique name for each test class instance
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .EnableSensitiveDataLogging()
                .Options;

            _context = new ApplicationDbContext(options);

            // Setup repositories
            _accountRepository = new AccountRepository(_context);
            _meterReadingRepository = new MeterReadingRepository(_context);

            // Setup CSV parser
            _csvParser = new CsvParserService();

            // Setup logger
            _logger = Substitute.For<ILogger<MeterReadingService>>();

            // Setup service
            _meterReadingService = new MeterReadingService(
                _accountRepository,
                _meterReadingRepository,
                _csvParser,
                _logger
            );

            // Seed test data
            SeedTestData();
        }

        private void SeedTestData()
        {
            var accounts = new List<Account>
            {
                new() { AccountId = 2344, FirstName = "Tommy", LastName = "Test" },
                new() { AccountId = 2345, FirstName = "Barry", LastName = "Test" },
                new() { AccountId = 2346, FirstName = "Sally", LastName = "Test" }
            };

            _context.Accounts.AddRange(accounts);
            _context.SaveChanges();
        }

        [Fact]
        public async Task EndToEnd_UploadValidCsv_ShouldProcessSuccessfully()
        {
            // Arrange
            var csvContent = @"AccountId,MeterReadingDateTime,MeterReadValue
                                2344,22/04/2019 12:25,01002
                                2345,22/04/2019 12:25,01003";

            var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.Should().NotBeNull();
            result.SuccessfulReadings.Should().Be(2);
            result.FailedReadings.Should().Be(0);
            result.Errors.Should().BeEmpty();

            // Verify data was saved to database
            var savedReadings = await _context.MeterReadings.ToListAsync();
            savedReadings.Should().HaveCount(2);
            savedReadings.Should().Contain(r => r.AccountId == 2344 && r.MeterReadValue == "01002");
            savedReadings.Should().Contain(r => r.AccountId == 2345 && r.MeterReadValue == "01003");
        }

        [Fact]
        public async Task EndToEnd_UploadMixedValidInvalidCsv_ShouldProcessPartially()
        {
            // Arrange
            var csvContent = @"AccountId,MeterReadingDateTime,MeterReadValue
                                2344,22/04/2019 12:25,01002
                                9999,22/04/2019 12:25,01003
                                2345,invalid-date,01004
                                2346,22/04/2019 12:25,XXXXX";

            var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.Should().NotBeNull();
            result.SuccessfulReadings.Should().Be(1);
            result.FailedReadings.Should().Be(3);
            result.Errors.Should().HaveCount(3);

            // Verify only valid data was saved
            var savedReadings = await _context.MeterReadings.ToListAsync();
            savedReadings.Should().HaveCount(1);
            savedReadings.First().AccountId.Should().Be(2344);
        }

        [Fact]
        public async Task EndToEnd_UploadDuplicateReading_ShouldRejectDuplicate()
        {
            // Arrange - First upload
            var csvContent1 = @"AccountId,MeterReadingDateTime,MeterReadValue
                                2344,22/04/2019 12:25,01002";

            var stream1 = new MemoryStream(Encoding.UTF8.GetBytes(csvContent1));
            await _meterReadingService.ProcessMeterReadingsAsync(stream1);

            // Arrange - Second upload with duplicate
            var csvContent2 = @"AccountId,MeterReadingDateTime,MeterReadValue
                                2344,22/04/2019 12:25,01002";

            var stream2 = new MemoryStream(Encoding.UTF8.GetBytes(csvContent2));

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream2);

            // Assert
            result.SuccessfulReadings.Should().Be(0);
            result.FailedReadings.Should().Be(1);
            result.Errors.Should().Contain(e => e.Contains("Duplicate reading"));

            // Verify no duplicate was saved
            var savedReadings = await _context.MeterReadings.Where(r => r.AccountId == 2344).ToListAsync();
            savedReadings.Should().HaveCount(1);
        }

        [Fact]
        public async Task EndToEnd_UploadOlderReading_ShouldRejectOlderDate()
        {
            // Arrange - First upload with newer date
            var csvContent1 = @"AccountId,MeterReadingDateTime,MeterReadValue
                                2344,22/05/2019 12:25,01002";

            var stream1 = new MemoryStream(Encoding.UTF8.GetBytes(csvContent1));
            await _meterReadingService.ProcessMeterReadingsAsync(stream1);

            // Arrange - Second upload with older date
            var csvContent2 = @"AccountId,MeterReadingDateTime,MeterReadValue
                                2344,22/04/2019 12:25,01003";

            var stream2 = new MemoryStream(Encoding.UTF8.GetBytes(csvContent2));

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream2);

            // Assert
            result.SuccessfulReadings.Should().Be(0);
            result.FailedReadings.Should().Be(1);
            result.Errors.Should().Contain(e => e.Contains("older than the latest reading"));
        }

        [Fact]
        public async Task EndToEnd_UploadEmptyCsv_ShouldReturnZeroResults()
        {
            // Arrange
            var csvContent = @"AccountId,MeterReadingDateTime,MeterReadValue";

            var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(0);
            result.FailedReadings.Should().Be(0);
            result.Errors.Should().BeEmpty();
        }

        [Fact]
        public async Task EndToEnd_UploadLargeBatch_ShouldProcessAllInSingleTransaction()
        {
            // Arrange - Create 50 readings
            var csvLines = new List<string> { "AccountId,MeterReadingDateTime,MeterReadValue" };

            for (int i = 1; i <= 30; i++)
            {
                csvLines.Add($"2344,{i:00}/04/2019 12:25,{i:00000}");
            }

            var csvContent = string.Join(Environment.NewLine, csvLines);
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(30);
            result.FailedReadings.Should().Be(0);

            var savedReadings = await _context.MeterReadings.ToListAsync();
            savedReadings.Should().HaveCount(30);
        }

        [Fact]
        public async Task EndToEnd_MultipleAccounts_ShouldProcessIndependently()
        {
            // Arrange
            var csvContent = @"AccountId,MeterReadingDateTime,MeterReadValue
                                2344,22/04/2019 12:25,01002
                                2345,22/04/2019 12:25,01003
                                2346,22/04/2019 12:25,01004";

            var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(3);
            result.FailedReadings.Should().Be(0);

            // Verify each account has its reading
            var account2344Readings = await _context.MeterReadings.Where(r => r.AccountId == 2344).ToListAsync();
            var account2345Readings = await _context.MeterReadings.Where(r => r.AccountId == 2345).ToListAsync();
            var account2346Readings = await _context.MeterReadings.Where(r => r.AccountId == 2346).ToListAsync();

            account2344Readings.Should().HaveCount(1);
            account2345Readings.Should().HaveCount(1);
            account2346Readings.Should().HaveCount(1);
        }

        public void Dispose()
        {
            _context?.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}