using System.Threading.Tasks;
using MARVIS.Domain.Entities;

namespace MARVIS.Application.Common.Interfaces;

public interface ICreateTicketRepository
{
    Task<Ticket> CreateAsync(Ticket ticket);
}
