using Microsoft.AspNetCore.Http;

namespace ENSEK.MeterReading.Contract
{
    public class MeterReadingUploadCommand
    {
        public IFormFile File { get; set; }
    }
}
