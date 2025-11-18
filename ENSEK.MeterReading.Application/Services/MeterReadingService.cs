using ENSEK.MeterReading.Abstraction.Infrastructure.Repository;
using ENSEK.MeterReading.Abstraction.Service;
using ENSEK.MeterReading.Application.Mappers;
using ENSEK.MeterReading.Contract;
using ENSEK.MeterReading.Domain.Entities;
using ENSEK.MeterReading.Domain.InternalModels;
using Microsoft.Extensions.Logging;

namespace ENSEK.MeterReading.Application.Services
{
    public class MeterReadingService : IMeterReadingService
    {
        private readonly IAccountRepository _accountRepository;
        private readonly IMeterReadingRepository _meterReadingRepository;
        private readonly ICsvParserService _csvParser;
        private readonly ILogger<MeterReadingService> _logger;

        private readonly string[] parseFormats =
        [
            "dd/MM/yyyy HH:mm",
            "dd/MM/yyyy H:mm",
            "d/M/yyyy HH:mm",
            "d/M/yyyy H:mm",
            "MM/dd/yyyy HH:mm",
            "MM/dd/yyyy H:mm",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd HH:mm"
        ];

        public MeterReadingService(
            IAccountRepository accountRepository,
            IMeterReadingRepository meterReadingRepository,
            ICsvParserService csvParser,
            ILogger<MeterReadingService> logger)
        {
            _accountRepository = accountRepository;
            _meterReadingRepository = meterReadingRepository;
            _csvParser = csvParser;
            _logger = logger;
        }

        public async Task<MeterReadingUploadResult> ProcessMeterReadingsAsync(Stream fileStream)
        {
            var result = new MeterReadingUploadResult();

            try
            {
                var csvRecords = await _csvParser.ParseCsvAsync<MeterReadingCsvRecord>(fileStream);
                _logger.LogInformation("Parsed {Count} records from CSV", csvRecords.Count);

                var validReadings = new List<AccountMeterReading>();

                foreach (var dto in csvRecords)
                {
                    var (isValid, errors) = await ValidateMeterReadingAsync(dto);

                    if (!isValid)
                    {
                        result.FailedReadings++;
                        result.Errors.AddRange(errors.Select(e => $"Account {dto.AccountId}: {e}"));
                        _logger.LogWarning("Validation failed for Account {AccountId}: {Errors}", dto.AccountId, string.Join(", ", errors));
                        continue;
                    }

                    var meterReading = MeterReadingMapper.MapMeterReadingCsvRecord(dto);
                    if (meterReading != null)
                    {
                        validReadings.Add(meterReading);
                        result.SuccessfulReadings++;
                        _logger.LogDebug("Validated reading for Account {AccountId}", dto.AccountId);
                    }
                }

                // Batch save all valid readings
                if (validReadings.Count > 0)
                {
                    try
                    {
                        await _meterReadingRepository.AddRangeAsync(validReadings);
                        await _meterReadingRepository.SaveChangesAsync();
                        _logger.LogInformation("Successfully saved {Count} meter readings", validReadings.Count);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error saving meter readings to database");

                        // If batch save fails, mark all as failed
                        result.FailedReadings += result.SuccessfulReadings;
                        result.SuccessfulReadings = 0;
                        result.Errors.Add($"Database error: Failed to save readings - {ex.Message}");
                    }
                }

                _logger.LogInformation("Processing complete. Success: {Success}, Failed: {Failed}", result.SuccessfulReadings, result.FailedReadings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing meter readings file");
                result.Errors.Add($"File processing error: {ex.Message}");
            }

            return result;
        }

        internal async Task<(bool isValid, List<string> errors)> ValidateMeterReadingAsync(MeterReadingCsvRecord dto)
        {
            var errors = new List<string>();

            if (dto.AccountId <= 0)
            {
                errors.Add("AccountId must be greater than 0");
            }

            if (string.IsNullOrWhiteSpace(dto.MeterReadingDateTime))
            {
                errors.Add("MeterReadingDateTime is required");
            }

            if (string.IsNullOrWhiteSpace(dto.MeterReadValue))
            {
                errors.Add("MeterReadValue is required");
            }

            if (!DateTime.TryParseExact(
                dto.MeterReadingDateTime,
                parseFormats,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var meterReadingDateTime))
            {
                errors.Add("MeterReadingDateTime must be a valid date format (e.g., dd/MM/yyyy HH:mm or MM/dd/yyyy HH:mm)");
            }

            // Meter reading format validation (NNNNN - exactly 5 digits)
            if (!IsValidMeterReadingFormat(dto.MeterReadValue))
            {
                errors.Add("MeterReadValue must be exactly 5 digits (NNNNN format)");
            }

            // If basic validation fails, return early (no need for DB queries)
            if (errors.Count > 0)
            {
                return (false, errors);
            }

            var accountExists = await _accountRepository.ExistsAsync(dto.AccountId);
            if (!accountExists)
            {
                errors.Add("Account does not exist");
            }

            // Duplicate reading check (same account + same datetime)
            var isDuplicate = await _meterReadingRepository.ExistsAsync(dto.AccountId, meterReadingDateTime);
            if (isDuplicate)
            {
                errors.Add("Duplicate reading - same datetime already exists for this account");
            }

            // Date sequence validation - new reading must not be older than latest reading
            var latestReading = await _meterReadingRepository.GetLatestReadingByAccountIdAsync(dto.AccountId);
            if (latestReading != null && meterReadingDateTime < latestReading.MeterReadingDateTime)
            {
                errors.Add($"Reading date {meterReadingDateTime:yyyy-MM-dd HH:mm:ss} is older than the latest reading {latestReading.MeterReadingDateTime:yyyy-MM-dd HH:mm:ss}");
            }

            return (errors.Count == 0, errors);
        }

        internal static bool IsValidMeterReadingFormat(string? meterReadValue)
        {
            if (string.IsNullOrWhiteSpace(meterReadValue))
            {
                return false;
            }

            var trimmed = meterReadValue.Trim();

            // Must be exactly 5 characters and all digits (allows leading zeros)
            return trimmed.Length == 5 && trimmed.All(char.IsDigit);
        }
    }
}
