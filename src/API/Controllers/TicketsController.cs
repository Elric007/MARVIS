using System;
using System.Security.Claims;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using MARVIS.Domain.Enums;
using MARVIS.Application.Features.Tickets;

namespace MARVIS.API.Controllers;

public class TicketsController : BaseApiController
{
    private readonly IMediator _mediator;

    public TicketsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    private string GetUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "employee-id";
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTicketCommand command)
    {
        var result = await _mediator.Send(command);
        return SuccessResponse(result, "Ticket created successfully");
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Employee";
        var query = role == "Admin" || role == "Manager" 
            ? new GetTicketsQuery() 
            : new GetTicketsQuery(GetUserId());
            
        var result = await _mediator.Send(query);
        return SuccessResponse(result, "Tickets retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _mediator.Send(new GetTicketByIdQuery(id));
        if (result == null) return NotFound();
        return SuccessResponse(result, "Ticket details retrieved");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTicketRequest request)
    {
        var command = new UpdateTicketCommand(id, request.Title, request.Description, request.Priority, request.Category, request.Status, request.AssignedTo);
        var result = await _mediator.Send(command);
        if (result == null) return NotFound();
        return SuccessResponse(result, "Ticket updated successfully");
    }
}

public class UpdateTicketRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; }
    public TicketCategory Category { get; set; }
    public TicketStatus Status { get; set; }
    public string AssignedTo { get; set; } = "Unassigned";
}
