using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MARVIS.Domain.Entities;

namespace MARVIS.Application.Common.Interfaces;

public interface IGetTicketsRepository
{
    Task<IEnumerable<Ticket>> GetAllAsync();
    Task<Ticket?> GetByIdAsync(Guid id);
    Task<IEnumerable<Ticket>> GetByUserIdAsync(string userId);
}
