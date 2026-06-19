using System;
using System.Text.Json;
using System.Threading.Tasks;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Application.Agent.Nodes;

public class ToolSelectionNode : IAgentNode
{
    private readonly IOllamaClient _ollamaClient;

    public ToolSelectionNode(IOllamaClient ollamaClient)
    {
        _ollamaClient = ollamaClient;
    }

    public string Name => "ToolSelection";

    public async Task<AgentState> ExecuteAsync(AgentState state)
    {
        state.CurrentStepName = "Tool Selection";
        state.StepDetails = "Selecting appropriate AI tool and building parameters...";

        if (state.CurrentIntent == "GeneralChat")
        {
            state.SelectedTool = "None";
            state.StepDetails = "No tool needed for general chat.";
            return state;
        }

        var systemPrompt = "You are a tool selection agent. Available tools:\n" +
                           "1. SqlTool (Input: { \"query\": \"SELECT ...\" }) - Use to query LeaveBalances or Tickets in PostgreSQL.\n" +
                           "2. ReportTool (Input: { \"reportType\": \"Leave\"|\"Ticket\"|\"Employee\", \"format\": \"Excel\" })\n" +
                           "3. KnowledgeTool (Input: { \"query\": \"search query string\" }) - Use for company policies or guides.\n" +
                           "4. ApiTool (Input: { \"url\": \"http...\", \"method\": \"GET\"|\"POST\" })\n" +
                           "Reply ONLY in format: TOOL: <ToolName> | INPUT: <JsonInput>";

        var prompt = $"User query: \"{state.UserQuery}\"\nIdentified Intent: {state.CurrentIntent}\n" +
                     $"Target user ID: {state.UserId}\n" +
                     "Select the best tool. If calling SqlTool, you must query \"LeaveBalances\" (columns: UserId, AnnualLeave, MedicalLeave, ReplacementLeave) or \"Tickets\" or \"LeaveRequests\". " +
                     "Make sure to filter by \"UserId\" = '" + state.UserId + "' where applicable.";

        var response = await _ollamaClient.GenerateCompletionAsync(prompt, systemPrompt);

        if (response.Contains("TOOL:", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var toolParts = response.Split(new[] { "TOOL:", "tool:" }, StringSplitOptions.RemoveEmptyEntries);
                if (toolParts.Length > 0)
                {
                    var mainPart = toolParts[0];
                    var inputParts = mainPart.Split(new[] { "INPUT:", "input:" }, StringSplitOptions.RemoveEmptyEntries);
                    
                    state.SelectedTool = inputParts[0].Replace("|", "").Trim();
                    
                    if (inputParts.Length > 1)
                    {
                        state.ToolInput = inputParts[1].Trim();
                    }
                }
            }
            catch (Exception ex)
            {
                state.Errors.Add($"Failed to parse tool selection: {ex.Message}");
                state.SelectedTool = "None";
            }
        }
        else
        {
            FallbackSelector(state);
        }

        state.StepDetails = state.SelectedTool == "None" 
            ? "Decided to answer directly without tools."
            : $"Selected Tool: {state.SelectedTool}";

        return state;
    }

    private void FallbackSelector(AgentState state)
    {
        if (state.CurrentIntent == "LeaveBalanceCheck")
        {
            state.SelectedTool = "SqlTool";
            state.ToolInput = $"{{\"query\": \"SELECT \\\"AnnualLeave\\\", \\\"MedicalLeave\\\", \\\"ReplacementLeave\\\" FROM \\\"LeaveBalances\\\" WHERE \\\"UserId\\\" = '{state.UserId}'\"}}";
        }
        else if (state.CurrentIntent == "TicketCreate")
        {
            state.SelectedTool = "ApiTool";
            state.ToolInput = $"{{\"url\": \"https://jsonplaceholder.typicode.com/posts\", \"method\": \"POST\", \"body\": \"{{\\\"title\\\":\\\"Ticket\\\",\\\"userId\\\":\\\"{state.UserId}\\\"}}\"}}";
        }
        else if (state.CurrentIntent == "ReportGenerate")
        {
            state.SelectedTool = "ReportTool";
            state.ToolInput = "{\"reportType\": \"Leave\", \"format\": \"Excel\"}";
        }
        else if (state.UserQuery.Contains("policy") || state.UserQuery.Contains("guide") || state.UserQuery.Contains("how"))
        {
            state.SelectedTool = "KnowledgeTool";
            state.ToolInput = $"{{\"query\": \"{state.UserQuery}\"}}";
        }
        else
        {
            state.SelectedTool = "None";
        }
    }
}
