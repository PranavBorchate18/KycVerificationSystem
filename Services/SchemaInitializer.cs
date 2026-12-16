using KycVerificationSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace KycVerificationSystem.Services;

/// <summary>Idempotent startup upgrade of the single table. Never drops or rewrites existing rows.</summary>
public static class SchemaInitializer
{
    public static async Task EnsureAsync(KycDbContext db, ILogger logger)
    {
        string[] statements =
        {
            @"IF OBJECT_ID(N'dbo.KYCVerificationHistory', N'U') IS NULL
              CREATE TABLE dbo.KYCVerificationHistory (
                Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_KYCVerificationHistory PRIMARY KEY,
                DocumentType NVARCHAR(80) NOT NULL, DocumentNumberMasked NVARCHAR(80) NOT NULL,
                VerificationStatus NVARCHAR(30) NOT NULL, VerificationResult NVARCHAR(1000) NOT NULL,
                VerificationSource NVARCHAR(30) NOT NULL, ProviderReference NVARCHAR(100) NULL, ApiResponseCode NVARCHAR(30) NULL,
                ConsentCaptured BIT NOT NULL CONSTRAINT DF_KYCVerificationHistory_Consent DEFAULT 0,
                ResponseSummary NVARCHAR(MAX) NULL, VerifiedBy NVARCHAR(256) NOT NULL,
                VerifiedOnUtc DATETIME2(0) NOT NULL CONSTRAINT DF_KYCVerificationHistory_VerifiedOnUtc DEFAULT SYSUTCDATETIME())",
            "IF COL_LENGTH('dbo.KYCVerificationHistory','ProviderReference') IS NULL ALTER TABLE dbo.KYCVerificationHistory ADD ProviderReference NVARCHAR(100) NULL",
            "IF COL_LENGTH('dbo.KYCVerificationHistory','ApiResponseCode') IS NULL ALTER TABLE dbo.KYCVerificationHistory ADD ApiResponseCode NVARCHAR(30) NULL",
            "IF COL_LENGTH('dbo.KYCVerificationHistory','ConsentCaptured') IS NULL ALTER TABLE dbo.KYCVerificationHistory ADD ConsentCaptured BIT NOT NULL CONSTRAINT DF_KYCVerificationHistory_Consent DEFAULT 0",
            "IF COL_LENGTH('dbo.KYCVerificationHistory','ResponseSummary') IS NULL ALTER TABLE dbo.KYCVerificationHistory ADD ResponseSummary NVARCHAR(MAX) NULL",
            "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_KYCVerificationHistory_VerifiedOnUtc' AND object_id=OBJECT_ID('dbo.KYCVerificationHistory')) CREATE INDEX IX_KYCVerificationHistory_VerifiedOnUtc ON dbo.KYCVerificationHistory(VerifiedOnUtc DESC)",
            "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_KYCVerificationHistory_DocumentType' AND object_id=OBJECT_ID('dbo.KYCVerificationHistory')) CREATE INDEX IX_KYCVerificationHistory_DocumentType ON dbo.KYCVerificationHistory(DocumentType)",
            "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_KYCVerificationHistory_Status' AND object_id=OBJECT_ID('dbo.KYCVerificationHistory')) CREATE INDEX IX_KYCVerificationHistory_Status ON dbo.KYCVerificationHistory(VerificationStatus)"
        };
        try
        {
            foreach (var sql in statements) await db.Database.ExecuteSqlRawAsync(sql);
            logger.LogInformation("KYCVerificationHistory schema verified.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not verify/upgrade the database schema. Check the connection string and SQL permissions, or run Database/02_AlterExistingTable.sql manually.");
        }
    }
}
