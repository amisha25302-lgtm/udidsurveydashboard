using System.Text.Json.Serialization;

namespace UdidDashboard.Data;

/// <summary>
/// One survey record. Field groups follow the NIC draft:
/// Part A (officer who entered it), Part B (beneficiary, fields 1-35) and Part C (verification by AD / DD).
/// </summary>
public sealed class Beneficiary
{
    public int Id { get; set; }
    public string SurveyId { get; set; } = "";

    // ---------- Part A : Officer details (auto-filled from the field officer's login) ----------
    public string EntryOfficerName { get; set; } = "";
    public string EntryOfficerLevel { get; set; } = "Field";
    public string EntryOfficerDesignation { get; set; } = "";
    public string EntryOfficerMobile { get; set; } = "";
    public string EntryOfficerDistrict { get; set; } = "";
    public string EntryOfficerJurisdiction { get; set; } = "";
    public DateTime EntryDateTime { get; set; }
    /// <summary>Online, or Offline (captured on the phone and synced later).</summary>
    public string EntryMode { get; set; } = "Online";
    public DateTime? SyncedAt { get; set; }

    // ---------- Part B : Personal details (1-6) ----------
    public string FullName { get; set; } = "";
    public string GuardianRelation { get; set; } = "Father";   // Father / Husband / Guardian
    public string GuardianName { get; set; } = "";
    public string Gender { get; set; } = "";                     // Male / Female / Transgender
    public DateTime? DateOfBirth { get; set; }
    public int Age { get; set; }
    public string? Mobile { get; set; }
    /// <summary>Optional, only with consent. Stored masked: only the last 4 digits are kept.</summary>
    public string? AadhaarMasked { get; set; }

    // ---------- Address (7-11) ----------
    public string AreaType { get; set; } = "Rural";             // Rural / Urban
    public string VillageOrWard { get; set; } = "";
    public string LocalBodyType { get; set; } = "";              // Gram Panchayat / Nagar Panchayat / Nagar Nigam
    public string LocalBody { get; set; } = "";
    public string? Zone { get; set; }
    public string? Block { get; set; }                           // Janpad, rural only
    public string District { get; set; } = "";

    // ---------- BPL (12-13) ----------
    public string BplList { get; set; } = "";                    // BPL list 2002 (rural) / BPL list 2007 (urban)
    public bool IsBpl { get; set; }
    public string? BplNumber { get; set; }

    // ---------- Education (14-15) ----------
    public string Education { get; set; } = "";
    public string? SubjectStream { get; set; }

    // ---------- Employment (16-20) ----------
    public bool IsGovtEmployee { get; set; }
    public string? GovtEmploymentType { get; set; }             // Government (paid) / Aided
    public string? GovtPost { get; set; }
    public bool IsPrivateEmployee { get; set; }
    public string? PrivateRole { get; set; }

    // ---------- Disability (21-25) ----------
    public bool HasDisabilityCertificate { get; set; }
    public string? CertificateNumber { get; set; }
    public int? CertificatePercentage { get; set; }
    public string DisabilityType { get; set; } = "";
    public string DisabilitySince { get; set; } = "";            // By birth / Illness / Accident / Old age / Other

    // ---------- UDID (26-31) ----------
    public bool HasUdid { get; set; }
    public string? UdidNumber { get; set; }
    public int? UdidPercentage { get; set; }
    public string? UdidDisabilityType { get; set; }
    public string? UdidCardPhoto { get; set; }
    public bool? AppliedForUdid { get; set; }
    public string? UdidEnrolmentNumber { get; set; }

    // ---------- Department benefits (32-34) ----------
    public bool HasDepartmentBenefit { get; set; }
    public List<BenefitTaken> Benefits { get; set; } = new();

    // ---------- Consent (35) ----------
    public bool Consent { get; set; }

    // ---------- Part C : Verification (AD / DD) ----------
    public string VerificationStatus { get; set; } = Status.Pending;
    public string? VerifiedBy { get; set; }
    public string? VerifierDesignation { get; set; }
    public DateTime? VerificationDate { get; set; }
    public string? Remarks { get; set; }

    // ---------- Derived values used by the dashboard ----------
    /// <summary>Block for rural records, the urban local body for urban records.</summary>
    public string SubArea => AreaType == "Rural" ? (Block ?? "") : LocalBody;
    /// <summary>Third drill-down level: Gram Panchayat (rural), zone or ward (urban).</summary>
    public string Unit => AreaType == "Rural" ? $"GP {LocalBody}" : (Zone ?? VillageOrWard);
    /// <summary>UDID percentage when available, otherwise the certificate percentage.</summary>
    public int? EffectivePercentage => UdidPercentage ?? CertificatePercentage;
    public string AgeGroup => Lookups.AgeGroupOf(Age);
    public string PercentageBand => Lookups.PercentageBandOf(EffectivePercentage);
    public string EmploymentStatus => IsGovtEmployee ? "Government" : IsPrivateEmployee ? "Private" : "Not employed";
    public string UdidStatus => HasUdid ? "Has UDID" : AppliedForUdid == true ? "Applied (awaiting)" : "Not applied";
    [JsonIgnore] public bool Benchmark => (EffectivePercentage ?? 0) >= 40;
    [JsonIgnore] public bool HasPension => Benefits.Any(b => b.Scheme == Lookups.Pension);
}

public sealed record BenefitTaken(string Scheme, int Year, string? OtherDetail = null);

public static class Status
{
    public const string Pending = "Pending Verification";
    public const string Verified = "Verified";
    public const string Returned = "Returned for Correction";
    public const string Rejected = "Rejected";
    public static readonly string[] All = { Pending, Verified, Returned, Rejected };
}

public static class Lookups
{
    public const string Pension = "Disability Pension";

    /// <summary>The 21 specified disabilities under the RPwD Act, 2016.</summary>
    public static readonly string[] DisabilityTypes =
    {
        "Locomotor Disability", "Blindness", "Low Vision", "Hearing Impairment", "Speech & Language Disability",
        "Intellectual Disability", "Mental Illness", "Sickle Cell Disease", "Multiple Disabilities (incl. Deaf-Blindness)",
        "Cerebral Palsy", "Leprosy Cured Person", "Dwarfism", "Autism Spectrum Disorder", "Muscular Dystrophy",
        "Chronic Neurological Conditions", "Specific Learning Disabilities", "Multiple Sclerosis", "Thalassemia",
        "Hemophilia", "Acid Attack Victim", "Parkinson's Disease"
    };

    public static readonly string[] EducationLevels =
    {
        "Illiterate", "Literate (no formal schooling)", "Primary (5th)", "Middle (8th)", "10th", "12th",
        "ITI", "Diploma", "Graduate", "Post-graduate", "Above post-graduate"
    };

    public static readonly string[] Causes = { "By birth", "Illness", "Accident", "Old age", "Other" };

    public static readonly string[] Schemes =
    {
        Pension, "Scholarship", "Aids & Equipment", "Self-employment Loan", "Housing", "Marriage Incentive", "Other"
    };

    public static readonly string[] AgeGroups = { "0-17", "18-40", "41-59", "60+" };
    public static readonly string[] PercentageBands = { "Below 40%", "40-59%", "60-79%", "80-100%", "Not assessed" };

    public static string AgeGroupOf(int age) => age < 18 ? "0-17" : age <= 40 ? "18-40" : age < 60 ? "41-59" : "60+";

    public static string PercentageBandOf(int? p) => p switch
    {
        null => "Not assessed",
        < 40 => "Below 40%",
        < 60 => "40-59%",
        < 80 => "60-79%",
        _ => "80-100%"
    };
}
