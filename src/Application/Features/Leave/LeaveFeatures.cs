using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using MARVIS.Domain.Entities;
using MARVIS.Domain.Enums;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Application.Features.Leave;

public record ApplyLeaveCommand(string UserId, LeaveType LeaveType, DateTime StartDate, DateTime EndDate, string Reason) : IRequest<LeaveRequest>;

public class ApplyLeaveCommandHandler : IRequestHandler<ApplyLeaveCommand, LeaveRequest>
{
    private readonly IApplyLeaveRepository _applyRepo;

    public ApplyLeaveCommandHandler(IApplyLeaveRepository applyRepo)
    {
        _applyRepo = applyRepo;
    }

    public async Task<LeaveRequest> Handle(ApplyLeaveCommand request, CancellationToken cancellationToken)
    {
        var leave = new LeaveRequest
        {
            UserId = request.UserId,
            LeaveType = request.LeaveType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Reason = request.Reason,
            Status = LeaveStatus.Pending
        };

        return await _applyRepo.ApplyAsync(leave);
    }
}

public record CheckLeaveBalanceQuery(string UserId) : IRequest<LeaveBalance?>;

public class CheckLeaveBalanceQueryHandler : IRequestHandler<CheckLeaveBalanceQuery, LeaveBalance?>
{
    private readonly IGetLeaveBalanceRepository _balanceRepo;

    public CheckLeaveBalanceQueryHandler(IGetLeaveBalanceRepository balanceRepo)
    {
        _balanceRepo = balanceRepo;
    }

    public async Task<LeaveBalance?> Handle(CheckLeaveBalanceQuery request, CancellationToken cancellationToken)
    {
        return await _balanceRepo.GetByUserIdAsync(request.UserId);
    }
}

public record GetLeaveHistoryQuery(string UserId) : IRequest<IEnumerable<LeaveRequest>>;

public class GetLeaveHistoryQueryHandler : IRequestHandler<GetLeaveHistoryQuery, IEnumerable<LeaveRequest>>
{
    private readonly IMarvisDbContext _context;

    public GetLeaveHistoryQueryHandler(IMarvisDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<LeaveRequest>> Handle(GetLeaveHistoryQuery request, CancellationToken cancellationToken)
    {
        return await _context.LeaveRequests
            .Where(r => r.UserId == request.UserId)
            .OrderByDescending(r => r.StartDate)
            .ToListAsync(cancellationToken);
    }
}
