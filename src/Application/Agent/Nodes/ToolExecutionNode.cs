using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MARVIS.Domain.Interfaces;

namespace MARVIS.Application.Agent.Nodes;

public class ToolExecutionNode : IAgentNode
{
    private readonly IEnumerable<ITool> _tools;

    public ToolExecutionNode(IEnumerable<ITool> tools)
    {
        _tools = tools;
    }

    public string Name => "ToolExecution";

    public async Task<AgentState> ExecuteAsync(AgentState state)
    {
        state.CurrentStepName = "Tool Execution";
        
        if (state.SelectedTool == "None" || string.IsNullOrEmpty(state.SelectedTool))
        {
            state.StepDetails = "Skipping execution (no tool selected).";
            return state;
        }

        var tool = _tools.FirstOrDefault(t => t.Name.Equals(state.SelectedTool, StringComparison.OrdinalIgnoreCase));
        if (tool == null)
        {
            state.Errors.Add($"Tool '{state.SelectedTool}' was selected but not found in registered tools.");
            state.SelectedTool = "None";
            return state;
        }

        state.StepDetails = $"Executing {tool.Name} with input: {state.ToolInput}...";

        try
        {
            var isValid = await tool.ValidateAsync(state.ToolInput);
            if (!isValid)
            {
                state.Errors.Add($"Tool input validation failed for {tool.Name}. Input: {state.ToolInput}");
                state.ToolResult = $"{{\"success\": false, \"error\": \"Invalid arguments for {tool.Name}\"}}";
                return state;
            }

            var result = await tool.ExecuteAsync(state.ToolInput, state.UserId);
            state.ToolResult = result;
            state.StepDetails = $"Successfully executed {tool.Name}.";
        }
        catch (Exception ex)
        {
            state.Errors.Add($"Error executing tool {tool.Name}: {ex.Message}");
            state.ToolResult = $"{{\"success\": false, \"error\": \"{ex.Message}\"}}";
        }

        return state;
    }
}
