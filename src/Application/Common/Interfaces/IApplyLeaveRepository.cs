using System.Threading.Tasks;
using MARVIS.Domain.Entities;

namespace MARVIS.Application.Common.Interfaces;

public interface IApplyLeaveRepository
{
    Task<LeaveRequest> ApplyAsync(LeaveRequest request);
}
