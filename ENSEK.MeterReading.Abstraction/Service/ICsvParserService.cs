namespace ENSEK.MeterReading.Abstraction.Service
{
    public interface ICsvParserService
    {
        Task<List<T>> ParseCsvAsync<T>(Stream stream);
    }
}
