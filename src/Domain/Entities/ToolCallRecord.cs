using System;

namespace MARVIS.Domain.Entities;

public class ToolCallRecord : BaseEntity
{
    public Guid MessageId { get; set; }
    public string ToolName { get; set; } = string.Empty;
    public string InputParameters { get; set; } = string.Empty;
    public string OutputResult { get; set; } = string.Empty;
    public bool Success { get; set; }
    public long ExecutionTimeMs { get; set; }
}
