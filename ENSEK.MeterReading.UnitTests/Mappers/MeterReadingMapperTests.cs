using AutoFixture;
using ENSEK.MeterReading.Application.Mappers;
using ENSEK.MeterReading.Domain.InternalModels;
using FluentAssertions;

namespace ENSEK.MeterReading.UnitTests.Mappers
{
    public class MeterReadingMapperTests
    {
        private readonly Fixture _fixture;

        public MeterReadingMapperTests()
        {
            _fixture = new Fixture();
        }

        [Fact]
        public void MapMeterReadingCsvRecord()
        {
            // Arrange
            var meterReadingCsvRecord = _fixture.Build<MeterReadingCsvRecord>()
                .With(x => x.MeterReadingDateTime, "04/22/2019 12:25")
                .Create();

            // Act
            var result = MeterReadingMapper.MapMeterReadingCsvRecord(meterReadingCsvRecord);

            // Assert
            result.Should().NotBeNull();
            result.AccountId.Should().Be(meterReadingCsvRecord.AccountId);
            result.MeterReadingDateTime.Should().Be(DateTime.Parse(meterReadingCsvRecord.MeterReadingDateTime));
            result.MeterReadValue.Should().Be(meterReadingCsvRecord.MeterReadValue);
        }

        [Fact]
        public void MapMeterReadingCsvRecord_Null()
        {
            // Arrange
            MeterReadingCsvRecord meterReadingCsvRecord = null;

            // Act
            var result = MeterReadingMapper.MapMeterReadingCsvRecord(meterReadingCsvRecord);

            // Assert
            result.Should().BeNull();
        }
    }
}
