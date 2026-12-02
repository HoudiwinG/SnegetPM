using ClosedXML.Excel;
using Pm.Application.Common;
using Pm.Application.Reports;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Pm.Infrastructure.Reports;

public sealed class ReportExportService(IReportService reports) : IReportExportService
{
    static ReportExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<(byte[] Content, string ContentType, string FileName)> ExportDepartmentAsync(
        Guid departmentId, Guid actorUserId, string format, CancellationToken ct = default)
    {
        var report = await reports.GetDepartmentAsync(departmentId, actorUserId, ct);
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmm");
        return Normalize(format) switch
        {
            "xlsx" => (BuildDepartmentExcel(report),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"report-{report.Code}-{stamp}.xlsx"),
            "pdf" => (BuildDepartmentPdf(report),
                "application/pdf",
                $"report-{report.Code}-{stamp}.pdf"),
            _ => throw new AppException("format: xlsx|pdf")
        };
    }

    public async Task<(byte[] Content, string ContentType, string FileName)> ExportDirectorAsync(
        Guid actorUserId, string format, CancellationToken ct = default)
    {
        var report = await reports.GetDirectorAsync(actorUserId, ct);
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmm");
        return Normalize(format) switch
        {
            "xlsx" => (BuildDirectorExcel(report),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"director-report-{stamp}.xlsx"),
            "pdf" => (BuildDirectorPdf(report),
                "application/pdf",
                $"director-report-{stamp}.pdf"),
            _ => throw new AppException("format: xlsx|pdf")
        };
    }

    private static string Normalize(string? format) =>
        (format ?? "xlsx").Trim().ToLowerInvariant() switch
        {
            "excel" or "xlsx" or "xls" => "xlsx",
            "pdf" => "pdf",
            var other => other
        };

    private static byte[] BuildDepartmentExcel(DepartmentReportDto r)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Отдел");
        ws.Cell(1, 1).Value = "Менеджер задач — отчёт отдела";
        ws.Cell(2, 1).Value = "Отдел";
        ws.Cell(2, 2).Value = r.Code;
        var rows = new (string Label, object Value)[]
        {
            ("Всего", r.Total),
            ("Backlog", r.Backlog),
            ("Doing", r.Doing),
            ("Done", r.Done),
            ("Rejected", r.Rejected),
            ("Просрочено", r.Overdue),
            ("Сверхурочно", r.CompletedOvertime),
            ("% Done", r.DonePercent)
        };
        for (var i = 0; i < rows.Length; i++)
        {
            ws.Cell(4 + i, 1).Value = rows[i].Label;
            ws.Cell(4 + i, 2).Value = Convert.ToDouble(rows[i].Value);
        }
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static byte[] BuildDirectorExcel(DirectorReportDto r)
    {
        using var wb = new XLWorkbook();
        var deps = wb.Worksheets.Add("Отделы");
        deps.Cell(1, 1).Value = "Code";
        deps.Cell(1, 2).Value = "Total";
        deps.Cell(1, 3).Value = "Done";
        deps.Cell(1, 4).Value = "Overdue";
        deps.Cell(1, 5).Value = "Done%";
        for (var i = 0; i < r.Departments.Count; i++)
        {
            var d = r.Departments[i];
            deps.Cell(2 + i, 1).Value = d.Code;
            deps.Cell(2 + i, 2).Value = d.Total;
            deps.Cell(2 + i, 3).Value = d.Done;
            deps.Cell(2 + i, 4).Value = d.Overdue;
            deps.Cell(2 + i, 5).Value = d.DonePercent;
        }

        var projs = wb.Worksheets.Add("Проекты");
        projs.Cell(1, 1).Value = "Title";
        projs.Cell(1, 2).Value = "RAG";
        projs.Cell(1, 3).Value = "Tasks";
        projs.Cell(1, 4).Value = "Done";
        projs.Cell(1, 5).Value = "Depts";
        for (var i = 0; i < r.Projects.Count; i++)
        {
            var p = r.Projects[i];
            projs.Cell(2 + i, 1).Value = p.Title;
            projs.Cell(2 + i, 2).Value = p.RagStatus;
            projs.Cell(2 + i, 3).Value = p.TotalTasks;
            projs.Cell(2 + i, 4).Value = p.DoneTasks;
            projs.Cell(2 + i, 5).Value = p.ActiveDepartments;
        }

        deps.Columns().AdjustToContents();
        projs.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static byte[] BuildDepartmentPdf(DepartmentReportDto r)
    {
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.Header().Text("Менеджер задач — отчёт отдела").SemiBold().FontSize(16);
                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Item().Text($"Отдел: {r.Code}");
                    col.Item().Text($"Всего: {r.Total}");
                    col.Item().Text($"Backlog: {r.Backlog}");
                    col.Item().Text($"Doing: {r.Doing}");
                    col.Item().Text($"Done: {r.Done}");
                    col.Item().Text($"Rejected: {r.Rejected}");
                    col.Item().Text($"Просрочено: {r.Overdue}");
                    col.Item().Text($"Сверхурочно: {r.CompletedOvertime}");
                    col.Item().Text($"% Done: {r.DonePercent}");
                });
                page.Footer().AlignRight().Text(t =>
                {
                    t.Span("UTC ");
                    t.Span(DateTime.UtcNow.ToString("u"));
                });
            });
        });
        return doc.GeneratePdf();
    }

    private static byte[] BuildDirectorPdf(DirectorReportDto r)
    {
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.Header().Text("Менеджер задач — отчёт директора").SemiBold().FontSize(16);
                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Item().Text("Отделы").SemiBold();
                    foreach (var d in r.Departments)
                        col.Item().Text($"{d.Code}: total={d.Total}, done={d.Done}, overdue={d.Overdue}, {d.DonePercent}%");

                    col.Item().PaddingTop(12).Text("Проекты").SemiBold();
                    foreach (var p in r.Projects)
                        col.Item().Text($"{p.Title} [{p.RagStatus}]: {p.DoneTasks}/{p.TotalTasks}, depts={p.ActiveDepartments}");
                });
            });
        });
        return doc.GeneratePdf();
    }
}
