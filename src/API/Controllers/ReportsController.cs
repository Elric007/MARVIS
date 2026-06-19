using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using MARVIS.Domain.Interfaces;

namespace MARVIS.API.Controllers;

public class ReportsController : BaseApiController
{
    private readonly System.Collections.Generic.IEnumerable<ITool> _tools;

    public ReportsController(System.Collections.Generic.IEnumerable<ITool> tools)
    {
        _tools = tools;
    }

    private string GetUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "employee-id";
    }

    [HttpPost("generate")]
    public async Task<IActionResult> Generate([FromBody] GenerateReportRequest request)
    {
        var reportTool = _tools.FirstOrDefault(t => t.Name == "ReportTool");
        if (reportTool == null)
        {
            return ErrorResponse("Report generation tool is not configured.");
        }

        var jsonInput = JsonSerializer.Serialize(new
        {
            reportType = request.ReportType,
            format = request.Format
        });

        var resultJson = await reportTool.ExecuteAsync(jsonInput, GetUserId());
        using var doc = JsonDocument.Parse(resultJson);
        var root = doc.RootElement;

        bool success = root.TryGetProperty("success", out var sProp) && sProp.GetBoolean();
        if (!success)
        {
            var err = root.TryGetProperty("error", out var eProp) ? eProp.GetString() : "Unknown error";
            return ErrorResponse($"Failed to generate report: {err}");
        }

        var downloadUrl = root.GetProperty("url").GetString();
        var fileName = root.GetProperty("fileName").GetString();

        return SuccessResponse(new { url = downloadUrl, fileName = fileName }, "Report generated successfully.");
    }

    [HttpGet("download/{filename}")]
    public IActionResult Download(string filename)
    {
        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "reports", filename);
        if (!System.IO.File.Exists(filePath))
        {
            return NotFound("Report file not found.");
        }

        var bytes = System.IO.File.ReadAllBytes(filePath);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", filename);
    }
}

public class GenerateReportRequest
{
    public string ReportType { get; set; } = "Leave";
    public string Format { get; set; } = "Excel";
}
