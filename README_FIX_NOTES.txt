KycVerificationSystem - corrected source package

Corrections applied:
1. Standardized the C# entity name to KycVerificationHistory (matching the service, DbContext, and Razor views).
2. Corrected ApplicationDbContext's DbSet and model references to the same entity name.
3. Kept the SQL table name dbo.KYCVerificationHistory unchanged, so the existing database schema is preserved.
4. Kept the demo verification provider explicit: it records Manual Review and does not claim to query government/issuer systems.

IMPORTANT ABOUT THE PROVIDED SCREENSHOT:
The screenshot shows DocumentValidator.cs, HyperVergeVendorValidationProvider.cs, DocumentDefinition, and IHyperVergeValidationProvider. Those files/types are not present in the uploaded KycVerificationSystem(6).zip. The uploaded ZIP instead contains IDocumentVerificationProvider and DemoVerificationProvider. Therefore, the screenshot's HyperVerge/DocumentValidator-specific errors cannot be repaired in those absent files from this archive. The fixes in this package address the actual inconsistent entity naming found in the uploaded source.

Open KycVerificationSystem.sln in Visual Studio 2022, restore NuGet packages, then Build > Rebuild Solution. If your local project still contains the extra HyperVerge/DocumentValidator files shown in the screenshot, send that exact current project ZIP to reconcile those additional files too.

Database:
The application continues using dbo.KYCVerificationHistory and does not rename or drop the existing table.
