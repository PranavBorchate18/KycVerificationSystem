/* Upgrades an EXISTING dbo.KYCVerificationHistory in place. Safe to run more than once.
   All existing history rows are preserved. No new tables are created. */
USE KycVerificationDb;
GO
IF COL_LENGTH('dbo.KYCVerificationHistory', 'ProviderReference') IS NULL
    ALTER TABLE dbo.KYCVerificationHistory ADD ProviderReference NVARCHAR(100) NULL;
GO
IF COL_LENGTH('dbo.KYCVerificationHistory', 'ApiResponseCode') IS NULL
    ALTER TABLE dbo.KYCVerificationHistory ADD ApiResponseCode NVARCHAR(30) NULL;
GO
IF COL_LENGTH('dbo.KYCVerificationHistory', 'ConsentCaptured') IS NULL
    ALTER TABLE dbo.KYCVerificationHistory
        ADD ConsentCaptured BIT NOT NULL CONSTRAINT DF_KYCVerificationHistory_Consent DEFAULT 0;
GO
IF COL_LENGTH('dbo.KYCVerificationHistory', 'ResponseSummary') IS NULL
    ALTER TABLE dbo.KYCVerificationHistory ADD ResponseSummary NVARCHAR(MAX) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_KYCVerificationHistory_Status' AND object_id = OBJECT_ID('dbo.KYCVerificationHistory'))
    CREATE INDEX IX_KYCVerificationHistory_Status ON dbo.KYCVerificationHistory(VerificationStatus);
GO
SELECT TABLE_SCHEMA, TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE';
GO
