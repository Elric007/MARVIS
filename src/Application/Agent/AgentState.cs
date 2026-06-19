using System.Collections.Generic;

namespace MARVIS.Application.Agent;

public class AgentState
{
    public string ConversationId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string UserQuery { get; set; } = string.Empty;
    public string CurrentIntent { get; set; } = string.Empty;
    public string SelectedTool { get; set; } = string.Empty;
    public string ToolInput { get; set; } = string.Empty;
    public string ToolResult { get; set; } = string.Empty;
    public bool ToolResultIsValid { get; set; }
    public string FinalResponse { get; set; } = string.Empty;
    public int IterationCount { get; set; }
    public List<string> Errors { get; set; } = new();
    public string CurrentStepName { get; set; } = string.Empty;
    public string StepDetails { get; set; } = string.Empty;
}
