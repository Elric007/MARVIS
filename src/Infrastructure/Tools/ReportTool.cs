using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using MARVIS.Domain.Interfaces;
using MARVIS.Infrastructure.Persistence;

namespace MARVIS.Infrastructure.Tools;

public class ReportTool : ITool
{
    private readonly MarvisDbContext _context;

    public ReportTool(MarvisDbContext context)
    {
        _context = context;
    }

    public string Name => "ReportTool";
    public string Description => "Generates Leave, Ticket, or Employee reports in Excel format. Input schema takes 'reportType' (Leave, Ticket, Employee) and 'format' (Excel).";

    public string InputSchema => JsonSerializer.Serialize(new
    {
        type = "object",
        properties = new
        {
            reportType = new { type = "string", @enum = new[] { "Leave", "Ticket", "Employee" } },
            format = new { type = "string", @enum = new[] { "Excel", "PDF" } }
        },
        required = new[] { "reportType", "format" }
    });

    public Task<bool> ValidateAsync(string jsonInput)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonInput);
            var root = doc.RootElement;
            return Task.FromResult(root.TryGetProperty("reportType", out _) && root.TryGetProperty("format", out _));
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public async Task<string> ExecuteAsync(string jsonInput, string userId)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonInput);
            var root = doc.RootElement;
            var reportType = root.GetProperty("reportType").GetString()!;
            var format = root.GetProperty("format").GetString()!;

            var tempDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "reports");
            if (!Directory.Exists(tempDir))
            {
                Directory.CreateDirectory(tempDir);
            }

            var fileId = Guid.NewGuid().ToString();
            var fileName = $"MARVIS_{reportType}_Report_{DateTime.UtcNow:yyyyMMdd}_{fileId.Substring(0, 8)}.xlsx";
            var filePath = Path.Combine(tempDir, fileName);

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add($"{reportType} Report");

            ws.Cell("A1").Value = $"MARVIS {reportType} System Export";
            ws.Cell("A1").Style.Font.Bold = true;
            ws.Cell("A1").Style.Font.FontSize = 16;
            ws.Cell("A2").Value = $"Generated at: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC by user {userId}";
            ws.Cell("A2").Style.Font.Italic = true;

            if (reportType.Equals("Leave", StringComparison.OrdinalIgnoreCase))
            {
                ws.Cell("A4").Value = "Employee ID";
                ws.Cell("B4").Value = "Leave Type";
                ws.Cell("C4").Value = "Start Date";
                ws.Cell("D4").Value = "End Date";
                ws.Cell("E4").Value = "Status";
                ws.Cell("F4").Value = "Reason";
                ws.Range("A4:F4").Style.Font.Bold = true;

                var leaves = await _context.LeaveRequests.ToListAsync();
                int row = 5;
                foreach (var leave in leaves)
                {
                    ws.Cell(row, 1).Value = leave.UserId;
                    ws.Cell(row, 2).Value = leave.LeaveType.ToString();
                    ws.Cell(row, 3).Value = leave.StartDate.ToString("yyyy-MM-dd");
                    ws.Cell(row, 4).Value = leave.EndDate.ToString("yyyy-MM-dd");
                    ws.Cell(row, 5).Value = leave.Status.ToString();
                    ws.Cell(row, 6).Value = leave.Reason;
                    row++;
                }
            }
            else if (reportType.Equals("Ticket", StringComparison.OrdinalIgnoreCase))
            {
                ws.Cell("A4").Value = "Ticket ID";
                ws.Cell("B4").Value = "Title";
                ws.Cell("C4").Value = "Category";
                ws.Cell("D4").Value = "Priority";
                ws.Cell("E4").Value = "Status";
                ws.Cell("F4").Value = "Assigned To";
                ws.Cell("G4").Value = "Created At";
                ws.Range("A4:G4").Style.Font.Bold = true;

                var tickets = await _context.Tickets.ToListAsync();
                int row = 5;
                foreach (var ticket in tickets)
                {
                    ws.Cell(row, 1).Value = ticket.Id.ToString();
                    ws.Cell(row, 2).Value = ticket.Title;
                    ws.Cell(row, 3).Value = ticket.Category.ToString();
                    ws.Cell(row, 4).Value = ticket.Priority.ToString();
                    ws.Cell(row, 5).Value = ticket.Status.ToString();
                    ws.Cell(row, 6).Value = ticket.AssignedTo;
                    ws.Cell(row, 7).Value = ticket.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss");
                    row++;
                }
            }
            else
            {
                ws.Cell("A4").Value = "Employee ID";
                ws.Cell("B4").Value = "Annual Leave Balance";
                ws.Cell("C4").Value = "Medical Leave Balance";
                ws.Cell("D4").Value = "Replacement Leave Balance";
                ws.Range("A4:D4").Style.Font.Bold = true;

                var balances = await _context.LeaveBalances.ToListAsync();
                int row = 5;
                foreach (var bal in balances)
                {
                    ws.Cell(row, 1).Value = bal.UserId;
                    ws.Cell(row, 2).Value = bal.AnnualLeave;
                    ws.Cell(row, 3).Value = bal.MedicalLeave;
                    ws.Cell(row, 4).Value = bal.ReplacementLeave;
                    row++;
                }
            }

            ws.Columns().AdjustToContents();
            workbook.SaveAs(filePath);

            var downloadUrl = $"/api/reports/download/{fileName}";

            return JsonSerializer.Serialize(new
            {
                success = true,
                message = "Report generated successfully",
                reportType = reportType,
                format = format,
                fileName = fileName,
                url = downloadUrl
            });
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new
            {
                success = false,
                error = ex.Message
            });
        }
    }
}
