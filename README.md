# ENSEK Meter Reading API

A RESTful API for uploading and processing electricity meter readings from CSV files. Built with .NET 8, Entity Framework Core, and following Clean Architecture principles.

## 📋 Table of Contents

- [Overview](#overview)
- [Features](#features)
- [Architecture](#architecture)
- [Technologies](#technologies)
- [Prerequisites](#prerequisites)
- [Getting Started](#getting-started)
- [API Endpoints](#api-endpoints)
- [Database Schema](#database-schema)
- [Validation Rules](#validation-rules)
- [Testing](#testing)
- [Project Structure](#project-structure)
- [Configuration](#configuration)
- [Known Limitations](#known-limitations)

## 🎯 Overview

The ENSEK Meter Reading API provides a robust solution for importing and validating electricity meter readings. The system ensures data integrity through comprehensive validation rules and provides detailed feedback on successful and failed imports.

## ✨ Features

- ✅ **CSV File Upload** - Upload meter readings via REST API
- ✅ **Comprehensive Validation** - Multiple validation layers ensure data quality
- ✅ **Batch Processing** - Efficient processing of large CSV files
- ✅ **Data Integrity** - Prevents duplicates and ensures chronological consistency
- ✅ **Detailed Reporting** - Returns success/failure counts with error details
- ✅ **Swagger Documentation** - Interactive API documentation
- ✅ **Structured Logging** - Serilog integration for comprehensive logging
- ✅ **Clean Architecture** - Well-organized, maintainable codebase

## 🏗️ Architecture

The solution follows **Clean Architecture** principles with clear separation of concerns:

```
┌─────────────────────────────────────────────────┐
│              API Layer                          │
│          (Controllers, Extensions)              │
└─────────────────┬───────────────────────────────┘
                  │
┌─────────────────▼───────────────────────────────┐
│          Application Layer                      │
│        (Services, Business Logic)               │
└─────────────────┬───────────────────────────────┘
                  │
┌─────────────────▼───────────────────────────────┐
│         Infrastructure Layer                    │
│     (Repositories, EF Core, CSV Parsing)        │
└─────────────────┬───────────────────────────────┘
                  │
┌─────────────────▼───────────────────────────────┐
│            Domain Layer                         │
│        (Entities, Interfaces)                   │
└─────────────────────────────────────────────────┘
```

## 🛠️ Technologies

- **.NET 8** - Latest LTS framework
- **ASP.NET Core Web API** - RESTful API framework
- **Entity Framework Core 8.0** - ORM for database operations
- **SQL Server** - Relational database (LocalDB for development)
- **CsvHelper** - CSV parsing library
- **Serilog** - Structured logging
- **Swagger/OpenAPI** - API documentation
- **xUnit** - Unit testing framework
- **NSubstitute** - Mocking framework
- **FluentAssertions** - Assertion library

## 📋 Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server LocalDB](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb) or SQL Server
- [Visual Studio 2022](https://visualstudio.microsoft.com/) or [VS Code](https://code.visualstudio.com/) (optional)
- Git

## 🚀 Getting Started

### 1. Clone the Repository

```bash
git clone <repository-url>
cd ENSEK.MeterReading
```

### 2. Restore Dependencies

```bash
dotnet restore
```

### 3. Update Database Connection String

Update `appsettings.json` in the API project if needed:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=EnsekMeterReadingDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  }
}
```

### 4. Apply Database Migrations

```bash
cd src/ENSEK.MeterReading.API
dotnet ef database update --project ../ENSEK.MeterReading.Infrastructure
```

### 5. Add CSV Data Files

Place the following CSV files in `src/ENSEK.MeterReading.API/Data/`:
- `Test_Accounts.csv` - Account master data (for seeding)
- `Meter_Reading.csv` - Sample meter readings (for testing)

**CSV Format:**

`Test_Accounts.csv`:
```csv
AccountId,FirstName,LastName
2344,Tommy,Test
2345,Barry,Test
2346,Sally,Test
```

`Meter_Reading.csv`:
```csv
AccountId,MeterReadingDateTime,MeterReadValue
2344,22/04/2019 12:25,01002
2345,22/04/2019 12:25,01003
```

### 6. Run the Application

```bash
dotnet run
```

The API will start and automatically:
- Apply any pending migrations
- Seed the database with accounts from `Test_Accounts.csv`
- Open Swagger UI at `https://localhost:7291/swagger`

### 7. Access Swagger UI

Open your browser and navigate to:
- **HTTPS**: `https://localhost:7291/swagger`
- **HTTP**: `http://localhost:5281/swagger`

## 📚 API Endpoints

### Upload Meter Readings

**Endpoint:** `POST /api/MeterReading/meter-reading-uploads`

**Description:** Upload a CSV file containing meter readings

**Request:**
- Content-Type: `multipart/form-data`
- Body: CSV file with columns: `AccountId`, `MeterReadingDateTime`, `MeterReadValue`

**Response:**
```json
{
  "successfulReadings": 25,
  "failedReadings": 10,
  "errors": [
    "Account 9999: Account does not exist",
    "Account 2344: Duplicate reading - same datetime already exists for this account"
  ],
  "message": "Successfully imported 25 readings. Failed: 10"
}
```

**Status Codes:**
- `200 OK` - File processed (includes partial success)
- `400 Bad Request` - Invalid file or no file provided
- `500 Internal Server Error` - Server error

### Health Check

**Endpoint:** `GET /api/MeterReading/health`

**Description:** Check API health status

**Response:**
```json
{
  "status": "Healthy",
  "timestamp": "2024-11-18T10:30:00Z"
}
```

## 🗄️ Database Schema

### Accounts Table

| Column      | Type          | Description           |
|-------------|---------------|-----------------------|
| AccountId   | INT (PK)      | Unique account ID     |
| FirstName   | NVARCHAR(100) | Account holder's first name |
| LastName    | NVARCHAR(100) | Account holder's last name  |

### MeterReadings Table (AccountMeterReading)

| Column               | Type          | Description                    |
|----------------------|---------------|--------------------------------|
| Id                   | INT (PK, Identity) | Auto-generated primary key |
| AccountId            | INT (FK)      | References Accounts(AccountId) |
| MeterReadingDateTime | DATETIME2     | Reading timestamp              |
| MeterReadValue       | CHAR(5)       | 5-digit meter reading (NNNNN)  |

**Constraints:**
- Unique index on `(AccountId, MeterReadingDateTime)` prevents duplicate readings
- Foreign key relationship with CASCADE DELETE

## ✅ Validation Rules

The system validates each meter reading against the following rules:

### 1. Basic Format Validation
- ✅ **AccountId** must be greater than 0
- ✅ **MeterReadingDateTime** must be a valid date format (supports `dd/MM/yyyy HH:mm`, `MM/dd/yyyy HH:mm`)
- ✅ **MeterReadValue** must be exactly 5 digits (allows leading zeros, e.g., "01002")

### 2. Business Rule Validation
- ✅ **Account Existence** - Account must exist in the database
- ✅ **No Duplicates** - Cannot have duplicate readings for same account and datetime
- ✅ **Chronological Order** - New readings cannot be older than the latest existing reading

### Validation Example

**Valid Reading:**
```csv
2344,22/04/2019 12:25,01002
```

**Invalid Readings:**
```csv
9999,22/04/2019 12:25,01002    # Account doesn't exist
2344,invalid-date,01002         # Invalid date format
2344,22/04/2019 12:25,XXXXX     # Invalid meter value (not 5 digits)
2344,22/04/2019 12:25,123       # Invalid meter value (too short)
```

## 🧪 Testing

### Run All Tests

```bash
dotnet test
```

### Run Specific Test Project

```bash
# Unit Tests
dotnet test tests/ENSEK.MeterReading.UnitTests

# Integration Tests
dotnet test tests/ENSEK.MeterReading.IntegrationTests
```

### Test Coverage

The solution includes comprehensive test coverage:

- **Unit Tests** - Service layer, validation logic, and format validation
- **Repository Tests** - Database operations with in-memory database
- **Integration Tests** - End-to-end workflow testing

**Test Projects:**
- `ENSEK.MeterReading.UnitTests` - 50+ unit tests
- `ENSEK.MeterReading.IntegrationTests` - End-to-end integration tests

### Generate Coverage Report

```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

## 📁 Project Structure

```
ENSEK.MeterReading/
│
├── src/
│   ├── ENSEK.MeterReading.API/
│   │   ├── Controllers/           # API controllers
│   │   ├── Extensions/            # Service registration extensions
│   │   ├── Data/                  # CSV seed files
│   │   └── Program.cs             # Application entry point
│   │
│   ├── ENSEK.MeterReading.Application/
│   │   ├── Services/              # Business logic services
│   │   └── Mappers/               # Object mapping
│   │
│   ├── ENSEK.MeterReading.Infrastructure/
│   │   ├── Data/                  # DbContext and configuration
│   │   ├── Repositories/          # Data access layer
│   │   └── Migrations/            # EF Core migrations
│   │
│   └── ENSEK.MeterReading.Domain/
│       ├── Entities/              # Domain entities
│       └── InternalModels/        # Internal models
│
└── tests/
    ├── ENSEK.MeterReading.UnitTests/
    │   ├── Services/              # Service layer tests
    │   └── Repositories/          # Repository tests
    │
    └── ENSEK.MeterReading.IntegrationTests/
        └── Controllers/           # Integration tests
```

## ⚙️ Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=EnsekMeterReadingDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.Hosting.Lifetime": "Information",
        "Microsoft.EntityFrameworkCore": "Warning"
      }
    }
  },
  "AllowedHosts": "*"
}
```

### Logging

Logs are written to:
- **Console** - Structured console output
- **File** - `logs/meterreading-{Date}.log` with daily rolling

Log levels can be adjusted in `appsettings.json` under the `Serilog` section.

## 🔧 Development

### Adding New Migrations

```bash
dotnet ef migrations add MigrationName --project src/ENSEK.MeterReading.Infrastructure --startup-project src/ENSEK.MeterReading.API
```

### Updating Database

```bash
dotnet ef database update --project src/ENSEK.MeterReading.Infrastructure --startup-project src/ENSEK.MeterReading.API
```

### Dropping Database

```bash
dotnet ef database drop --project src/ENSEK.MeterReading.Infrastructure --startup-project src/ENSEK.MeterReading.API --force
```

## 📝 Known Limitations

1. **Date Format** - Currently supports `dd/MM/yyyy HH:mm` and `MM/dd/yyyy HH:mm` formats. Other formats will fail validation.

2. **Single File Upload** - API processes one CSV file at a time. Batch file uploads are not supported.

3. **Memory Constraints** - Very large CSV files (100k+ rows) may cause memory issues. Consider chunked processing for production use.

4. **AccountId Non-Identity** - AccountId is not auto-generated as it comes from external systems. Manual ID management is required.

5. **Batch Save** - All valid readings are saved in a single transaction. If the batch save fails, all readings in that upload are marked as failed.

## 🎯 Design Decisions

### Why Batch Save?

The service uses batch saving (saving all valid readings in one transaction) instead of individual saves for:
- **Performance** - 1 database call vs N calls
- **Transaction Consistency** - All-or-nothing approach
- **Reduced Database Load** - Fewer round trips

### Why In-Memory Date Parsing?

Date parsing happens in memory before database operations to:
- **Fail Fast** - Catch format errors early
- **Better Error Messages** - Provide specific validation feedback
- **Database Independence** - No reliance on SQL date functions

### Why AccountId Not Identity?

AccountId is configured as `ValueGeneratedNever()` because:
- **External System Integration** - IDs come from external CRM/billing systems
- **Data Migration** - Preserves existing IDs during imports
- **Predictable IDs** - Testing and debugging with known IDs

## 👤 Author

Claude AI used to complete the task.

