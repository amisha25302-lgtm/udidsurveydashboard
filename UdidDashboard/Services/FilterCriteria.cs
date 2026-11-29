using System.Globalization;
using UdidDashboard.Data;

namespace UdidDashboard.Services;

/// <summary>Every filter the State Nodal dashboard offers. Read from the query string.</summary>
public sealed class FilterCriteria
{
    /// <summary>"verified" (default, as per the access rule for the Nodal level) or "all" (monitoring view).</summary>
    public string Scope { get; set; } = "verified";
    public string? Status { get; set; }
    public string? District { get; set; }
    public string? SubArea { get; set; }
    public string? LocalBody { get; set; }
    public string? AreaType { get; set; }
    public string? Gender { get; set; }
    public string? AgeGroup { get; set; }
    public string? DisabilityType { get; set; }
    public string? Cause { get; set; }
    public string? PctBand { get; set; }
    public string? Udid { get; set; }            // yes / no / applied / notapplied
    public string? Certificate { get; set; }     // yes / no
    public string? Bpl { get; set; }             // yes / no
    public string? Education { get; set; }
    public string? Employment { get; set; }      // Government / Private / Not employed
    public string? Benefit { get; set; }         // yes / no
    public string? Scheme { get; set; }
    public string? EntryMode { get; set; }       // Online / Offline
    public string? Aadhaar { get; set; }         // yes / no
    public string? Quality { get; set; }         // pctMismatch / typeMismatch / noMobile / eligibleNoPension / certNoUdid / pendingOver7
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? Q { get; set; }

    public static FilterCriteria FromQuery(IQueryCollection q)
    {
        string? S(string k) => q.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v.ToString()) ? v.ToString().Trim() : null;
        DateTime? D(string k) => DateTime.TryParseExact(S(k), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

        return new FilterCriteria
        {
            Scope = S("scope") == "all" ? "all" : "verified",
            Status = S("status"),
            District = S("district"),
            SubArea = S("subArea"),
            LocalBody = S("localBody"),
            AreaType = S("areaType"),
            Gender = S("gender"),
            AgeGroup = S("ageGroup"),
            DisabilityType = S("disabilityType"),
            Cause = S("cause"),
            PctBand = S("pctBand"),
            Udid = S("udid"),
            Certificate = S("certificate"),
            Bpl = S("bpl"),
            Education = S("education"),
            Employment = S("employment"),
            Benefit = S("benefit"),
            Scheme = S("scheme"),
            EntryMode = S("entryMode"),
            Aadhaar = S("aadhaar"),
            Quality = S("quality"),
            From = D("from"),
            To = D("to"),
            Q = S("q"),
        };
    }

    /// <summary>Same filters without District / Block / GP, so the state map can always show every district.</summary>
    public FilterCriteria WithoutGeography()
    {
        var c = (FilterCriteria)MemberwiseClone();
        c.District = null; c.SubArea = null; c.LocalBody = null;
        return c;
    }

    /// <summary>Applies all filters. With <paramref name="ignoreStatus"/> the scope and status filters are skipped
    /// (used for the verification pipeline, which always shows every status).</summary>
    public IEnumerable<Beneficiary> Apply(IEnumerable<Beneficiary> src, bool ignoreStatus = false)
    {
        var x = src;
        if (!ignoreStatus)
        {
            if (Scope == "verified") x = x.Where(b => b.VerificationStatus == Data.Status.Verified);
            else if (Status != null) x = x.Where(b => b.VerificationStatus == Status);
        }
        if (District != null) x = x.Where(b => b.District == District);
        if (SubArea != null) x = x.Where(b => b.SubArea == SubArea);
        if (LocalBody != null) x = x.Where(b => b.Unit == LocalBody);
        if (AreaType != null) x = x.Where(b => b.AreaType == AreaType);
        if (Gender != null) x = x.Where(b => b.Gender == Gender);
        if (AgeGroup != null) x = x.Where(b => b.AgeGroup == AgeGroup);
        if (DisabilityType != null) x = x.Where(b => b.DisabilityType == DisabilityType);
        if (Cause != null) x = x.Where(b => b.DisabilitySince == Cause);
        if (PctBand != null) x = x.Where(b => b.PercentageBand == PctBand);
        x = Udid switch
        {
            "yes" => x.Where(b => b.HasUdid),
            "no" => x.Where(b => !b.HasUdid),
            "applied" => x.Where(b => !b.HasUdid && b.AppliedForUdid == true),
            "notapplied" => x.Where(b => !b.HasUdid && b.AppliedForUdid != true),
            _ => x
        };
        if (Certificate != null) x = x.Where(b => b.HasDisabilityCertificate == (Certificate == "yes"));
        if (Bpl != null) x = x.Where(b => b.IsBpl == (Bpl == "yes"));
        if (Education != null) x = x.Where(b => b.Education == Education);
        if (Employment != null) x = x.Where(b => b.EmploymentStatus == Employment);
        if (Benefit != null) x = x.Where(b => b.HasDepartmentBenefit == (Benefit == "yes"));
        if (Scheme != null) x = x.Where(b => b.Benefits.Any(s => s.Scheme == Scheme));
        if (EntryMode != null) x = x.Where(b => b.EntryMode == EntryMode);
        if (Aadhaar != null) x = x.Where(b => (b.AadhaarMasked != null) == (Aadhaar == "yes"));
        if (From != null) x = x.Where(b => b.EntryDateTime.Date >= From.Value);
        if (To != null) x = x.Where(b => b.EntryDateTime.Date <= To.Value);
        x = Quality switch
        {
            "pctMismatch" => x.Where(Checks.PctMismatch),
            "typeMismatch" => x.Where(Checks.TypeMismatch),
            "noMobile" => x.Where(b => b.Mobile == null),
            "eligibleNoPension" => x.Where(Checks.EligibleNoPension),
            "certNoUdid" => x.Where(b => b.HasDisabilityCertificate && !b.HasUdid),
            "pendingOver7" => x.Where(Checks.PendingOver7),
            _ => x
        };
        if (Q != null)
        {
            var q = Q;
            x = x.Where(b =>
                b.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                b.GuardianName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                b.SurveyId.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (b.UdidNumber?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (b.UdidEnrolmentNumber?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (b.Mobile?.Contains(q) ?? false) ||
                b.VillageOrWard.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                b.LocalBody.Contains(q, StringComparison.OrdinalIgnoreCase));
        }
        return x;
    }

    /// <summary>Human-readable list of the active filters (printed on the Excel summary sheet).</summary>
    public IEnumerable<(string Name, string Value)> Describe()
    {
        yield return ("Data scope", Scope == "verified" ? "Verified records only" : "All entries (all verification statuses)");
        var pairs = new (string, string?)[]
        {
            ("Verification status", Scope == "all" ? Status : null), ("District", District), ("Block / urban body", SubArea),
            ("Gram Panchayat / zone", LocalBody), ("Area type", AreaType), ("Gender", Gender), ("Age group", AgeGroup),
            ("Type of disability", DisabilityType), ("Since when", Cause), ("Disability %", PctBand), ("UDID", Udid),
            ("Disability certificate", Certificate), ("BPL", Bpl), ("Education", Education), ("Employment", Employment),
            ("Department benefit", Benefit), ("Scheme", Scheme), ("Entry mode", EntryMode), ("Aadhaar given", Aadhaar),
            ("Data check", Quality), ("Entry from", From?.ToString("dd-MMM-yyyy")), ("Entry to", To?.ToString("dd-MMM-yyyy")),
            ("Search", Q)
        };
        foreach (var (n, v) in pairs)
            if (v != null) yield return (n, v);
    }
}

public static class Checks
{
    public static bool PctMismatch(Beneficiary b) =>
        b.HasDisabilityCertificate && b.HasUdid && b.CertificatePercentage != b.UdidPercentage;

    public static bool TypeMismatch(Beneficiary b) =>
        b.HasUdid && b.UdidDisabilityType != null && b.UdidDisabilityType != b.DisabilityType;

    /// <summary>Adult, BPL, benchmark disability (40%+) but not receiving disability pension.</summary>
    public static bool EligibleNoPension(Beneficiary b) =>
        b.Age >= 18 && b.IsBpl && b.Benchmark && !b.HasPension;

    public static bool PendingOver7(Beneficiary b) =>
        b.VerificationStatus == Status.Pending && (DemoData.Today - b.EntryDateTime.Date).TotalDays > 7;
}
