namespace UdidDashboard.Data;

/// <summary>
/// ALL demo data for the dashboard lives in this one file.
/// Geography (33 districts of Chhattisgarh, blocks, urban bodies), officers and
/// beneficiary records are produced from a fixed seed, so every run shows the same data.
/// Replace <see cref="Beneficiaries"/> with the NIC database / API once it is available.
/// </summary>
public static class DemoData
{
    public const int RecordCount = 3200;
    private const int Seed = 20261126;

    public static readonly DateTime Today = DateTime.Today;
    public static readonly DateTime SurveyStart = Today.AddDays(-86);

    public sealed record UrbanBody(string Name, string Type, int Zones)
    {
        public string FullName => $"{Type} {Name}";
    }

    public sealed record DistrictInfo(
        string Name, string Code, int Weight, double UrbanShare, double UdidCoverage, bool Tribal,
        string[] Blocks, UrbanBody[] UrbanBodies);

    private static UrbanBody NN(string n, int zones = 0) => new(n, "Nagar Nigam", zones);
    private static UrbanBody NP(string n) => new(n, "Nagar Panchayat", 0);

    // Weight ~ share of surveyed Divyangjan; UdidCoverage ~ how well the district has done on UDID so far.
    public static readonly DistrictInfo[] Districts =
    {
        new("Raipur", "01", 210, 0.55, 0.78, false, new[] { "Abhanpur", "Arang", "Dharsiwa", "Tilda" }, new[] { NN("Raipur", 10), NN("Birgaon"), NP("Kharora"), NP("Mandir Hasaud") }),
        new("Durg", "02", 160, 0.50, 0.74, false, new[] { "Durg", "Dhamdha", "Patan" }, new[] { NN("Durg"), NN("Bhilai", 6), NN("Risali"), NN("Bhilai-Charoda"), NP("Patan") }),
        new("Bilaspur", "03", 170, 0.38, 0.69, false, new[] { "Bilha", "Kota", "Masturi", "Takhatpur" }, new[] { NN("Bilaspur", 8), NP("Kota"), NP("Bilha") }),
        new("Rajnandgaon", "04", 110, 0.24, 0.61, false, new[] { "Rajnandgaon", "Dongargaon", "Dongargarh", "Churiya" }, new[] { NN("Rajnandgaon"), NP("Dongargaon") }),
        new("Korba", "05", 115, 0.36, 0.63, false, new[] { "Korba", "Katghora", "Pali", "Kartala", "Podi-Uproda" }, new[] { NN("Korba", 8), NP("Pali") }),
        new("Raigarh", "06", 120, 0.22, 0.66, false, new[] { "Raigarh", "Kharsia", "Gharghoda", "Tamnar", "Pussore" }, new[] { NN("Raigarh"), NP("Gharghoda") }),
        new("Janjgir-Champa", "07", 115, 0.16, 0.57, false, new[] { "Akaltara", "Baloda", "Nawagarh", "Pamgarh" }, new[] { NP("Champa"), NP("Akaltara") }),
        new("Mahasamund", "08", 90, 0.14, 0.55, false, new[] { "Mahasamund", "Bagbahra", "Pithora", "Basna", "Saraipali" }, new[] { NP("Bagbahra"), NP("Tumgaon") }),
        new("Dhamtari", "09", 75, 0.20, 0.64, false, new[] { "Dhamtari", "Kurud", "Magarlod", "Nagri" }, new[] { NN("Dhamtari"), NP("Nagri") }),
        new("Balod", "10", 75, 0.14, 0.62, false, new[] { "Balod", "Gunderdehi", "Gurur", "Dondi", "Dondi Lohara" }, new[] { NP("Gurur"), NP("Dondi") }),
        new("Bemetara", "11", 70, 0.11, 0.51, false, new[] { "Bemetara", "Berla", "Nawagarh", "Saja", "Thankhamhariya" }, new[] { NP("Bemetara"), NP("Saja") }),
        new("Baloda Bazar-Bhatapara", "12", 100, 0.14, 0.53, false, new[] { "Baloda Bazar", "Bhatapara", "Palari", "Kasdol", "Simga" }, new[] { NP("Lavan"), NP("Kasdol") }),
        new("Gariaband", "13", 65, 0.10, 0.47, true, new[] { "Gariaband", "Chhura", "Fingeshwar", "Mainpur", "Deobhog" }, new[] { NP("Chhura"), NP("Rajim") }),
        new("Kabirdham", "14", 80, 0.12, 0.49, false, new[] { "Kawardha", "Bodla", "Pandariya", "Sahaspur Lohara" }, new[] { NP("Bodla"), NP("Pandatarai") }),
        new("Mungeli", "15", 65, 0.12, 0.50, false, new[] { "Mungeli", "Lormi", "Pathariya" }, new[] { NP("Lormi"), NP("Pathariya") }),
        new("Gaurela-Pendra-Marwahi", "16", 35, 0.15, 0.45, true, new[] { "Gaurela", "Pendra", "Marwahi" }, new[] { NP("Gaurela"), NP("Pendra") }),
        new("Bastar", "17", 85, 0.20, 0.52, true, new[] { "Jagdalpur", "Bastar", "Bakawand", "Lohandiguda", "Tokapal", "Darbha", "Bastanar" }, new[] { NN("Jagdalpur"), NP("Bakawand") }),
        new("Kondagaon", "18", 60, 0.09, 0.44, true, new[] { "Kondagaon", "Pharasgaon", "Keshkal", "Makdi" }, new[] { NP("Keshkal"), NP("Pharasgaon") }),
        new("Kanker", "19", 70, 0.10, 0.54, true, new[] { "Kanker", "Charama", "Narharpur", "Bhanupratappur", "Antagarh" }, new[] { NP("Charama"), NP("Antagarh") }),
        new("Narayanpur", "20", 20, 0.12, 0.33, true, new[] { "Narayanpur", "Orchha" }, new[] { NP("Narayanpur") }),
        new("Dantewada", "21", 30, 0.18, 0.41, true, new[] { "Dantewada", "Geedam", "Katekalyan", "Kuakonda" }, new[] { NP("Geedam"), NP("Bacheli") }),
        new("Sukma", "22", 25, 0.10, 0.29, true, new[] { "Sukma", "Chhindgarh", "Konta" }, new[] { NP("Konta") }),
        new("Bijapur", "23", 25, 0.10, 0.27, true, new[] { "Bijapur", "Bhopalpatnam", "Usur", "Bhairamgarh" }, new[] { NP("Bhopalpatnam") }),
        new("Surguja", "24", 85, 0.18, 0.56, true, new[] { "Ambikapur", "Lundra", "Sitapur", "Batauli", "Mainpat" }, new[] { NN("Ambikapur"), NP("Sitapur") }),
        new("Surajpur", "25", 65, 0.10, 0.48, true, new[] { "Surajpur", "Bhaiyathan", "Pratappur", "Ramanujnagar", "Odgi", "Premnagar" }, new[] { NP("Bhatgaon"), NP("Pratappur") }),
        new("Balrampur-Ramanujganj", "26", 60, 0.09, 0.42, true, new[] { "Balrampur", "Rajpur", "Ramanujganj", "Wadrafnagar", "Shankargarh", "Kusmi" }, new[] { NP("Rajpur"), NP("Wadrafnagar") }),
        new("Jashpur", "27", 70, 0.09, 0.50, true, new[] { "Jashpur", "Kunkuri", "Pathalgaon", "Bagicha", "Duldula", "Kansabel" }, new[] { NP("Kunkuri"), NP("Bagicha") }),
        new("Koriya", "28", 35, 0.20, 0.53, true, new[] { "Baikunthpur", "Sonhat" }, new[] { NP("Shivpur-Charcha"), NP("Patna") }),
        new("Manendragarh-Chirmiri-Bharatpur", "29", 35, 0.30, 0.51, true, new[] { "Manendragarh", "Khadgawan", "Bharatpur" }, new[] { NN("Chirmiri"), NP("Khongapani") }),
        new("Mohla-Manpur-Ambagarh Chowki", "30", 25, 0.08, 0.37, true, new[] { "Mohla", "Manpur", "Ambagarh Chowki" }, new[] { NP("Ambagarh Chowki") }),
        new("Khairagarh-Chhuikhadan-Gandai", "31", 35, 0.12, 0.46, false, new[] { "Khairagarh", "Chhuikhadan" }, new[] { NP("Gandai"), NP("Chhuikhadan") }),
        new("Sarangarh-Bilaigarh", "32", 50, 0.10, 0.45, false, new[] { "Sarangarh", "Bilaigarh", "Baramkela" }, new[] { NP("Bilaigarh"), NP("Baramkela") }),
        new("Sakti", "33", 55, 0.12, 0.49, false, new[] { "Sakti", "Malkharoda", "Jaijaipur", "Dabhra" }, new[] { NP("Dabhra"), NP("Jaijaipur") }),
    };

    private static readonly string[] VillagePool =
    {
        "Kharora", "Sarona", "Pipariya", "Bhatagaon", "Khamhardih", "Deopuri", "Saragaon", "Amlidih", "Kosmi", "Bortalab",
        "Khairwar", "Parsada", "Tendua", "Sondongri", "Bhothli", "Chandkhuri", "Dumartarai", "Kachna", "Mohdi", "Nawagaon",
        "Semariya", "Lakhna", "Belgahna", "Kodwa", "Mudpar", "Tarri", "Jhalap", "Bhansuli", "Rawan", "Matiya",
        "Pendri", "Khaira", "Kumhari", "Tumgaon", "Lohara", "Bhaisma", "Sirgitti", "Kanki", "Achanakpur", "Dongripali",
        "Banjari", "Patharra", "Ghotiya", "Kurdi", "Barbaspur", "Karhi", "Sukhripali", "Dhanras", "Murra", "Kesla",
        "Dhaurabhata", "Jamgaon", "Bhaisamuda", "Kodagaon", "Tumdibod", "Charbhata", "Hardi", "Kohka", "Sankara", "Bhanpuri",
        "Kumharpara", "Kakalur", "Siwni", "Bargaon", "Pondi", "Darri", "Chhuipali", "Turri", "Gidhpuri", "Rampur",
        "Bendri", "Gondpara", "Jhiriya", "Karanji", "Bhimpur", "Rengakhar", "Palari", "Majhgaon", "Belar", "Kotra",
        "Harradih", "Ganeshpur", "Mahuadih", "Khapri", "Bijora", "Bhalukona", "Koni", "Salhe", "Torla", "Tilai",
        "Barpali", "Bhandarpara", "Arjuni", "Parsahi", "Silyari", "Khuteri", "Chhatauna", "Dhourpur", "Kusmunda", "Uslapur"
    };

    private static readonly string[] MaleNames =
    {
        "Ramesh", "Suresh", "Mahesh", "Dinesh", "Rajesh", "Santosh", "Manoj", "Anil", "Sunil", "Vijay", "Ajay", "Sanjay",
        "Rakesh", "Mukesh", "Devendra", "Bhupendra", "Lalit", "Gopal", "Shankar", "Ramprasad", "Shivkumar", "Dukalu", "Samaru",
        "Budhram", "Sukhram", "Tikeshwar", "Chandrashekhar", "Hemant", "Pawan", "Rohit", "Amit", "Deepak", "Kamlesh",
        "Narendra", "Tularam", "Jagdish", "Ghanshyam", "Bisahu", "Mangal", "Somaru", "Kartik", "Yogesh", "Hiralal", "Lakhan"
    };

    private static readonly string[] FemaleNames =
    {
        "Sunita", "Anita", "Geeta", "Sita", "Savitri", "Kamla", "Rameshwari", "Pushpa", "Laxmi", "Durga", "Parvati", "Sarita",
        "Rekha", "Meena", "Kiran", "Pooja", "Priya", "Neha", "Jyoti", "Shanti", "Phoolbai", "Sukhiya", "Dhaneshwari", "Hemlata",
        "Kusum", "Bhagwati", "Tulsi", "Chandrika", "Yamini", "Manisha", "Ritu", "Lata", "Rukmani", "Janki", "Sonmati", "Budhiyarin"
    };

    private static readonly string[] TransNames = { "Kajal", "Shabnam", "Riya", "Payal", "Muskan", "Chandni", "Sweety", "Rani" };

    private static readonly string[] Surnames =
    {
        "Sahu", "Verma", "Yadav", "Patel", "Sinha", "Dewangan", "Nishad", "Kashyap", "Baghel", "Thakur", "Tiwari", "Sharma",
        "Mishra", "Chandrakar", "Sonwani", "Banjare", "Kurre", "Tandon", "Patle", "Jangde", "Sen", "Rajput", "Agrawal",
        "Gupta", "Khan", "Qureshi", "Dhruw", "Markam", "Kanwar", "Rathiya", "Paikra"
    };

    private static readonly string[] TribalSurnames =
    {
        "Netam", "Markam", "Mandavi", "Dhruw", "Kunjam", "Poyam", "Sori", "Painkra", "Ekka", "Tirkey", "Kerketta", "Minj",
        "Kanwar", "Rathiya", "Paikra", "Kawasi", "Madkam", "Usendi", "Salam", "Korram", "Baghel", "Kashyap"
    };

    private static readonly string[] GovtPosts =
    {
        "Teacher", "Assistant Grade-3 (Clerk)", "Peon", "Computer Operator", "Lab Attendant", "Hostel Superintendent",
        "Patwari", "Librarian", "Telephone Operator", "Junior Engineer"
    };

    private static readonly string[] PrivateRoles =
    {
        "Shop assistant", "Driver", "Data entry operator", "Tailor", "Mobile repair", "Security guard", "Factory worker",
        "Handloom weaver", "Dhaba helper", "Beautician", "Agricultural labour", "Call centre executive", "Accountant"
    };

    private static readonly string[] ReturnRemarks =
    {
        "UDID card photo is not clear - please re-upload",
        "UDID number does not match the card photo",
        "BPL number missing or incorrect",
        "Date of birth and age do not match",
        "Certificate percentage differs from UDID - please confirm",
        "Guardian name spelling to be corrected as per Aadhaar",
        "Ward / village selected does not belong to the jurisdiction",
        "Type of disability differs between certificate and UDID"
    };

    private static readonly string[] RejectRemarks =
    {
        "Duplicate entry - beneficiary already registered",
        "Beneficiary not a resident of this jurisdiction",
        "Beneficiary deceased as per Panchayat record",
        "Disability not established on field verification"
    };

    // Weights for the 21 types, in the order of Lookups.DisabilityTypes.
    private static readonly int[] TypeWeights = { 40, 7, 6, 10, 4, 7, 4, 5, 4, 3, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };

    private static readonly Lazy<List<Beneficiary>> _records = new(Generate);

    public static IReadOnlyList<Beneficiary> Beneficiaries => _records.Value;

    // -------------------------------------------------------------------------------------------
    private static List<Beneficiary> Generate()
    {
        var r = new Random(Seed);

        // Gram Panchayats: 6 per block, each with 1-3 villages.
        var gps = new Dictionary<string, (string Gp, string[] Villages)[]>();
        foreach (var d in Districts)
        foreach (var b in d.Blocks)
        {
            var pool = VillagePool.OrderBy(_ => r.Next()).ToArray();
            var list = new (string, string[])[6];
            for (var i = 0; i < 6; i++)
            {
                var main = pool[i];
                var extra = pool.Skip(6 + i * 2).Take(r.Next(0, 3));
                list[i] = (main, new[] { main }.Concat(extra).ToArray());
            }
            gps[$"{d.Name}|{b}"] = list;
        }

        var fieldOfficers = new Dictionary<string, (string Name, string Mobile)>();
        var verifiers = Districts.ToDictionary(d => d.Name, d =>
        {
            var deputy = r.NextDouble() < 0.5;
            return (Name: $"{Pick(r, deputy ? MaleNames : FemaleNames)} {Pick(r, Surnames)}",
                    Designation: deputy ? "Deputy Director, Social Welfare" : "Assistant Director, Social Welfare");
        });

        var weights = Districts.Select(d => d.Weight).ToArray();
        var list2 = new List<Beneficiary>(RecordCount);

        for (var id = 1; id <= RecordCount; id++)
        {
            var d = Districts[PickWeighted(r, weights)];
            var b = new Beneficiary { Id = id, District = d.Name, Consent = true };

            // ----- Address & the field officer for that jurisdiction -----
            string jurisdiction, designation;
            if (Chance(r, d.UrbanShare))
            {
                var ub = Pick(r, d.UrbanBodies);
                b.AreaType = "Urban";
                b.LocalBodyType = ub.Type;
                b.LocalBody = ub.FullName;
                b.VillageOrWard = $"Ward No. {r.Next(1, ub.Type == "Nagar Nigam" ? 71 : 16)}";
                if (ub.Zones > 0)
                {
                    b.Zone = $"Zone {r.Next(1, ub.Zones + 1)}";
                    jurisdiction = $"{ub.FullName} - {b.Zone}";
                    designation = "Zone Commissioner";
                }
                else
                {
                    jurisdiction = ub.FullName;
                    designation = ub.Type == "Nagar Nigam" ? "Commissioner, Nagar Nigam" : "CEO, Nagar Panchayat";
                }
            }
            else
            {
                var block = Pick(r, d.Blocks);
                var gp = Pick(r, gps[$"{d.Name}|{block}"]);
                b.AreaType = "Rural";
                b.Block = block;
                b.LocalBodyType = "Gram Panchayat";
                b.LocalBody = gp.Gp;
                b.VillageOrWard = Pick(r, gp.Villages);
                jurisdiction = $"GP {gp.Gp}, Janpad {block}";
                designation = "Panchayat Sachiv";
            }

            var offKey = $"{d.Name}|{jurisdiction}";
            if (!fieldOfficers.TryGetValue(offKey, out var off))
            {
                off = ($"{Pick(r, Chance(r, 0.7) ? MaleNames : FemaleNames)} {Pick(r, Surnames)}", RandomMobile(r));
                fieldOfficers[offKey] = off;
            }
            b.EntryOfficerName = off.Name;
            b.EntryOfficerMobile = off.Mobile;
            b.EntryOfficerDesignation = designation;
            b.EntryOfficerDistrict = d.Name;
            b.EntryOfficerJurisdiction = jurisdiction;

            // ----- Personal -----
            var g = r.NextDouble();
            b.Gender = g < 0.555 ? "Male" : g < 0.992 ? "Female" : "Transgender";
            var surname = d.Tribal && Chance(r, 0.7) ? Pick(r, TribalSurnames) : Pick(r, Surnames);
            var first = b.Gender switch { "Male" => Pick(r, MaleNames), "Female" => Pick(r, FemaleNames), _ => Pick(r, TransNames) };
            b.FullName = $"{first} {surname}";

            var ageBand = PickWeighted(r, new[] { 14, 30, 27, 29 });
            var age = ageBand switch { 0 => r.Next(2, 18), 1 => r.Next(18, 41), 2 => r.Next(41, 60), _ => r.Next(60, 91) };
            if (Chance(r, 0.7))
            {
                b.DateOfBirth = Today.AddYears(-age).AddDays(-r.Next(1, 365));
                b.Age = AgeOn(b.DateOfBirth.Value, Today);
            }
            else b.Age = age;

            if (b.Gender == "Female" && b.Age >= 21 && Chance(r, 0.7)) b.GuardianRelation = "Husband";
            else b.GuardianRelation = Chance(r, b.Age < 18 ? 0.85 : 0.9) ? "Father" : "Guardian";
            b.GuardianName = b.GuardianRelation == "Guardian"
                ? $"{Pick(r, Chance(r, 0.5) ? MaleNames : FemaleNames)} {Pick(r, Surnames)}"
                : $"{Pick(r, MaleNames)} {surname}";

            if (Chance(r, 0.86)) b.Mobile = RandomMobile(r);
            if (Chance(r, 0.64)) b.AadhaarMasked = $"XXXX XXXX {r.Next(1000, 10000)}";

            // ----- BPL -----
            var rural = b.AreaType == "Rural";
            b.BplList = rural ? "BPL list 2002" : "BPL list 2007";
            b.IsBpl = Chance(r, rural ? (d.Tribal ? 0.72 : 0.6) : 0.4);
            if (b.IsBpl) b.BplNumber = $"{(rural ? "R02" : "U07")}/{d.Code}/{r.Next(10000, 99999)}";

            // ----- Education -----
            var eduIdx = b.Age < 6 ? 0 : PickWeighted(r, b.Age switch
            {
                < 18 => new[] { 8, 10, 32, 32, 14, 4, 0, 0, 0, 0, 0 },
                <= 40 => new[] { 14, 8, 16, 18, 16, 12, 5, 3, 6, 2, 1 },
                < 60 => new[] { 30, 14, 18, 14, 10, 6, 2, 1, 4, 1, 0 },
                _ => new[] { 52, 16, 15, 8, 5, 2, 0, 0, 1, 1, 0 }
            });
            if (b.Age < 11 && eduIdx > 2) eduIdx = 2;
            b.Education = Lookups.EducationLevels[eduIdx];
            b.SubjectStream = eduIdx switch
            {
                <= 1 => null,
                <= 4 => "General",
                5 => Pick(r, new[] { "Arts", "Science", "Commerce", "Agriculture" }),
                6 => "ITI - " + Pick(r, new[] { "Electrician", "Fitter", "COPA", "Welder", "Wireman", "Stenography (Hindi)" }),
                7 => "Diploma - " + Pick(r, new[] { "Civil", "Mechanical", "Computer Science", "Electrical" }),
                8 => Pick(r, new[] { "B.A.", "B.Sc.", "B.Com.", "BCA" }),
                9 => Pick(r, new[] { "M.A. (Hindi)", "M.Sc.", "M.Com.", "MSW" }),
                _ => Pick(r, new[] { "Ph.D.", "M.Phil.", "M.A. + B.Ed." })
            };

            // ----- Employment -----
            if (b.Age is >= 18 and < 60)
            {
                var govtP = eduIdx >= 8 ? 0.16 : eduIdx >= 4 ? 0.05 : 0.005;
                if (Chance(r, govtP))
                {
                    b.IsGovtEmployee = true;
                    b.GovtEmploymentType = Chance(r, 0.8) ? "Government (paid)" : "Aided";
                    b.GovtPost = Pick(r, GovtPosts);
                }
                else if (Chance(r, eduIdx >= 4 ? 0.2 : 0.09))
                {
                    b.IsPrivateEmployee = true;
                    b.PrivateRole = Pick(r, PrivateRoles);
                }
            }

            // ----- Disability -----
            var typeIdx = PickWeighted(r, TypeWeights);
            b.DisabilityType = Lookups.DisabilityTypes[typeIdx];
            b.DisabilitySince = PickCause(r, b.DisabilityType, b.Age);
            var pct = Chance(r, 0.1) ? r.Next(20, 40) : Math.Min(100, 40 + (int)(Math.Pow(r.NextDouble(), 1.4) * 61));

            b.HasDisabilityCertificate = Chance(r, 0.70 + (rural ? 0 : 0.08) - (b.Age < 18 ? 0.1 : 0));
            if (b.HasDisabilityCertificate)
            {
                b.CertificateNumber = $"CG/{d.Code}/MB/{r.Next(2008, 2026)}/{r.Next(1000, 99999):D5}";
                b.CertificatePercentage = pct;
            }

            // ----- UDID -----
            var udidP = d.UdidCoverage * (b.HasDisabilityCertificate ? 1.15 : 0.5) * (rural ? 0.95 : 1.1) * (b.Age >= 60 ? 0.85 : 1.0);
            b.HasUdid = Chance(r, Math.Min(0.95, udidP));
            b.SurveyId = $"DS-{d.Code}-{id:D6}";
            if (b.HasUdid)
            {
                b.UdidNumber = $"CG{d.Code}{r.Next(19, 26)}{r.Next(0, 1_000_000_000):D9}";
                b.UdidPercentage = b.HasDisabilityCertificate && Chance(r, 0.12)
                    ? Math.Clamp(pct + (Chance(r, 0.5) ? 1 : -1) * r.Next(5, 16), 10, 100)
                    : pct;
                b.UdidDisabilityType = Chance(r, 0.05) ? Lookups.DisabilityTypes[PickWeighted(r, TypeWeights)] : b.DisabilityType;
                b.UdidCardPhoto = $"udid_{b.SurveyId}.jpg";
            }
            else
            {
                b.AppliedForUdid = Chance(r, b.HasDisabilityCertificate ? 0.48 : 0.3);
                if (b.AppliedForUdid == true) b.UdidEnrolmentNumber = $"ENR{d.Code}{r.Next(1_000_000, 9_999_999)}";
            }

            // ----- Department benefits -----
            var effPct = b.EffectivePercentage ?? 0;
            var benefitP = effPct >= 40 ? (b.IsBpl ? 0.66 : 0.38) : 0.1;
            if (b.HasUdid) benefitP += 0.08;
            if (Chance(r, benefitP))
            {
                var taken = new List<BenefitTaken>();
                void Add(string scheme, string? other = null) => taken.Add(new BenefitTaken(scheme, r.Next(2014, Today.Year + 1), other));
                if (b.Age >= 18 && effPct >= 40 && Chance(r, 0.82)) Add(Lookups.Pension);
                if (b.Age is >= 6 and <= 25 && eduIdx >= 2 && Chance(r, 0.5)) Add("Scholarship");
                if (Chance(r, b.DisabilityType is "Locomotor Disability" or "Hearing Impairment" or "Blindness" or "Low Vision" ? 0.4 : 0.15)) Add("Aids & Equipment");
                if (b.Age is >= 18 and <= 50 && Chance(r, 0.06)) Add("Self-employment Loan");
                if (b.IsBpl && Chance(r, 0.12)) Add("Housing");
                if (b.Age is >= 18 and <= 45 && b.GuardianRelation == "Husband" && Chance(r, 0.1)) Add("Marriage Incentive");
                if (Chance(r, 0.05)) Add("Other", Pick(r, new[] { "Free bus pass", "Skill training", "Railway concession" }));
                if (taken.Count == 0) Add("Aids & Equipment");
                b.HasDepartmentBenefit = true;
                b.Benefits = taken;
            }

            // ----- Entry time (heavier towards recent days, survey started 86 days ago) -----
            var dayOffset = (int)(86 * Math.Sqrt(r.NextDouble()));
            var entry = SurveyStart.AddDays(Math.Min(dayOffset, 86)).AddMinutes(r.Next(9 * 60, 18 * 60 + 30));
            if (entry > DateTime.Now) entry = DateTime.Now.AddMinutes(-r.Next(10, 300));
            b.EntryDateTime = entry;
            if (Chance(r, rural ? (d.Tribal ? 0.42 : 0.25) : 0.06))
            {
                b.EntryMode = "Offline";
                var sync = entry.AddHours(r.Next(1, 72));
                b.SyncedAt = sync > DateTime.Now ? DateTime.Now : sync;
            }
            else b.SyncedAt = entry;

            // ----- Part C : verification -----
            var ageDays = (Today - entry.Date).Days;
            var v = r.NextDouble();
            b.VerificationStatus = ageDays <= 3
                ? (v < 0.8 ? Status.Pending : v < 0.95 ? Status.Verified : Status.Returned)
                : (v < 0.10 + (d.Tribal ? 0.06 : 0) ? Status.Pending
                    : v < 0.18 + (d.Tribal ? 0.06 : 0) ? Status.Returned
                    : v < 0.215 + (d.Tribal ? 0.06 : 0) ? Status.Rejected
                    : Status.Verified);
            if (b.VerificationStatus != Status.Pending)
            {
                var ver = verifiers[d.Name];
                b.VerifiedBy = ver.Name;
                b.VerifierDesignation = ver.Designation;
                var vd = entry.Date.AddDays(r.Next(1, Math.Max(2, Math.Min(ageDays, 12)))).AddHours(r.Next(10, 18));
                b.VerificationDate = vd > DateTime.Now ? DateTime.Now : vd;
                b.Remarks = b.VerificationStatus switch
                {
                    Status.Returned => Pick(r, ReturnRemarks),
                    Status.Rejected => Pick(r, RejectRemarks),
                    _ => Chance(r, 0.15) ? "Verified telephonically with beneficiary" : null
                };
            }

            list2.Add(b);
        }

        return list2;
    }

    private static string PickCause(Random r, string type, int age)
    {
        int[] w = type switch
        {
            "Sickle Cell Disease" or "Thalassemia" or "Hemophilia" or "Dwarfism" or "Autism Spectrum Disorder"
                or "Cerebral Palsy" or "Intellectual Disability" or "Muscular Dystrophy" or "Specific Learning Disabilities" => new[] { 90, 6, 0, 0, 4 },
            "Locomotor Disability" => new[] { 32, 25, 30, 6, 7 },
            "Blindness" or "Low Vision" or "Hearing Impairment" => age >= 55 ? new[] { 15, 20, 8, 52, 5 } : new[] { 45, 30, 15, 0, 10 },
            "Leprosy Cured Person" or "Mental Illness" or "Multiple Sclerosis" or "Chronic Neurological Conditions" => new[] { 5, 85, 0, 0, 10 },
            "Parkinson's Disease" => new[] { 0, 45, 0, 50, 5 },
            "Acid Attack Victim" => new[] { 0, 0, 30, 0, 70 },
            _ => new[] { 55, 25, 10, age >= 55 ? 5 : 0, 5 }
        };
        return Lookups.Causes[PickWeighted(r, w)];
    }

    private static string RandomMobile(Random r) => $"{"6789"[r.Next(4)]}{r.Next(100_000_000, 1_000_000_000)}";

    private static int AgeOn(DateTime dob, DateTime on)
    {
        var a = on.Year - dob.Year;
        if (dob.Date > on.AddYears(-a)) a--;
        return a;
    }

    private static T Pick<T>(Random r, T[] items) => items[r.Next(items.Length)];
    private static bool Chance(Random r, double p) => r.NextDouble() < p;

    private static int PickWeighted(Random r, int[] w)
    {
        var x = r.Next(w.Sum());
        for (var i = 0; i < w.Length; i++)
            if ((x -= w[i]) < 0) return i;
        return w.Length - 1;
    }
}
