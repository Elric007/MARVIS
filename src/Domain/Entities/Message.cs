using System;

namespace MARVIS.Domain.Entities;

public class Message : BaseEntity
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsStreaming { get; set; }
    public bool IsToolCall { get; set; }
    public string? AgentStateUpdateJson { get; set; }
}
