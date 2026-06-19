using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MARVIS.Domain.Entities;
using MARVIS.Application.Common.Interfaces;
using MARVIS.Infrastructure.Persistence;

namespace MARVIS.Infrastructure.Repositories;

public class GetLeaveBalanceRepository : IGetLeaveBalanceRepository
{
    private readonly MarvisDbContext _context;

    public GetLeaveBalanceRepository(MarvisDbContext context)
    {
        _context = context;
    }

    public async Task<LeaveBalance?> GetByUserIdAsync(string userId)
    {
        return await _context.LeaveBalances
            .FirstOrDefaultAsync(b => b.UserId == userId);
    }
}

public class ApplyLeaveRepository : IApplyLeaveRepository
{
    private readonly MarvisDbContext _context;

    public ApplyLeaveRepository(MarvisDbContext context)
    {
        _context = context;
    }

    public async Task<LeaveRequest> ApplyAsync(LeaveRequest request)
    {
        _context.LeaveRequests.Add(request);
        
        var requestedDays = (request.EndDate.Date - request.StartDate.Date).Days + 1;
        requestedDays = Math.Max(1, requestedDays);

        var balance = await _context.LeaveBalances.FirstOrDefaultAsync(b => b.UserId == request.UserId);
        if (balance != null)
        {
            switch (request.LeaveType)
            {
                case Domain.Enums.LeaveType.Annual:
                    balance.AnnualLeave = Math.Max(0, balance.AnnualLeave - requestedDays);
                    break;
                case Domain.Enums.LeaveType.Medical:
                    balance.MedicalLeave = Math.Max(0, balance.MedicalLeave - requestedDays);
                    break;
                case Domain.Enums.LeaveType.Replacement:
                    balance.ReplacementLeave = Math.Max(0, balance.ReplacementLeave - requestedDays);
                    break;
            }
        }

        await _context.SaveChangesAsync();
        return request;
    }
}

public class CreateTicketRepository : ICreateTicketRepository
{
    private readonly MarvisDbContext _context;

    public CreateTicketRepository(MarvisDbContext context)
    {
        _context = context;
    }

    public async Task<Ticket> CreateAsync(Ticket ticket)
    {
        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync();
        return ticket;
    }
}

public class UpdateTicketRepository : IUpdateTicketRepository
{
    private readonly MarvisDbContext _context;

    public UpdateTicketRepository(MarvisDbContext context)
    {
        _context = context;
    }

    public async Task<Ticket?> UpdateAsync(Ticket ticket)
    {
        var existing = await _context.Tickets.FindAsync(ticket.Id);
        if (existing == null) return null;

        existing.Title = ticket.Title;
        existing.Description = ticket.Description;
        existing.Priority = ticket.Priority;
        existing.Category = ticket.Category;
        existing.Status = ticket.Status;
        existing.AssignedTo = ticket.AssignedTo;

        await _context.SaveChangesAsync();
        return existing;
    }
}

public class GetTicketsRepository : IGetTicketsRepository
{
    private readonly MarvisDbContext _context;

    public GetTicketsRepository(MarvisDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Ticket>> GetAllAsync()
    {
        return await _context.Tickets.OrderByDescending(t => t.CreatedAt).ToListAsync();
    }

    public async Task<Ticket?> GetByIdAsync(Guid id)
    {
        return await _context.Tickets.FindAsync(id);
    }

    public async Task<IEnumerable<Ticket>> GetByUserIdAsync(string userId)
    {
        return await _context.Tickets
            .Where(t => t.CreatedBy == userId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }
}

public class SaveAuditLogRepository : ISaveAuditLogRepository
{
    private readonly MarvisDbContext _context;

    public SaveAuditLogRepository(MarvisDbContext context)
    {
        _context = context;
    }

    public async Task SaveAsync(AuditLog log)
    {
        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }
}
