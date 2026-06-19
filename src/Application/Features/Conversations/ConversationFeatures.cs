using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using MARVIS.Domain.Entities;
using MARVIS.Application.Common.Interfaces;
using MARVIS.Application.Agent;

namespace MARVIS.Application.Features.Conversations;

public record CreateConversationCommand(string UserId, string Title) : IRequest<Conversation>;

public class CreateConversationCommandHandler : IRequestHandler<CreateConversationCommand, Conversation>
{
    private readonly IMarvisDbContext _context;

    public CreateConversationCommandHandler(IMarvisDbContext context)
    {
        _context = context;
    }

    public async Task<Conversation> Handle(CreateConversationCommand request, CancellationToken cancellationToken)
    {
        var conversation = new Conversation
        {
            Title = request.Title,
            UserId = request.UserId
        };

        _context.Conversations.Add(conversation);
        await _context.SaveChangesAsync(cancellationToken);
        return conversation;
    }
}

public record GetConversationsQuery(string UserId) : IRequest<IEnumerable<Conversation>>;

public class GetConversationsQueryHandler : IRequestHandler<GetConversationsQuery, IEnumerable<Conversation>>
{
    private readonly IMarvisDbContext _context;

    public GetConversationsQueryHandler(IMarvisDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Conversation>> Handle(GetConversationsQuery request, CancellationToken cancellationToken)
    {
        return await _context.Conversations
            .Where(c => c.UserId == request.UserId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}

public record GetConversationMessagesQuery(Guid ConversationId) : IRequest<IEnumerable<Message>>;

public class GetConversationMessagesQueryHandler : IRequestHandler<GetConversationMessagesQuery, IEnumerable<Message>>
{
    private readonly IMarvisDbContext _context;

    public GetConversationMessagesQueryHandler(IMarvisDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Message>> Handle(GetConversationMessagesQuery request, CancellationToken cancellationToken)
    {
        return await _context.Messages
            .Where(m => m.ConversationId == request.ConversationId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}

public record SendMessageCommand(Guid ConversationId, string UserId, string Content) : IRequest<Message>;

public class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, Message>
{
    private readonly IMarvisDbContext _context;
    private readonly AgentGraph _agentGraph;
    private readonly IChatHubContext _chatHubContext;

    public SendMessageCommandHandler(IMarvisDbContext context, AgentGraph agentGraph, IChatHubContext chatHubContext)
    {
        _context = context;
        _agentGraph = agentGraph;
        _chatHubContext = chatHubContext;
    }

    public async Task<Message> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var userMsg = new Message
        {
            ConversationId = request.ConversationId,
            Role = "user",
            Content = request.Content
        };
        _context.Messages.Add(userMsg);
        await _context.SaveChangesAsync(cancellationToken);

        var state = new AgentState
        {
            ConversationId = request.ConversationId.ToString(),
            UserId = request.UserId,
            UserQuery = request.Content
        };

        var finalState = await _agentGraph.ExecuteAsync(state, async (updatedState) =>
        {
            await _chatHubContext.SendStateUpdateAsync(
                updatedState.ConversationId, 
                updatedState.CurrentStepName, 
                updatedState.StepDetails, 
                updatedState.SelectedTool, 
                updatedState.ToolInput
            );
        });

        var assistantMsg = new Message
        {
            ConversationId = request.ConversationId,
            Role = "assistant",
            Content = finalState.FinalResponse,
            IsToolCall = finalState.SelectedTool != "None" && !string.IsNullOrEmpty(finalState.SelectedTool),
            AgentStateUpdateJson = JsonSerializer.Serialize(finalState)
        };
        _context.Messages.Add(assistantMsg);

        if (assistantMsg.IsToolCall)
        {
            var record = new ToolCallRecord
            {
                MessageId = assistantMsg.Id,
                ToolName = finalState.SelectedTool,
                InputParameters = finalState.ToolInput,
                OutputResult = finalState.ToolResult,
                Success = finalState.ToolResultIsValid,
                ExecutionTimeMs = 150
            };
            _context.ToolCallRecords.Add(record);
        }

        var log = new AuditLog
        {
            UserId = request.UserId,
            Activity = Domain.Enums.AuditActivityType.AgentDecision,
            Details = $"Agent query processed. Intent: {finalState.CurrentIntent}, Tool: {finalState.SelectedTool}",
            IPAddress = "127.0.0.1"
        };
        _context.AuditLogs.Add(log);

        await _context.SaveChangesAsync(cancellationToken);

        await _chatHubContext.SendTokenAsync(finalState.ConversationId, "[DONE]");

        return assistantMsg;
    }
}
