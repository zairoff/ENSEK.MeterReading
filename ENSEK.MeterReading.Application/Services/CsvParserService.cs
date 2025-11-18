using CsvHelper;
using CsvHelper.Configuration;
using ENSEK.MeterReading.Abstraction.Service;
using System.Globalization;

namespace ENSEK.MeterReading.Application.Services
{
    public class CsvParserService : ICsvParserService
    {
        public async Task<List<T>> ParseCsvAsync<T>(Stream stream)
        {
            using var reader = new StreamReader(stream);
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                TrimOptions = TrimOptions.Trim,
                MissingFieldFound = null, // Ignore missing fields
                HeaderValidated = null, // Skip header validation
                BadDataFound = null // Handle bad data gracefully
            });

            var records = new List<T>();

            await foreach (var record in csv.GetRecordsAsync<T>())
            {
                records.Add(record);
            }

            return records;
        }
    }
}
