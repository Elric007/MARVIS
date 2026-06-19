using System;
using MARVIS.Domain.Enums;

namespace MARVIS.Domain.Entities;

public class AuditLog : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public AuditActivityType Activity { get; set; }
    public string Details { get; set; } = string.Empty;
    public string IPAddress { get; set; } = string.Empty;
}
