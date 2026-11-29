using UdidDashboard.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<DashboardService>();
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);

var app = builder.Build();

app.UseResponseCompression();
app.UseDefaultFiles();
// "no-cache" makes the browser check for a newer page, style or script on every load,
// so design changes show up straight away instead of an old cached copy.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
});

// The State Nodal login is view-only: every endpoint here is a GET.
var api = app.MapGroup("/api");

api.MapGet("/meta", (DashboardService s) => Results.Ok(s.GetMeta()));

api.MapGet("/summary", (HttpRequest req, DashboardService s) =>
    Results.Ok(s.GetSummary(FilterCriteria.FromQuery(req.Query))));

api.MapGet("/records", (HttpRequest req, DashboardService s, int? page, int? size, string? sort, string? dir) =>
    Results.Ok(s.GetRecords(FilterCriteria.FromQuery(req.Query), page ?? 1, size ?? 25, sort, dir)));

api.MapGet("/records/{id:int}", (int id, DashboardService s) =>
    s.Get(id) is { } b ? Results.Ok(b) : Results.NotFound());

// Excel download. kind = data (all fields, default) | noudid (action list) | summary (summary sheets only)
api.MapGet("/export/excel", (HttpRequest req, DashboardService s, string? kind) =>
{
    var (bytes, name) = s.ExportExcel(FilterCriteria.FromQuery(req.Query), kind);
    return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
});

app.Run();
