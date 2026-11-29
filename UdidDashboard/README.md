# State Nodal Dashboard: Divyangjan Survey & UDID Status

ASP.NET Core 8 web app for the **State Nodal / Area Nodal (view-only)** login of the
Department of Social Welfare, Chhattisgarh survey application. It works on desktop and mobile.

## Run

You need the .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0

```
cd UdidDashboard
dotnet run
```

Then open http://localhost:5080. No NuGet packages and no internet are needed. Charts and the Excel writer are built in.

## Pages

The sidebar holds eight pages. The filter bar appears only on **Excel Data & Downloads**.
On every other page, clicking a chart bar, KPI tile or action tile opens Excel Data & Downloads with that filter applied.
While filters are active, the other pages show a "Filtered view" notice with Edit and Clear buttons.
Each page has its own address, for example `http://localhost:5080/#/coverage`.

| Page | Address | What it shows |
|---|---|---|
| Overview | `#/overview` | 4 headline numbers, the district map of Chhattisgarh (switch between coverage, without UDID, surveyed, benefits, pending), district ranking, items needing attention, daily entries |
| District Coverage | `#/coverage` | UDID coverage table with drill-down District → Block / Urban body → GP / Zone / Ward, priority areas |
| Disability Profile | `#/disability` | 21 RPwD types, disability %, cause, certificate status |
| Demographics | `#/demographics` | Gender, age, rural / urban, education, BPL, employment |
| Benefits & Schemes | `#/benefits` | Scheme-wise beneficiaries, year sanctioned, eligible-but-not-covered, benefit coverage by area |
| Verification & Field | `#/verification` | Pending / verified / returned / rejected, status by area, field officer activity |
| Action Points | `#/actions` | Follow-up groups; each tile opens those records on the Excel page |
| Excel Data & Downloads | `#/data` | Filters, the three Excel downloads, and the Excel-style data sheet with full record view |

## Where things are

| File | What it holds |
|---|---|
| `Data/DemoData.cs` | **All demo data**: the 33 districts, blocks, urban bodies (Nagar Nigam with zones and Nagar Panchayats), officers and 3,200 beneficiary records. It uses a fixed seed, so the same data appears every run. |
| `Data/Models.cs` | The record, with every field of Part A (officer), Part B (beneficiary, 1-35) and Part C (verification). |
| `Services/FilterCriteria.cs` | All filters, read from the URL query string. |
| `Services/DashboardService.cs` | KPIs, breakdowns, drill-down, register, and the Excel export layout. |
| `Services/XlsxWriter.cs` | Dependency-free `.xlsx` writer: frozen header, AutoFilter, widths, real dates and numbers. |
| `wwwroot/` | The page (`index.html`), styles and script. |
| `wwwroot/data/chhattisgarh-districts.json` | Simplified boundaries of all 33 districts, built from OpenStreetMap (© OpenStreetMap contributors, ODbL). |

## API (all GET, view-only)

| Endpoint | Returns |
|---|---|
| `/api/meta` | Filter option lists, last sync time |
| `/api/summary?{filters}` | KPIs, verification pipeline, geography, charts, data checks, officers |
| `/api/records?{filters}&page=&size=&sort=&dir=` | Paged register |
| `/api/records/{id}` | One full record |
| `/api/export/excel?{filters}&kind=data\|noudid\|summary` | Excel workbook |

Filters: `scope` (verified/all), `status`, `district`, `subArea`, `localBody`, `areaType`, `gender`, `ageGroup`,
`disabilityType`, `cause`, `pctBand`, `udid` (yes/no/applied/notapplied), `certificate`, `bpl`, `education`,
`employment`, `benefit`, `scheme`, `entryMode`, `aadhaar`, `quality`, `from`, `to`, `q`.

## Moving to real data

Replace `DemoData.Beneficiaries` with a query on the NIC database. Everything else reads from that one list.
For large volumes, move the filtering in `FilterCriteria.Apply` into the SQL query.
Add authentication (OTP login) and restrict Area Nodal users to their assigned districts in `FilterCriteria`.
