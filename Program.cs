using KycVerificationSystem.Data;
using KycVerificationSystem.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<KycDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Admin/Login";
        options.AccessDeniedPath = "/Admin/Login";
        options.Cookie.Name = "KycVerification.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IDocumentVerificationProvider, DemoVerificationProvider>();
builder.Services.AddScoped<KycVerificationService>();
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

// Ensure the one application table exists in the database the user has already created.
// This deliberately avoids EnsureCreated(), which does not add missing tables to an
// already-existing database. No ASP.NET Identity or other application tables are created.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<KycDbContext>();
    await db.Database.ExecuteSqlRawAsync("""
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
        """);
}

app.Run();
