using System;
using MARVIS.Domain.Enums;

namespace MARVIS.Domain.Entities;

public class LeaveRequest : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public LeaveType LeaveType { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public string ApprovedBy { get; set; } = string.Empty;
}
