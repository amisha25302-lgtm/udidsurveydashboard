using UdidDashboard.Data;

namespace UdidDashboard.Services;

public sealed record CountRow(string Label, int Total, int Udid);
public sealed record ValueRow(string Label, int Value);

public sealed record GeoRow(
    string Label, int Total, int Udid, int NoUdid, int Applied, int Cert, int CertNoUdid,
    int Benefit, int Bpl, double? AvgPct, int Pending, int Returned, int Rejected, int AllEntries);

public sealed class DashboardService
{
    private readonly IReadOnlyList<Beneficiary> _all = DemoData.Beneficiaries;

    // -------------------------------------------------------------------------------- meta
    public object GetMeta() => new
    {
        Districts = DemoData.Districts.Select(d => new
        {
            d.Name,
            SubAreas = d.Blocks.Select(b => new { Name = b, Kind = "Block (Janpad)" })
                .Concat(d.UrbanBodies.Select(u => new { Name = u.FullName, Kind = u.Type }))
        }),
        Lookups.DisabilityTypes,
        Lookups.EducationLevels,
        Lookups.Causes,
        Lookups.Schemes,
        Lookups.AgeGroups,
        Lookups.PercentageBands,
        Statuses = Status.All,
        SurveyStart = DemoData.SurveyStart,
        Today = DemoData.Today,
        LastSync = _all.Max(b => b.SyncedAt ?? b.EntryDateTime),
        TotalRecords = _all.Count
    };

    public Beneficiary? Get(int id) => _all.FirstOrDefault(b => b.Id == id);

    // -------------------------------------------------------------------------------- summary
    public object GetSummary(FilterCriteria f)
    {
        var list = f.Apply(_all).ToList();
        var pipelineSet = f.Apply(_all, ignoreStatus: true).ToList();

        int total = list.Count;
        int C(Func<Beneficiary, bool> p) => list.Count(p);

        var kpis = new
        {
            Total = total,
            WithUdid = C(b => b.HasUdid),
            WithoutUdid = C(b => !b.HasUdid),
            AppliedAwaiting = C(b => !b.HasUdid && b.AppliedForUdid == true),
            NotApplied = C(b => !b.HasUdid && b.AppliedForUdid != true),
            CertHolders = C(b => b.HasDisabilityCertificate),
            CertNoUdid = C(b => b.HasDisabilityCertificate && !b.HasUdid),
            NoCertNoUdid = C(b => !b.HasDisabilityCertificate && !b.HasUdid),
            Benchmark = C(b => b.Benchmark),
            Bpl = C(b => b.IsBpl),
            BenefitCovered = C(b => b.HasDepartmentBenefit),
            Pension = C(b => b.HasPension),
            EligibleNoPension = C(Checks.EligibleNoPension),
            BplNoBenefit = C(b => b.IsBpl && !b.HasDepartmentBenefit),
            BenchmarkNoBenefit = C(b => b.Benchmark && !b.HasDepartmentBenefit),
            UdidWithBenefit = C(b => b.HasUdid && b.HasDepartmentBenefit),
            NoUdidWithBenefit = C(b => !b.HasUdid && b.HasDepartmentBenefit),
            Students = C(b => b.Benefits.Any(x => x.Scheme == "Scholarship")),
            AvgPct = Avg(list),
            Employed = C(b => b.IsGovtEmployee || b.IsPrivateEmployee),
            GovtEmployed = C(b => b.IsGovtEmployee),
            PrivateEmployed = C(b => b.IsPrivateEmployee),
            WorkingAge = C(b => b.Age is >= 18 and < 60),
            Aadhaar = C(b => b.AadhaarMasked != null),
            Mobile = C(b => b.Mobile != null),
            Women = C(b => b.Gender == "Female"),
            Transgender = C(b => b.Gender == "Transgender"),
            Children = C(b => b.Age < 18),
            Elderly = C(b => b.Age >= 60),
            Rural = C(b => b.AreaType == "Rural"),
            Urban = C(b => b.AreaType == "Urban"),
            Severe = C(b => (b.EffectivePercentage ?? 0) >= 80),
            Offline = C(b => b.EntryMode == "Offline"),
        };

        var pipeline = new
        {
            Total = pipelineSet.Count,
            Pending = pipelineSet.Count(b => b.VerificationStatus == Status.Pending),
            Verified = pipelineSet.Count(b => b.VerificationStatus == Status.Verified),
            Returned = pipelineSet.Count(b => b.VerificationStatus == Status.Returned),
            Rejected = pipelineSet.Count(b => b.VerificationStatus == Status.Rejected),
            PendingOver7 = pipelineSet.Count(Checks.PendingOver7),
            AvgDaysToVerify = pipelineSet.Where(b => b.VerificationDate != null)
                .Select(b => (b.VerificationDate!.Value - b.EntryDateTime).TotalDays)
                .DefaultIfEmpty(0).Average()
        };

        var (geoLevel, geoKey) = GeoLevel(f);

        var trendDays = Enumerable.Range(0, (DemoData.Today - DemoData.SurveyStart).Days + 1)
            .Select(i => DemoData.SurveyStart.AddDays(i));
        var byDay = list.GroupBy(b => b.EntryDateTime.Date).ToDictionary(g => g.Key, g => (g.Count(), g.Count(b => b.HasUdid)));

        return new
        {
            Kpis = kpis,
            Pipeline = pipeline,
            GeoLevel = geoLevel,
            Geo = Geo(list, pipelineSet, geoKey),
            MapDistricts = f.District == null
                ? Geo(list, pipelineSet, b => b.District)
                : Geo(f.WithoutGeography().Apply(_all).ToList(), f.WithoutGeography().Apply(_all, ignoreStatus: true).ToList(), b => b.District),
            ByType = CountBy(list, b => b.DisabilityType, Lookups.DisabilityTypes),
            ByGender = CountBy(list, b => b.Gender, new[] { "Male", "Female", "Transgender" }),
            ByAge = CountBy(list, b => b.AgeGroup, Lookups.AgeGroups),
            ByArea = CountBy(list, b => b.AreaType, new[] { "Rural", "Urban" }),
            ByEducation = CountBy(list, b => b.Education, Lookups.EducationLevels),
            ByCause = CountBy(list, b => b.DisabilitySince, Lookups.Causes),
            ByPctBand = CountBy(list, b => b.PercentageBand, Lookups.PercentageBands),
            ByEmployment = CountBy(list, b => b.EmploymentStatus, new[] { "Government", "Private", "Not employed" }),
            ByBpl = CountBy(list, b => b.IsBpl ? "BPL" : "Non-BPL", new[] { "BPL", "Non-BPL" }),
            ByCert = CountBy(list, b => b.HasDisabilityCertificate ? "Certificate issued" : "No certificate", new[] { "Certificate issued", "No certificate" }),
            BySchemes = Lookups.Schemes.Select(s => new ValueRow(s, list.Count(b => b.Benefits.Any(x => x.Scheme == s)))),
            BenefitYears = list.SelectMany(b => b.Benefits).GroupBy(x => x.Year).OrderBy(g => g.Key)
                .Select(g => new ValueRow(g.Key.ToString(), g.Count())),
            Trend = trendDays.Select(d => new
            {
                Date = d.ToString("yyyy-MM-dd"),
                Entries = byDay.TryGetValue(d, out var v) ? v.Item1 : 0,
                Udid = byDay.TryGetValue(d, out var w) ? w.Item2 : 0
            }),
            Quality = new
            {
                PctMismatch = C(Checks.PctMismatch),
                TypeMismatch = C(Checks.TypeMismatch),
                NoMobile = C(b => b.Mobile == null),
                NoAadhaar = C(b => b.AadhaarMasked == null),
                Offline = kpis.Offline,
                PendingOver7 = pipeline.PendingOver7,
                Returned = pipeline.Returned,
                Rejected = pipeline.Rejected
            },
            Officers = pipelineSet
                .GroupBy(b => (b.EntryOfficerName, b.EntryOfficerDesignation, b.EntryOfficerJurisdiction, b.District))
                .Select(g => new
                {
                    Name = g.Key.EntryOfficerName,
                    Designation = g.Key.EntryOfficerDesignation,
                    Jurisdiction = g.Key.EntryOfficerJurisdiction,
                    g.Key.District,
                    Entries = g.Count(),
                    Pending = g.Count(b => b.VerificationStatus == Status.Pending),
                    Returned = g.Count(b => b.VerificationStatus == Status.Returned),
                    Rejected = g.Count(b => b.VerificationStatus == Status.Rejected),
                    Udid = g.Count(b => b.HasUdid),
                    LastEntry = g.Max(b => b.EntryDateTime)
                })
                .OrderByDescending(o => o.Entries).ToList()
        };
    }

    // -------------------------------------------------------------------------------- register
    public object GetRecords(FilterCriteria f, int page, int size, string? sort, string? dir)
    {
        size = Math.Clamp(size, 10, 200);
        var list = Sort(f.Apply(_all), sort, dir).ToList();
        var pages = Math.Max(1, (int)Math.Ceiling(list.Count / (double)size));
        page = Math.Clamp(page, 1, pages);
        return new
        {
            Total = list.Count,
            Page = page,
            Pages = pages,
            Size = size,
            Rows = list.Skip((page - 1) * size).Take(size).Select(ToRow)
        };
    }

    private static object ToRow(Beneficiary b) => new
    {
        b.Id, b.SurveyId, b.FullName, Guardian = $"{b.GuardianName} ({b.GuardianRelation})", b.Gender, b.Age,
        b.District, b.SubArea, b.Unit, b.VillageOrWard, b.AreaType, b.Mobile,
        b.DisabilityType, Pct = b.EffectivePercentage, b.DisabilitySince,
        Cert = b.HasDisabilityCertificate, b.HasUdid, b.UdidNumber, b.UdidStatus, b.UdidEnrolmentNumber,
        b.IsBpl, b.Education, Employment = b.EmploymentStatus,
        Benefits = string.Join(", ", b.Benefits.Select(x => x.Scheme)),
        Status = b.VerificationStatus, EntryDate = b.EntryDateTime, b.EntryMode, Officer = b.EntryOfficerName, b.Remarks
    };

    private static IEnumerable<Beneficiary> Sort(IEnumerable<Beneficiary> x, string? sort, string? dir)
    {
        Func<Beneficiary, object?> key = sort switch
        {
            "surveyId" => b => b.SurveyId,
            "fullName" => b => b.FullName,
            "gender" => b => b.Gender,
            "age" => b => b.Age,
            "district" => b => b.District,
            "subArea" => b => b.SubArea,
            "disabilityType" => b => b.DisabilityType,
            "pct" => b => b.EffectivePercentage ?? -1,
            "hasUdid" => b => b.UdidStatus,
            "isBpl" => b => b.IsBpl,
            "education" => b => Array.IndexOf(Lookups.EducationLevels, b.Education),
            "employment" => b => b.EmploymentStatus,
            "status" => b => b.VerificationStatus,
            "officer" => b => b.EntryOfficerName,
            _ => b => b.EntryDateTime
        };
        return dir == "asc" ? x.OrderBy(key).ThenBy(b => b.Id) : x.OrderByDescending(key).ThenBy(b => b.Id);
    }

    // -------------------------------------------------------------------------------- Excel export
    public (byte[] Bytes, string FileName) ExportExcel(FilterCriteria f, string? kind)
    {
        var list = f.Apply(_all).OrderBy(b => b.District).ThenBy(b => b.SubArea).ThenBy(b => b.Unit).ThenBy(b => b.FullName).ToList();
        var pipelineSet = f.Apply(_all, ignoreStatus: true).ToList();
        var stamp = DateTime.Now;
        var sheets = new List<XlsxSheet>();

        // Summary sheet first, so whoever opens the file sees what it contains.
        var k = new List<object?[]>
        {
            new object?[] { "Department of Social Welfare, Chhattisgarh", null },
            new object?[] { "Generated on", stamp },
            new object?[] { null, null },
            new object?[] { "FILTERS APPLIED", null },
        };
        k.AddRange(f.Describe().Select(d => new object?[] { d.Name, d.Value }));
        k.Add(new object?[] { null, null });
        k.Add(new object?[] { "KEY INDICATORS", "Count", "% of total" });
        int total = list.Count;
        void K(string name, int n) => k.Add(new object?[] { name, n, total == 0 ? null : Math.Round(n * 100.0 / total, 1) });
        K("Total Divyangjan surveyed", total);
        K("With UDID card", list.Count(b => b.HasUdid));
        K("Without UDID card", list.Count(b => !b.HasUdid));
        K("  - applied, awaiting UDID", list.Count(b => !b.HasUdid && b.AppliedForUdid == true));
        K("  - not applied", list.Count(b => !b.HasUdid && b.AppliedForUdid != true));
        K("Certificate holders without UDID", list.Count(b => b.HasDisabilityCertificate && !b.HasUdid));
        K("Benchmark disability (40% and above)", list.Count(b => b.Benchmark));
        K("BPL", list.Count(b => b.IsBpl));
        K("Taking any department benefit", list.Count(b => b.HasDepartmentBenefit));
        K("Receiving disability pension", list.Count(b => b.HasPension));
        K("Eligible (adult, BPL, 40%+) but no pension", list.Count(Checks.EligibleNoPension));
        K("Employed (government or private)", list.Count(b => b.IsGovtEmployee || b.IsPrivateEmployee));
        K("Women", list.Count(b => b.Gender == "Female"));
        K("Children (below 18)", list.Count(b => b.Age < 18));
        K("Elderly (60+)", list.Count(b => b.Age >= 60));
        sheets.Add(new XlsxSheet("Summary", new[] { "Divyangjan Survey & UDID Status - State Nodal Report" }, k, new double[] { 48, 22, 12 }, HeaderRow: false));

        if (kind != "summary")
        {
            sheets.Add(new XlsxSheet(kind == "noudid" ? "Without UDID - Action List" : "Beneficiaries",
                Columns.Select(c => c.Header).ToArray(),
                list.Where(b => kind != "noudid" || !b.HasUdid).Select(b => Columns.Select(c => c.Value(b)).ToArray()).ToList(),
                Columns.Select(c => c.Width).ToArray()));
        }

        var geo = Geo(list, pipelineSet, b => b.District);
        sheets.Add(new XlsxSheet("District-wise",
            new[] { "District", "Total surveyed", "With UDID", "Without UDID", "UDID coverage %", "Applied (awaiting)", "Certificate holders", "Certificate but no UDID", "Taking benefit", "BPL", "Avg disability %", "Pending verification", "Returned", "Rejected" },
            geo.Select(g => new object?[] { g.Label, g.Total, g.Udid, g.NoUdid, g.Total == 0 ? 0 : Math.Round(g.Udid * 100.0 / g.Total, 1), g.Applied, g.Cert, g.CertNoUdid, g.Benefit, g.Bpl, g.AvgPct, g.Pending, g.Returned, g.Rejected }).ToList(),
            new double[] { 32, 14, 12, 14, 16, 18, 18, 22, 14, 10, 16, 20, 12, 12 }));

        sheets.Add(new XlsxSheet("Block & Urban body-wise",
            new[] { "District", "Block / urban body", "Total surveyed", "With UDID", "Without UDID", "UDID coverage %", "Applied (awaiting)", "Certificate but no UDID" },
            list.GroupBy(b => (b.District, b.SubArea)).OrderBy(g => g.Key.District).ThenBy(g => g.Key.SubArea)
                .Select(g => new object?[] { g.Key.District, g.Key.SubArea, g.Count(), g.Count(b => b.HasUdid), g.Count(b => !b.HasUdid), Math.Round(g.Count(b => b.HasUdid) * 100.0 / g.Count(), 1), g.Count(b => !b.HasUdid && b.AppliedForUdid == true), g.Count(b => b.HasDisabilityCertificate && !b.HasUdid) }).ToList(),
            new double[] { 30, 30, 14, 12, 14, 16, 18, 22 }));

        sheets.Add(new XlsxSheet("Disability type-wise",
            new[] { "Type of disability (RPwD Act 2016)", "Total", "With UDID", "Without UDID", "UDID coverage %", "Male", "Female", "Transgender" },
            Lookups.DisabilityTypes.Select(t =>
            {
                var g = list.Where(b => b.DisabilityType == t).ToList();
                return new object?[] { t, g.Count, g.Count(b => b.HasUdid), g.Count(b => !b.HasUdid), g.Count == 0 ? 0 : Math.Round(g.Count(b => b.HasUdid) * 100.0 / g.Count, 1), g.Count(b => b.Gender == "Male"), g.Count(b => b.Gender == "Female"), g.Count(b => b.Gender == "Transgender") };
            }).ToList(),
            new double[] { 44, 10, 12, 14, 16, 10, 10, 13 }));

        sheets.Add(new XlsxSheet("Scheme-wise benefits",
            new[] { "Scheme", "Beneficiaries", "Of which with UDID", "Of which BPL" },
            Lookups.Schemes.Select(s =>
            {
                var g = list.Where(b => b.Benefits.Any(x => x.Scheme == s)).ToList();
                return new object?[] { s, g.Count, g.Count(b => b.HasUdid), g.Count(b => b.IsBpl) };
            }).ToList(),
            new double[] { 28, 16, 20, 16 }));

        var name = kind switch { "noudid" => "Without_UDID_Action_List", "summary" => "Summary_Report", _ => "Survey_Data" };
        return (XlsxWriter.Build(sheets), $"UDID_{name}_{stamp:yyyyMMdd_HHmm}.xlsx");
    }

    private sealed record Col(string Header, Func<Beneficiary, object?> Value, double Width = 18);

    private static string YN(bool v) => v ? "Yes" : "No";

    /// <summary>Every field of Part A, B and C, in form order.</summary>
    private static readonly Col[] Columns =
    {
        new("Survey ID", b => b.SurveyId, 18),
        // Part A
        new("A1 Entered by (officer)", b => b.EntryOfficerName, 22),
        new("A2 Login level", b => b.EntryOfficerLevel, 12),
        new("A3 Designation", b => b.EntryOfficerDesignation, 26),
        new("A4 Officer mobile", b => b.EntryOfficerMobile, 14),
        new("A5 Officer district", b => b.EntryOfficerDistrict, 20),
        new("A6 Jurisdiction", b => b.EntryOfficerJurisdiction, 34),
        new("A7 Date & time of entry", b => b.EntryDateTime, 20),
        new("Entry mode", b => b.EntryMode, 10),
        new("Synced at", b => b.SyncedAt, 20),
        // Part B
        new("B1 Full name", b => b.FullName, 24),
        new("B2 Guardian relation", b => b.GuardianRelation, 12),
        new("B2 Father / Husband / Guardian name", b => b.GuardianName, 24),
        new("B3 Gender", b => b.Gender, 12),
        new("B4 Date of birth", b => b.DateOfBirth, 14),
        new("B4 Age", b => b.Age, 8),
        new("Age group", b => b.AgeGroup, 10),
        new("B5 Mobile", b => b.Mobile, 14),
        new("B6 Aadhaar (masked)", b => b.AadhaarMasked, 18),
        new("B7 Area type", b => b.AreaType, 10),
        new("B8 Village / Ward", b => b.VillageOrWard, 18),
        new("B9 Local body type", b => b.LocalBodyType, 16),
        new("B9 Gram Panchayat / Nagar Panchayat / Nagar Nigam", b => b.LocalBody, 28),
        new("B9 Zone", b => b.Zone, 10),
        new("B10 Block (Janpad)", b => b.Block, 18),
        new("B11 District", b => b.District, 22),
        new("B12 BPL list", b => b.BplList, 14),
        new("B12 BPL status", b => YN(b.IsBpl), 10),
        new("B13 BPL number", b => b.BplNumber, 16),
        new("B14 Education", b => b.Education, 22),
        new("B15 Subject / stream", b => b.SubjectStream, 22),
        new("B16 Government employee?", b => YN(b.IsGovtEmployee), 12),
        new("B17 Type of govt employment", b => b.GovtEmploymentType, 18),
        new("B18 Government post", b => b.GovtPost, 22),
        new("B19 Private job employee?", b => YN(b.IsPrivateEmployee), 12),
        new("B20 Private job role", b => b.PrivateRole, 20),
        new("B21 Disability certificate?", b => YN(b.HasDisabilityCertificate), 12),
        new("B22 Certificate number", b => b.CertificateNumber, 22),
        new("B23 Disability % (certificate)", b => b.CertificatePercentage, 12),
        new("B24 Type of disability", b => b.DisabilityType, 30),
        new("B25 Since when", b => b.DisabilitySince, 12),
        new("B26 UDID card available?", b => YN(b.HasUdid), 12),
        new("B27 UDID number", b => b.UdidNumber, 20),
        new("B28 Disability % (UDID)", b => b.UdidPercentage, 12),
        new("B29 Type of disability (UDID)", b => b.UdidDisabilityType, 30),
        new("B30 UDID card photo", b => b.UdidCardPhoto, 24),
        new("B31 Applied for UDID?", b => b.HasUdid ? null : YN(b.AppliedForUdid == true), 12),
        new("B31 Enrolment number", b => b.UdidEnrolmentNumber, 18),
        new("B32 Department benefit?", b => YN(b.HasDepartmentBenefit), 12),
        new("B33 Schemes", b => string.Join(", ", b.Benefits.Select(x => x.OtherDetail == null ? x.Scheme : $"{x.Scheme} ({x.OtherDetail})")), 34),
        new("B34 Year of benefit", b => string.Join(", ", b.Benefits.Select(x => $"{x.Scheme}: {x.Year}")), 40),
        new("B35 Consent", b => YN(b.Consent), 10),
        // Part C
        new("C1 Verified by", b => b.VerifiedBy == null ? null : $"{b.VerifiedBy}, {b.VerifierDesignation}", 40),
        new("C2 Verification status", b => b.VerificationStatus, 22),
        new("C3 Verification date", b => b.VerificationDate, 20),
        new("C4 Remarks", b => b.Remarks, 44),
    };

    // -------------------------------------------------------------------------------- helpers
    private static (string Level, Func<Beneficiary, string> Key) GeoLevel(FilterCriteria f)
    {
        if (f.SubArea != null) return ("Gram Panchayat / Zone / Ward", b => b.Unit);
        if (f.District != null) return ("Block / Urban body", b => b.SubArea);
        return ("District", b => b.District);
    }

    private static List<GeoRow> Geo(List<Beneficiary> list, List<Beneficiary> pipelineSet, Func<Beneficiary, string> key)
    {
        var pipe = pipelineSet.GroupBy(key).ToDictionary(g => g.Key, g => g.ToList());
        var labels = list.Select(key).Concat(pipe.Keys).Distinct();
        var groups = list.GroupBy(key).ToDictionary(g => g.Key, g => g.ToList());
        return labels.Select(l =>
        {
            var g = groups.TryGetValue(l, out var x) ? x : new List<Beneficiary>();
            var p = pipe.TryGetValue(l, out var y) ? y : new List<Beneficiary>();
            return new GeoRow(l, g.Count, g.Count(b => b.HasUdid), g.Count(b => !b.HasUdid),
                g.Count(b => !b.HasUdid && b.AppliedForUdid == true), g.Count(b => b.HasDisabilityCertificate),
                g.Count(b => b.HasDisabilityCertificate && !b.HasUdid), g.Count(b => b.HasDepartmentBenefit),
                g.Count(b => b.IsBpl), Avg(g),
                p.Count(b => b.VerificationStatus == Status.Pending), p.Count(b => b.VerificationStatus == Status.Returned),
                p.Count(b => b.VerificationStatus == Status.Rejected), p.Count);
        }).OrderByDescending(r => r.Total).ThenBy(r => r.Label).ToList();
    }

    private static List<CountRow> CountBy(List<Beneficiary> list, Func<Beneficiary, string> key, IEnumerable<string> order)
    {
        var g = list.GroupBy(key).ToDictionary(x => x.Key, x => (x.Count(), x.Count(b => b.HasUdid)));
        return order.Select(o => g.TryGetValue(o, out var v) ? new CountRow(o, v.Item1, v.Item2) : new CountRow(o, 0, 0)).ToList();
    }

    private static double? Avg(IEnumerable<Beneficiary> list)
    {
        var v = list.Where(b => b.EffectivePercentage != null).Select(b => (double)b.EffectivePercentage!.Value).ToList();
        return v.Count == 0 ? null : Math.Round(v.Average(), 1);
    }
}
