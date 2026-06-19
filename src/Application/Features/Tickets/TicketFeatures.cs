using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MARVIS.Domain.Entities;
using MARVIS.Domain.Enums;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Application.Features.Tickets;

public record CreateTicketCommand(string Title, string Description, TicketPriority Priority, TicketCategory Category) : IRequest<Ticket>;

public class CreateTicketCommandHandler : IRequestHandler<CreateTicketCommand, Ticket>
{
    private readonly ICreateTicketRepository _createRepo;

    public CreateTicketCommandHandler(ICreateTicketRepository createRepo)
    {
        _createRepo = createRepo;
    }

    public async Task<Ticket> Handle(CreateTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = new Ticket
        {
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority,
            Category = request.Category,
            Status = TicketStatus.Open
        };

        return await _createRepo.CreateAsync(ticket);
    }
}

public record UpdateTicketCommand(Guid Id, string Title, string Description, TicketPriority Priority, TicketCategory Category, TicketStatus Status, string AssignedTo) : IRequest<Ticket?>;

public class UpdateTicketCommandHandler : IRequestHandler<UpdateTicketCommand, Ticket?>
{
    private readonly IUpdateTicketRepository _updateRepo;

    public UpdateTicketCommandHandler(IUpdateTicketRepository updateRepo)
    {
        _updateRepo = updateRepo;
    }

    public async Task<Ticket?> Handle(UpdateTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = new Ticket
        {
            Id = request.Id,
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority,
            Category = request.Category,
            Status = request.Status,
            AssignedTo = request.AssignedTo
        };

        return await _updateRepo.UpdateAsync(ticket);
    }
}

public record GetTicketsQuery(string? UserId = null) : IRequest<IEnumerable<Ticket>>;

public class GetTicketsQueryHandler : IRequestHandler<GetTicketsQuery, IEnumerable<Ticket>>
{
    private readonly IGetTicketsRepository _getRepo;

    public GetTicketsQueryHandler(IGetTicketsRepository getRepo)
    {
        _getRepo = getRepo;
    }

    public async Task<IEnumerable<Ticket>> Handle(GetTicketsQuery request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.UserId))
        {
            return await _getRepo.GetByUserIdAsync(request.UserId);
        }
        return await _getRepo.GetAllAsync();
    }
}

public record GetTicketByIdQuery(Guid Id) : IRequest<Ticket?>;

public class GetTicketByIdQueryHandler : IRequestHandler<GetTicketByIdQuery, Ticket?>
{
    private readonly IGetTicketsRepository _getRepo;

    public GetTicketByIdQueryHandler(IGetTicketsRepository getRepo)
    {
        _getRepo = getRepo;
    }

    public async Task<Ticket?> Handle(GetTicketByIdQuery request, CancellationToken cancellationToken)
    {
        return await _getRepo.GetByIdAsync(request.Id);
    }
}
