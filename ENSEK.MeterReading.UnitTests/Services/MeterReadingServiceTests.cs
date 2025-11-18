using ENSEK.MeterReading.Abstraction.Infrastructure.Repository;
using ENSEK.MeterReading.Abstraction.Service;
using ENSEK.MeterReading.Application.Services;
using ENSEK.MeterReading.Domain.Entities;
using ENSEK.MeterReading.Domain.InternalModels;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace ENSEK.MeterReading.UnitTests.Services
{
    public class MeterReadingServiceTests
    {
        private readonly IAccountRepository _accountRepository;
        private readonly IMeterReadingRepository _meterReadingRepository;
        private readonly ICsvParserService _csvParser;
        private readonly ILogger<MeterReadingService> _logger;
        private readonly MeterReadingService _meterReadingService;

        public MeterReadingServiceTests()
        {
            _accountRepository = Substitute.For<IAccountRepository>();
            _meterReadingRepository = Substitute.For<IMeterReadingRepository>();
            _csvParser = Substitute.For<ICsvParserService>();
            _logger = Substitute.For<ILogger<MeterReadingService>>();

            _meterReadingService = new MeterReadingService(
                _accountRepository,
                _meterReadingRepository,
                _csvParser,
                _logger
            );
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WithValidData_ShouldReturnSuccessCount()
        {
            // Arrange
            var csvRecords = new List<MeterReadingCsvRecord>
            {
                new()
                {
                    AccountId = 2344,
                    MeterReadingDateTime = "22/04/2019 12:25",
                    MeterReadValue = "01002"
                }
            };

            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Returns(csvRecords);

            _accountRepository.ExistsAsync(2344)
                .Returns(true);

            _meterReadingRepository.ExistsAsync(Arg.Any<int>(), Arg.Any<DateTime>())
                .Returns(false);

            _meterReadingRepository.GetLatestReadingByAccountIdAsync(Arg.Any<int>())
                .Returns((AccountMeterReading)null);

            _meterReadingRepository.SaveChangesAsync()
                .Returns(1);

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(1);
            result.FailedReadings.Should().Be(0);
            result.Errors.Should().BeEmpty();

            await _meterReadingRepository.Received(1).AddRangeAsync(Arg.Is<IEnumerable<AccountMeterReading>>(x => x.Count() == 1));
            await _meterReadingRepository.Received(1).SaveChangesAsync();
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WithNonExistentAccount_ShouldReturnFailure()
        {
            // Arrange
            var csvRecords = new List<MeterReadingCsvRecord>
            {
                new()
                {
                    AccountId = 9999,
                    MeterReadingDateTime = "22/04/2019 12:25",
                    MeterReadValue = "01002"
                }
            };

            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Returns(csvRecords);

            _accountRepository.ExistsAsync(9999)
                .Returns(false);

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(0);
            result.FailedReadings.Should().Be(1);
            result.Errors.Should().Contain(e => e.Contains("Account does not exist"));

            await _meterReadingRepository.DidNotReceive().AddRangeAsync(Arg.Any<IEnumerable<AccountMeterReading>>());
            await _meterReadingRepository.DidNotReceive().SaveChangesAsync();
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WithDuplicateReading_ShouldReturnFailure()
        {
            // Arrange
            var csvRecords = new List<MeterReadingCsvRecord>
            {
                new()
                {
                    AccountId = 2344,
                    MeterReadingDateTime = "22/04/2019 12:25",
                    MeterReadValue = "01002"
                }
            };

            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Returns(csvRecords);

            _accountRepository.ExistsAsync(2344)
                .Returns(true);

            _meterReadingRepository.ExistsAsync(Arg.Any<int>(), Arg.Any<DateTime>())
                .Returns(true);

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(0);
            result.FailedReadings.Should().Be(1);
            result.Errors.Should().Contain(e => e.Contains("Duplicate reading"));

            await _meterReadingRepository.DidNotReceive().AddRangeAsync(Arg.Any<IEnumerable<AccountMeterReading>>());
            await _meterReadingRepository.DidNotReceive().SaveChangesAsync();
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WithOlderReadingDate_ShouldReturnFailure()
        {
            // Arrange
            var latestReading = new AccountMeterReading
            {
                Id = 1,
                AccountId = 2344,
                MeterReadingDateTime = new DateTime(2019, 5, 1),
                MeterReadValue = "12345"
            };

            var csvRecords = new List<MeterReadingCsvRecord>
            {
                new()
                {
                    AccountId = 2344,
                    MeterReadingDateTime = "20/04/2019 12:25",
                    MeterReadValue = "01002"
                }
            };

            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Returns(csvRecords);

            _accountRepository.ExistsAsync(2344)
                .Returns(true);

            _meterReadingRepository.ExistsAsync(Arg.Any<int>(), Arg.Any<DateTime>())
                .Returns(false);

            _meterReadingRepository.GetLatestReadingByAccountIdAsync(2344)
                .Returns(latestReading);

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(0);
            result.FailedReadings.Should().Be(1);
            result.Errors.Should().Contain(e => e.Contains("older than the latest reading"));

            await _meterReadingRepository.DidNotReceive().AddRangeAsync(Arg.Any<IEnumerable<AccountMeterReading>>());
            await _meterReadingRepository.DidNotReceive().SaveChangesAsync();
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WithMultipleRecords_ShouldProcessAllAndReturnCorrectCounts()
        {
            // Arrange
            var csvRecords = new List<MeterReadingCsvRecord>
            {
                new() { AccountId = 2344, MeterReadingDateTime = "22/04/2019 12:25", MeterReadValue = "01002" }, // Valid
                new() { AccountId = 9999, MeterReadingDateTime = "22/04/2019 12:25", MeterReadValue = "02003" }, // Invalid - no account
                new() { AccountId = 2345, MeterReadingDateTime = "22/04/2019 12:25", MeterReadValue = "XXXXX" }, // Invalid - bad format
                new() { AccountId = 2346, MeterReadingDateTime = "22/04/2019 12:25", MeterReadValue = "03004" }  // Valid
            };

            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Returns(csvRecords);

            _accountRepository.ExistsAsync(2344).Returns(true);
            _accountRepository.ExistsAsync(9999).Returns(false);
            _accountRepository.ExistsAsync(2345).Returns(true);
            _accountRepository.ExistsAsync(2346).Returns(true);

            _meterReadingRepository.ExistsAsync(Arg.Any<int>(), Arg.Any<DateTime>())
                .Returns(false);

            _meterReadingRepository.GetLatestReadingByAccountIdAsync(Arg.Any<int>())
                .Returns((AccountMeterReading?)null);

            _meterReadingRepository.SaveChangesAsync()
                .Returns(2);

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(2);
            result.FailedReadings.Should().Be(2);
            result.Errors.Should().HaveCount(2);

            // Should batch save 2 valid readings in one call
            await _meterReadingRepository.Received(1).AddRangeAsync(Arg.Is<IEnumerable<AccountMeterReading>>(x => x.Count() == 2));
            await _meterReadingRepository.Received(1).SaveChangesAsync();
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WhenBatchSaveFails_ShouldMarkAllAsFailedAndReturnError()
        {
            // Arrange
            var csvRecords = new List<MeterReadingCsvRecord>
            {
                new() { AccountId = 2344, MeterReadingDateTime = "22/04/2019 12:25", MeterReadValue = "01002" },
                new() { AccountId = 2345, MeterReadingDateTime = "22/04/2019 12:25", MeterReadValue = "02003" }
            };

            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Returns(csvRecords);

            _accountRepository.ExistsAsync(Arg.Any<int>())
                .Returns(true);

            _meterReadingRepository.ExistsAsync(Arg.Any<int>(), Arg.Any<DateTime>())
                .Returns(false);

            _meterReadingRepository.GetLatestReadingByAccountIdAsync(Arg.Any<int>())
                .Returns((AccountMeterReading?)null);

            _meterReadingRepository.SaveChangesAsync()
                .Throws(new Exception("Database connection error"));

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(0);
            result.FailedReadings.Should().Be(2);
            result.Errors.Should().Contain(e => e.Contains("Database error: Failed to save readings"));

            await _meterReadingRepository.Received(1).AddRangeAsync(Arg.Any<IEnumerable<AccountMeterReading>>());
            await _meterReadingRepository.Received(1).SaveChangesAsync();
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WhenCsvParsingFails_ShouldReturnErrorResult()
        {
            // Arrange
            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Throws(new Exception("CSV parsing error"));

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(0);
            result.FailedReadings.Should().Be(0);
            result.Errors.Should().Contain(e => e.Contains("File processing error"));

            await _meterReadingRepository.DidNotReceive().AddRangeAsync(Arg.Any<IEnumerable<AccountMeterReading>>());
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WithNoValidReadings_ShouldNotCallSave()
        {
            // Arrange
            var csvRecords = new List<MeterReadingCsvRecord>
            {
                new() { AccountId = 0, MeterReadingDateTime = "", MeterReadValue = "" }, // Invalid
                new() { AccountId = -1, MeterReadingDateTime = "bad", MeterReadValue = "bad" } // Invalid
            };

            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Returns(csvRecords);

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(0);
            result.FailedReadings.Should().Be(2);

            await _meterReadingRepository.DidNotReceive().AddRangeAsync(Arg.Any<IEnumerable<AccountMeterReading>>());
            await _meterReadingRepository.DidNotReceive().SaveChangesAsync();
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WithEmptyCsv_ShouldReturnZeroCounts()
        {
            // Arrange
            var csvRecords = new List<MeterReadingCsvRecord>();
            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Returns(csvRecords);

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(0);
            result.FailedReadings.Should().Be(0);
            result.Errors.Should().BeEmpty();

            await _meterReadingRepository.DidNotReceive().AddRangeAsync(Arg.Any<IEnumerable<AccountMeterReading>>());
            await _meterReadingRepository.DidNotReceive().SaveChangesAsync();
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WithMixOfValidAndInvalid_ShouldOnlySaveValid()
        {
            // Arrange
            var csvRecords = new List<MeterReadingCsvRecord>
            {
                new() { AccountId = 2344, MeterReadingDateTime = "22/04/2019 12:25", MeterReadValue = "01002" }, // Valid
                new() { AccountId = 2345, MeterReadingDateTime = "22/04/2019 12:25", MeterReadValue = "ABC12" }, // Invalid format
                new() { AccountId = 2346, MeterReadingDateTime = "22/04/2019 12:25", MeterReadValue = "03004" }, // Valid
                new() { AccountId = 2347, MeterReadingDateTime = "invalid-date", MeterReadValue = "04005" }      // Invalid date
            };

            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Returns(csvRecords);

            _accountRepository.ExistsAsync(Arg.Any<int>()).Returns(true);
            _meterReadingRepository.ExistsAsync(Arg.Any<int>(), Arg.Any<DateTime>()).Returns(false);
            _meterReadingRepository.GetLatestReadingByAccountIdAsync(Arg.Any<int>()).Returns((AccountMeterReading?)null);
            _meterReadingRepository.SaveChangesAsync().Returns(2);

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(2);
            result.FailedReadings.Should().Be(2);
            result.Errors.Should().HaveCount(2);

            // Should save only the 2 valid readings
            await _meterReadingRepository.Received(1).AddRangeAsync(Arg.Is<IEnumerable<AccountMeterReading>>(x => x.Count() == 2));
            await _meterReadingRepository.Received(1).SaveChangesAsync();
        }

        [Fact]
        public async Task ProcessMeterReadingsAsync_WithLargeNumberOfValidReadings_ShouldBatchSaveAll()
        {
            // Arrange
            var csvRecords = Enumerable.Range(1, 100).Select(i => new MeterReadingCsvRecord
            {
                AccountId = 2000 + i,
                MeterReadingDateTime = "22/04/2019 12:25",
                MeterReadValue = $"{i:00000}"
            }).ToList();

            var stream = new MemoryStream();

            _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(Arg.Any<Stream>())
                .Returns(csvRecords);

            _accountRepository.ExistsAsync(Arg.Any<int>()).Returns(true);
            _meterReadingRepository.ExistsAsync(Arg.Any<int>(), Arg.Any<DateTime>()).Returns(false);
            _meterReadingRepository.GetLatestReadingByAccountIdAsync(Arg.Any<int>()).Returns((AccountMeterReading?)null);
            _meterReadingRepository.SaveChangesAsync().Returns(100);

            // Act
            var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

            // Assert
            result.SuccessfulReadings.Should().Be(100);
            result.FailedReadings.Should().Be(0);

            // Should batch save all 100 readings in one call
            await _meterReadingRepository.Received(1).AddRangeAsync(Arg.Is<IEnumerable<AccountMeterReading>>(x => x.Count() == 100));
            await _meterReadingRepository.Received(1).SaveChangesAsync();
        }
    }
}
