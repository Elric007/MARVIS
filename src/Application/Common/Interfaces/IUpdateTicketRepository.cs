using System.Threading.Tasks;
using MARVIS.Domain.Entities;

namespace MARVIS.Application.Common.Interfaces;

public interface IUpdateTicketRepository
{
    Task<Ticket?> UpdateAsync(Ticket ticket);
}
