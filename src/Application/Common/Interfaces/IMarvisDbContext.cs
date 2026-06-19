using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MARVIS.Domain.Entities;

namespace MARVIS.Application.Common.Interfaces;

public interface IMarvisDbContext
{
    DbSet<User> Users { get; }
    DbSet<Conversation> Conversations { get; }
    DbSet<Message> Messages { get; }
    DbSet<Ticket> Tickets { get; }
    DbSet<LeaveBalance> LeaveBalances { get; }
    DbSet<LeaveRequest> LeaveRequests { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<ToolCallRecord> ToolCallRecords { get; }
    DbSet<KnowledgeDocument> KnowledgeDocuments { get; }
    
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
