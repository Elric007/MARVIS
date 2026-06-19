using System;

namespace MARVIS.Domain.Entities;

public class LeaveBalance : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public int AnnualLeave { get; set; } = 20;
    public int MedicalLeave { get; set; } = 14;
    public int ReplacementLeave { get; set; } = 5;
}
