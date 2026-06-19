using System.Threading.Tasks;
using MARVIS.Domain.Entities;

namespace MARVIS.Application.Common.Interfaces;

public interface IGetLeaveBalanceRepository
{
    Task<LeaveBalance?> GetByUserIdAsync(string userId);
}
