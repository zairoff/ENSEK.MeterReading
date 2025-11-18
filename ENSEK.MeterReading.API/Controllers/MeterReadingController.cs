using ENSEK.MeterReading.Abstraction.Service;
using ENSEK.MeterReading.Contract;
using Microsoft.AspNetCore.Mvc;

namespace ENSEK.MeterReading.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MeterReadingController : ControllerBase
    {
        private readonly IMeterReadingService _meterReadingService;
        private readonly ILogger<MeterReadingController> _logger;

        public MeterReadingController(
            IMeterReadingService meterReadingService,
            ILogger<MeterReadingController> logger)
        {
            _meterReadingService = meterReadingService;
            _logger = logger;
        }

        /// <summary>
        /// Upload meter readings from a CSV file
        /// </summary>
        /// <param name="file">CSV file containing meter readings</param>
        /// <returns>Upload result with success and failure counts</returns>
        /// <response code="200">Returns the upload results</response>
        /// <response code="400">If the file is invalid or empty</response>
        /// <response code="500">If an internal error occurs</response>
        [HttpPost("meter-reading-uploads")]
        [ProducesResponseType(typeof(MeterReadingUploadResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UploadMeterReadings(IFormFile file)
        {
            _logger.LogInformation("Received meter reading upload request");

            // Validate file
            if (file == null || file.Length == 0)
            {
                _logger.LogWarning("Upload failed: No file provided");
                return BadRequest(new { message = "No file uploaded" });
            }

            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Upload failed: Invalid file type - {FileName}", file.FileName);
                return BadRequest(new { message = "Only CSV files are supported" });
            }

            try
            {
                using var stream = file.OpenReadStream();
                var result = await _meterReadingService.ProcessMeterReadingsAsync(stream);

                _logger.LogInformation("Upload completed. Success: {Success}, Failed: {Failed}", result.SuccessfulReadings, result.FailedReadings);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing meter reading upload");
                return StatusCode(500, new
                {
                    message = "An error occurred while processing the file",
                    details = ex.Message
                });
            }
        }

        /// <summary>
        /// Health check endpoint
        /// </summary>
        [HttpGet("health")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult HealthCheck()
        {
            return Ok(new { status = "Healthy", timestamp = DateTime.UtcNow });
        }
    }
}
