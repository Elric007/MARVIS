namespace MARVIS.Domain.Enums;

public enum TicketPriority
{
    Low,
    Medium,
    High,
    Critical
}

public enum TicketCategory
{
    Technical,
    HR,
    Billing,
    Facilities,
    General
}

public enum TicketStatus
{
    Open,
    InProgress,
    Resolved,
    Closed
}

public enum LeaveType
{
    Annual,
    Medical,
    Replacement
}

public enum LeaveStatus
{
    Pending,
    Approved,
    Rejected
}

public enum AuditActivityType
{
    Auth,
    UserAction,
    ToolExecution,
    AgentDecision
}
