using ENSEK.MeterReading.Domain.Entities;
using ENSEK.MeterReading.Domain.InternalModels;
using System.Globalization;

namespace ENSEK.MeterReading.Application.Mappers
{
    public static class MeterReadingMapper
    {
        private static readonly string[] parseFormats =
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

        public static AccountMeterReading MapMeterReadingCsvRecord(MeterReadingCsvRecord meterReadingCsvRecord)
        {
            if (meterReadingCsvRecord == null)
            {
                return default!;
            }            

            if (!DateTime.TryParseExact(
                meterReadingCsvRecord.MeterReadingDateTime,
                parseFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDateTime))
            {
                return default!;
            }

            return new AccountMeterReading
            {
                AccountId = meterReadingCsvRecord.AccountId,
                MeterReadValue = meterReadingCsvRecord.MeterReadValue,
                MeterReadingDateTime = parsedDateTime
            };
        }
    }
}
