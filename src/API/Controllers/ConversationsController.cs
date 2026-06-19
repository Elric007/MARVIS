using System;
using System.Security.Claims;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using MARVIS.Application.Features.Conversations;

namespace MARVIS.API.Controllers;

public class ConversationsController : BaseApiController
{
    private readonly IMediator _mediator;

    public ConversationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    private string GetUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "employee-id";
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateConversationRequest request)
    {
        var command = new CreateConversationCommand(GetUserId(), request.Title);
        var result = await _mediator.Send(command);
        return SuccessResponse(result, "Conversation created successfully");
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var query = new GetConversationsQuery(GetUserId());
        var result = await _mediator.Send(query);
        return SuccessResponse(result, "Conversations retrieved successfully");
    }

    [HttpGet("{id}/messages")]
    public async Task<IActionResult> GetMessages(Guid id)
    {
        var query = new GetConversationMessagesQuery(id);
        var result = await _mediator.Send(query);
        return SuccessResponse(result, "Conversation messages retrieved successfully");
    }

    [HttpPost("{id}/messages")]
    public async Task<IActionResult> SendMessage(Guid id, [FromBody] SendMessageRequest request)
    {
        var command = new SendMessageCommand(id, GetUserId(), request.Content);
        var result = await _mediator.Send(command);
        return SuccessResponse(result, "Message processed by MARVIS");
    }
}

public class CreateConversationRequest
{
    public string Title { get; set; } = "New Conversation";
}

public class SendMessageRequest
{
    public string Content { get; set; } = string.Empty;
}
