/* Run only if the existing KYC table was created by the earlier project version.
   This adds a provider request reference column to the SAME table. */
USE KycVerificationDb;
GO
IF COL_LENGTH(N'dbo.KYCVerificationHistory', N'ProviderReference') IS NULL
    ALTER TABLE dbo.KYCVerificationHistory ADD ProviderReference NVARCHAR(100) NULL;
GO
