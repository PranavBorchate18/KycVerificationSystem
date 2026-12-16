/* Run this script in SQL Server Management Studio.
   Creates exactly ONE database and ONE user table for KYC verification history.
   Admin authentication is configuration/cookie based and does not create database tables.
*/
IF DB_ID(N'KycVerificationDb') IS NULL
    CREATE DATABASE KycVerificationDb;
GO
USE KycVerificationDb;
GO
IF OBJECT_ID(N'dbo.KYCVerificationHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KYCVerificationHistory
    (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_KYCVerificationHistory PRIMARY KEY,
        DocumentType NVARCHAR(80) NOT NULL,
        DocumentNumberMasked NVARCHAR(80) NOT NULL,
        VerificationStatus NVARCHAR(30) NOT NULL,
        VerificationResult NVARCHAR(1000) NOT NULL,
        VerificationSource NVARCHAR(30) NOT NULL,
        VerifiedBy NVARCHAR(256) NOT NULL,
        VerifiedOnUtc DATETIME2(0) NOT NULL CONSTRAINT DF_KYCVerificationHistory_VerifiedOnUtc DEFAULT SYSUTCDATETIME()
    );
    CREATE INDEX IX_KYCVerificationHistory_VerifiedOnUtc ON dbo.KYCVerificationHistory(VerifiedOnUtc DESC);
    CREATE INDEX IX_KYCVerificationHistory_DocumentType ON dbo.KYCVerificationHistory(DocumentType);
END;
GO
-- Verify: this should return exactly one user table.
SELECT TABLE_SCHEMA, TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE';
GO
