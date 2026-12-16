# KycVerificationSystem

ASP.NET Core MVC (.NET 8) + SQL Server 2022. The application uses exactly one database (`KycVerificationDb`) and one application table (`dbo.KYCVerificationHistory`). It does not use ASP.NET Identity because Identity creates additional tables. Admin login is configuration-based and cookie authenticated.

## SQL Server
Server instance: `DESKTOP-TF2QVSE\SQLEXPRESS`
Database: `KycVerificationDb`

Your database has already been created. If the table is also present, no SQL action is needed.
- If you need to create both database and table on a fresh machine, run `Database/01_CreateDatabase.sql`.
- If the database exists but the table does not, run `Database/02_CreateTableOnly.sql`.
The application also checks for and creates only `dbo.KYCVerificationHistory` at startup. It does not create Identity or other application tables.

## Admin login
Default local development username: `admin`
Default local development password: `ChangeThis@12345`

Change the password before using this application outside a local development environment. Prefer environment variables:

```powershell
$env:Admin__Username = "admin"
$env:Admin__Password = "YOUR-UNIQUE-PASSWORD-AT-LEAST-12-CHARS"
dotnet run
```

## Run
1. Open `KycVerificationSystem.sln` (or `KycVerificationSystem.csproj`) in Visual Studio 2022.
2. Restore NuGet packages.
3. Confirm SQL Server Express is running and Windows account has permission to create/use `KycVerificationDb` (or execute the SQL script first).
4. Run the project.
5. Sign in at `/Admin/Login`.

## Database design
Only `dbo.KYCVerificationHistory` is used. Columns: `Id`, `DocumentType`, `DocumentNumberMasked`, `VerificationStatus`, `VerificationResult`, `VerificationSource`, `VerifiedBy`, `VerifiedOnUtc`.

The complete document number is passed to the provider adapter but is not persisted. Only a masked value is saved. This reduces exposure of Aadhaar, PAN, bank and other sensitive identifiers.

## Verification limitation
No provider credentials were supplied. The included provider is DEMO ONLY and always returns `Manual Review`; it does not contact UIDAI, PAN, GSTN, DigiLocker, banks, government portals or educational institutions. Real verification requires an authorized provider, contractual/API access, user consent and a provider-specific adapter. Never label a demo response as a real verified result.

## Notes
The Bootstrap CSS/JS references use a CDN, so the UI requires internet for Bootstrap styling/scripts unless those assets are downloaded and served locally. The server-side MVC/database features run locally when SQL Server and .NET 8 SDK are installed.
