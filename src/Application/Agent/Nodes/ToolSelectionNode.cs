using System;
using System.Linq;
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

        // If this is a retry/subsequent iteration, immediately use the robust rule-based fallback selector
        // to avoid infinite loops and save compute time on CPU-only local LLMs.
        if (state.IterationCount > 1)
        {
            FallbackSelector(state);
            state.StepDetails = $"Selected Tool (Fallback): {state.SelectedTool}";
            return state;
        }

        var systemPrompt = "You are a tool selection agent. Available tools:\n" +
                           "1. SqlTool (Input: { \"query\": \"SELECT ...\" }) - Use to query LeaveBalances or Tickets in PostgreSQL. " +
                           "IMPORTANT: PostgreSQL queries must use double quotes for case-sensitive table and column names (e.g., \"LeaveBalances\", \"UserId\", \"AnnualLeave\"). " +
                           "Do not use SQL parameters or placeholders like :userId or @userId; inline the value directly (e.g., \"UserId\" = 'employee-id').\n" +
                           "2. ReportTool (Input: { \"reportType\": \"Leave\"|\"Ticket\"|\"Employee\", \"format\": \"Excel\" })\n" +
                           "3. KnowledgeTool (Input: { \"query\": \"search query string\" }) - Use for company policies or guides.\n" +
                           "4. ApiTool (Input: { \"url\": \"http...\", \"method\": \"GET\"|\"POST\" })\n" +
                           "Reply ONLY in format: TOOL: <ToolName> | INPUT: <JsonInput>";

        var prompt = $"User query: \"{state.UserQuery}\"\nIdentified Intent: {state.CurrentIntent}\n" +
                     $"Target user ID: {state.UserId}\n" +
                     "Select the best tool. If calling SqlTool, you must construct a valid PostgreSQL query. " +
                     "Table names and column names must be double-quoted. " +
                     "Example query to check leave balance for a user: SELECT \"AnnualLeave\", \"MedicalLeave\", \"ReplacementLeave\" FROM \"LeaveBalances\" WHERE \"UserId\" = '" + state.UserId + "'\n" +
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
                    
                    var selectedToolText = inputParts[0].Replace("|", "").Trim();
                    var knownTools = new[] { "SqlTool", "ReportTool", "KnowledgeTool", "ApiTool" };
                    var matchedTool = knownTools.FirstOrDefault(t => selectedToolText.Contains(t, StringComparison.OrdinalIgnoreCase));
                    
                    state.SelectedTool = matchedTool ?? "None";
                    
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
            state.SelectedTool = "None";
        }

        // Validate selected tool against identified intent for local LLM routing robustness.
        // Fall back to rule-based selector if the model chose None or an incompatible tool.
        var isValidToolForIntent = true;
        if (state.CurrentIntent == "LeaveBalanceCheck" && state.SelectedTool != "SqlTool") isValidToolForIntent = false;
        if (state.CurrentIntent == "LeaveApply" && state.SelectedTool != "SqlTool") isValidToolForIntent = false;
        if (state.CurrentIntent == "TicketCreate" && state.SelectedTool != "SqlTool" && state.SelectedTool != "ApiTool") isValidToolForIntent = false;
        if (state.CurrentIntent == "ReportGenerate" && state.SelectedTool != "ReportTool") isValidToolForIntent = false;

        if (state.SelectedTool == "None" || !isValidToolForIntent)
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
