using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Application.Agent.Nodes;

public class ResponseGenerationNode : IAgentNode
{
    private readonly IOllamaClient _ollamaClient;

    public ResponseGenerationNode(IOllamaClient ollamaClient)
    {
        _ollamaClient = ollamaClient;
    }

    public string Name => "ResponseGeneration";

    public async Task<AgentState> ExecuteAsync(AgentState state)
    {
        state.CurrentStepName = "Response Generation";
        state.StepDetails = "Formulating user response...";

        var systemPrompt = "You are MARVIS, a helpful corporate assistant. Use the tool results to answer the user request. " +
                           "Keep responses formatted in Markdown. Be concise and polite.";

        var errorsStr = string.Join(", ", state.Errors);
        var prompt = $"User Query: {state.UserQuery}\n" +
                     $"Intent: {state.CurrentIntent}\n" +
                     $"Executed Tool: {state.SelectedTool}\n" +
                     $"Tool Input: {state.ToolInput}\n" +
                     $"Tool Result: {state.ToolResult}\n" +
                     $"Errors (if any): {errorsStr}\n\n" +
                     "Please generate a friendly final response based on this information.";

        var response = await _ollamaClient.GenerateCompletionAsync(prompt, systemPrompt);
        state.FinalResponse = response;
        state.StepDetails = "Final response generated.";

        return state;
    }
}
