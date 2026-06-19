using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace MARVIS.Application.Agent.Nodes;

public class ResultValidationNode : IAgentNode
{
    public string Name => "ResultValidation";

    public Task<AgentState> ExecuteAsync(AgentState state)
    {
        state.CurrentStepName = "Result Validation";
        
        if (state.SelectedTool == "None" || string.IsNullOrEmpty(state.SelectedTool))
        {
            state.ToolResultIsValid = true;
            state.StepDetails = "Validation skipped (no tool executed).";
            return Task.FromResult(state);
        }

        state.StepDetails = $"Validating results returned from {state.SelectedTool}...";

        try
        {
            using var doc = JsonDocument.Parse(state.ToolResult);
            var root = doc.RootElement;
            
            bool isSuccess = true;
            if (root.TryGetProperty("success", out var successProp))
            {
                isSuccess = successProp.ValueKind == JsonValueKind.True;
            }
            else if (root.TryGetProperty("error", out _))
            {
                isSuccess = false;
            }

            state.ToolResultIsValid = isSuccess;
            if (!isSuccess)
            {
                if (root.TryGetProperty("error", out var errProp))
                {
                    state.Errors.Add($"Tool error: {errProp.GetString()}");
                }
                else
                {
                    state.Errors.Add("Tool failed execution without a specified error message.");
                }
            }
        }
        catch (Exception ex)
        {
            state.ToolResultIsValid = false;
            state.Errors.Add($"Invalid JSON response format from tool: {ex.Message}");
        }

        state.StepDetails = state.ToolResultIsValid 
            ? "Tool results verified and validated."
            : "Tool results validation failed.";

        return Task.FromResult(state);
    }
}
