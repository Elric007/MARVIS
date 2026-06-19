using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Infrastructure.SignalR;

public class ChatHub : Hub
{
    public async Task JoinConversation(string conversationId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, conversationId);
    }

    public async Task LeaveConversation(string conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, conversationId);
    }
}

public class ChatHubContextWrapper : IChatHubContext
{
    private readonly IHubContext<ChatHub> _hubContext;

    public ChatHubContextWrapper(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendStateUpdateAsync(string conversationId, string stepName, string details, string toolName, string toolInput)
    {
        await _hubContext.Clients.Group(conversationId).SendAsync("StateUpdate", new
        {
            conversationId,
            stepName,
            details,
            toolName,
            toolInput
        });
    }

    public async Task SendTokenAsync(string conversationId, string token)
    {
        await _hubContext.Clients.Group(conversationId).SendAsync("ReceiveToken", new
        {
            conversationId,
            token
        });
    }
}
