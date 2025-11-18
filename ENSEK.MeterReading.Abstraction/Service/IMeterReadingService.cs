using ENSEK.MeterReading.Contract;

namespace ENSEK.MeterReading.Abstraction.Service
{
    public interface IMeterReadingService
    {
        Task<MeterReadingUploadResult> ProcessMeterReadingsAsync(Stream fileStream);
    }
}
