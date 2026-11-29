using System.IO.Compression;
using System.Security;
using System.Text;

namespace UdidDashboard.Services;

/// <param name="HeaderRow">When true the first row is styled as a header, frozen and given an AutoFilter.</param>
public sealed record XlsxSheet(string Name, string[] Headers, List<object?[]> Rows, double[]? Widths = null, bool HeaderRow = true);

/// <summary>
/// Minimal, dependency-free Office Open XML (.xlsx) writer. Produces real Excel workbooks with a styled,
/// frozen header row, Excel AutoFilter on every column, column widths, numbers and dates as real cells.
/// No NuGet package needed, so the project builds on an offline / government network.
/// </summary>
public static class XlsxWriter
{
    // Style indexes defined in styles.xml below.
    private const int StyleHeader = 1, StyleDateTime = 2, StyleTitle = 3, StyleDate = 4;

    public static byte[] Build(IReadOnlyList<XlsxSheet> sheets)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(zip, "[Content_Types].xml", ContentTypes(sheets.Count));
            Add(zip, "_rels/.rels",
                """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""");
            Add(zip, "xl/workbook.xml", Workbook(sheets));
            Add(zip, "xl/_rels/workbook.xml.rels", WorkbookRels(sheets.Count));
            Add(zip, "xl/styles.xml", Styles);
            for (var i = 0; i < sheets.Count; i++)
                Add(zip, $"xl/worksheets/sheet{i + 1}.xml", Sheet(sheets[i]));
        }
        return ms.ToArray();
    }

    private static void Add(ZipArchive zip, string path, string content)
    {
        var e = zip.CreateEntry(path, CompressionLevel.Fastest);
        using var w = new StreamWriter(e.Open(), new UTF8Encoding(false));
        w.Write(content);
    }

    private static string ContentTypes(int n)
    {
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>""");
        for (var i = 1; i <= n; i++)
            sb.Append($"""<Override PartName="/xl/worksheets/sheet{i}.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>""");
        sb.Append("</Types>");
        return sb.ToString();
    }

    private static string Workbook(IReadOnlyList<XlsxSheet> sheets)
    {
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets>""");
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < sheets.Count; i++)
            sb.Append($"""<sheet name="{Esc(SheetName(sheets[i].Name, used))}" sheetId="{i + 1}" r:id="rId{i + 1}"/>""");
        sb.Append("</sheets>");

        // Defined names make Excel treat the header ranges as proper AutoFilter ranges.
        var names = new StringBuilder();
        used.Clear();
        for (var i = 0; i < sheets.Count; i++)
        {
            var s = sheets[i];
            var name = SheetName(s.Name, used);
            if (!s.HeaderRow || s.Headers.Length == 0) continue;
            names.Append($"""<definedName name="_xlnm._FilterDatabase" localSheetId="{i}" hidden="1">'{Esc(name.Replace("'", "''"))}'!$A$1:${Col(s.Headers.Length)}${Math.Max(1, s.Rows.Count + 1)}</definedName>""");
        }
        if (names.Length > 0) sb.Append("<definedNames>").Append(names).Append("</definedNames>");
        sb.Append("</workbook>");
        return sb.ToString();
    }

    private static string WorkbookRels(int n)
    {
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">""");
        for (var i = 1; i <= n; i++)
            sb.Append($"""<Relationship Id="rId{i}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet{i}.xml"/>""");
        sb.Append($"""<Relationship Id="rId{n + 1}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>""");
        sb.Append("</Relationships>");
        return sb.ToString();
    }

    private const string Styles =
        """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
        <numFmts count="2"><numFmt numFmtId="164" formatCode="dd\-mmm\-yyyy hh:mm"/><numFmt numFmtId="165" formatCode="dd\-mmm\-yyyy"/></numFmts>
        <fonts count="3"><font><sz val="11"/><name val="Calibri"/><family val="2"/></font><font><b/><sz val="11"/><color rgb="FFFFFFFF"/><name val="Calibri"/><family val="2"/></font><font><b/><sz val="13"/><color rgb="FF0E3D7E"/><name val="Calibri"/><family val="2"/></font></fonts>
        <fills count="3"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FF0E3D7E"/><bgColor indexed="64"/></patternFill></fill></fills>
        <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
        <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
        <cellXfs count="5">
        <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
        <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1" applyAlignment="1"><alignment wrapText="1" vertical="center"/></xf>
        <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
        <xf numFmtId="0" fontId="2" fillId="0" borderId="0" xfId="0" applyFont="1"/>
        <xf numFmtId="165" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
        </cellXfs>
        <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """;

    private static string Sheet(XlsxSheet s)
    {
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">""");
        sb.Append(s.HeaderRow
            ? """<sheetViews><sheetView workbookViewId="0"><pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews>"""
            : """<sheetViews><sheetView workbookViewId="0"/></sheetViews>""");
        if (s.Widths is { Length: > 0 })
        {
            sb.Append("<cols>");
            for (var i = 0; i < s.Widths.Length; i++)
                sb.Append($"""<col min="{i + 1}" max="{i + 1}" width="{s.Widths[i].ToString(System.Globalization.CultureInfo.InvariantCulture)}" customWidth="1"/>""");
            sb.Append("</cols>");
        }
        sb.Append("<sheetData>");
        var row = 1;
        var headerHeight = s.HeaderRow ? """ ht="32" customHeight="1" """.TrimEnd() : "";
        sb.Append($"""<row r="{row}"{headerHeight}>""");
        for (var c = 0; c < s.Headers.Length; c++)
            Cell(sb, c, row, s.Headers[c], s.HeaderRow ? StyleHeader : StyleTitle);
        sb.Append("</row>");
        foreach (var r in s.Rows)
        {
            row++;
            sb.Append($"""<row r="{row}">""");
            for (var c = 0; c < r.Length; c++)
            {
                // On the summary layout, upper-case rows are section titles.
                var style = !s.HeaderRow && c == 0 && r[c] is string t && t.Length > 3 && t == t.ToUpperInvariant() ? StyleTitle : 0;
                Cell(sb, c, row, r[c], style);
            }
            sb.Append("</row>");
        }
        sb.Append("</sheetData>");
        if (s.HeaderRow && s.Headers.Length > 0)
            sb.Append($"""<autoFilter ref="A1:{Col(s.Headers.Length)}{Math.Max(1, row)}"/>""");
        sb.Append("</worksheet>");
        return sb.ToString();
    }

    private static void Cell(StringBuilder sb, int col, int row, object? v, int style)
    {
        if (v == null) return;
        var r = $"{Col(col + 1)}{row}";
        var st = style > 0 ? $" s=\"{style}\"" : "";
        switch (v)
        {
            case DateTime d:
                var dateOnly = d.TimeOfDay == TimeSpan.Zero;
                sb.Append($"""<c r="{r}" s="{(dateOnly ? StyleDate : StyleDateTime)}"><v>{d.ToOADate().ToString(System.Globalization.CultureInfo.InvariantCulture)}</v></c>""");
                break;
            case int or long or double or float or decimal:
                sb.Append($"""<c r="{r}"{st}><v>{Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)}</v></c>""");
                break;
            case bool b:
                sb.Append($"""<c r="{r}"{st} t="inlineStr"><is><t>{(b ? "Yes" : "No")}</t></is></c>""");
                break;
            default:
                sb.Append($"""<c r="{r}"{st} t="inlineStr"><is><t xml:space="preserve">{Esc(v.ToString() ?? "")}</t></is></c>""");
                break;
        }
    }

    private static string Col(int n)
    {
        var s = "";
        while (n > 0)
        {
            var m = (n - 1) % 26;
            s = (char)('A' + m) + s;
            n = (n - 1) / 26;
        }
        return s;
    }

    private static string SheetName(string name, HashSet<string> used)
    {
        var clean = new string(name.Where(ch => !"[]:*?/\\".Contains(ch)).ToArray());
        if (clean.Length > 31) clean = clean[..31];
        var n = clean;
        for (var i = 2; !used.Add(n); i++) n = $"{clean[..Math.Min(clean.Length, 28)]} {i}";
        return n;
    }

    private static string Esc(string s)
    {
        // Remove characters that are illegal in XML 1.0, then escape.
        var ok = new string(s.Where(ch => ch is '\t' or '\n' or '\r' || ch >= ' ').ToArray());
        return SecurityElement.Escape(ok) ?? "";
    }
}
