using System.Threading.Tasks;
using MARVIS.Domain.Entities;

namespace MARVIS.Application.Common.Interfaces;

public interface ISaveAuditLogRepository
{
    Task SaveAsync(AuditLog log);
}
