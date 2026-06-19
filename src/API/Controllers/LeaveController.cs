using System;
using System.Security.Claims;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using MARVIS.Domain.Enums;
using MARVIS.Application.Features.Leave;

namespace MARVIS.API.Controllers;

public class LeaveController : BaseApiController
{
    private readonly IMediator _mediator;

    public LeaveController(IMediator mediator)
    {
        _mediator = mediator;
    }

    private string GetUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "employee-id";
    }

    [HttpGet("balance")]
    public async Task<IActionResult> GetBalance()
    {
        var query = new CheckLeaveBalanceQuery(GetUserId());
        var result = await _mediator.Send(query);
        if (result == null)
        {
            return SuccessResponse(new { AnnualLeave = 20, MedicalLeave = 14, ReplacementLeave = 5 }, "Default leave balance returned");
        }
        return SuccessResponse(result, "Leave balance retrieved successfully");
    }

    [HttpPost("apply")]
    public async Task<IActionResult> Apply([FromBody] ApplyLeaveRequest request)
    {
        var command = new ApplyLeaveCommand(GetUserId(), request.LeaveType, request.StartDate, request.EndDate, request.Reason);
        var result = await _mediator.Send(command);
        return SuccessResponse(result, "Leave application submitted successfully");
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory()
    {
        var query = new GetLeaveHistoryQuery(GetUserId());
        var result = await _mediator.Send(query);
        return SuccessResponse(result, "Leave history retrieved successfully");
    }
}

public class ApplyLeaveRequest
{
    public LeaveType LeaveType { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Reason { get; set; } = string.Empty;
}
