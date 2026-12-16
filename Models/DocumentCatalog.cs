namespace KycVerificationSystem.Models;

public record DocumentCatalogItem(string Code, string Name, string Category);

public static class DocumentCatalog
{
    public static readonly IReadOnlyList<DocumentCatalogItem> All = new List<DocumentCatalogItem>
    {
        new("AADHAAR", "Aadhaar Card", "Identity"),
        new("PAN", "PAN Card", "Identity"),
        new("VOTER_ID", "Voter ID Card", "Identity"),
        new("PASSPORT", "Passport", "Identity"),
        new("DRIVING_LICENCE", "Driving Licence", "Identity"),
        new("RATION_CARD", "Ration Card", "Address"),
        new("ELECTRICITY_BILL", "Electricity Bill", "Address"),
        new("WATER_BILL", "Water Bill", "Address"),
        new("TELEPHONE_BILL", "Telephone / Mobile Bill", "Address"),
        new("BANK_ACCOUNT", "Bank Account", "Financial"),
        new("BIRTH_CERTIFICATE", "Birth Certificate", "Education & Civil"),
        new("SCHOOL_LEAVING", "School Leaving Certificate", "Education & Civil"),
        new("MARKSHEET_10", "10th Marksheet", "Education & Civil"),
        new("MARKSHEET_12", "12th Marksheet", "Education & Civil"),
        new("GRADUATION", "Graduation Certificate", "Education & Civil"),
        new("CASTE", "Caste Certificate", "Government"),
        new("DOMICILE", "Domicile Certificate", "Government"),
        new("MARRIAGE", "Marriage Certificate", "Education & Civil"),
        new("DISABILITY", "Disability Certificate", "Government"),
        new("PENSION_PPO", "Pension Card / PPO", "Government"),
        new("MGNREGA_JOB_CARD", "Job Card (MGNREGA)", "Government"),
        new("GSTIN", "GST Number", "Business"),
        new("UDYAM", "Udyam Aadhaar", "Business"),
        new("MSME", "MSME Number", "Business"),
        new("AYUSHMAN", "Ayushman Bharat Card", "Health"),
        new("ABHA", "ABHA Health ID Card", "Health"),
        new("E_SHRAM", "E-Shram Card", "Government")
    };
}
