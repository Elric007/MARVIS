using System;
using System.Threading.Tasks;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Application.Agent.Nodes;

public class IntentAnalysisNode : IAgentNode
{
    private readonly IOllamaClient _ollamaClient;

    public IntentAnalysisNode(IOllamaClient ollamaClient)
    {
        _ollamaClient = ollamaClient;
    }

    public string Name => "IntentAnalysis";

    public async Task<AgentState> ExecuteAsync(AgentState state)
    {
        state.CurrentStepName = "Intent Analysis";
        state.StepDetails = "Analyzing the query to determine user intent...";

        var prompt = $"Analyze the user's request: \"{state.UserQuery}\". " +
                     "What is their primary intent? " +
                     "Choose from: LeaveBalanceCheck, LeaveApply, TicketCreate, ReportGenerate, GeneralChat. " +
                     "Output only the intent name in the format: INTENT: <intent_name>.";

        var response = await _ollamaClient.GenerateCompletionAsync(prompt, "You are a routing agent that classifies intents.");
        
        if (response.Contains("INTENT:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = response.Split(new[] { "INTENT:", "intent:" }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 0)
            {
                state.CurrentIntent = parts[0].Trim();
            }
        }

        if (string.IsNullOrEmpty(state.CurrentIntent))
        {
            state.CurrentIntent = "GeneralChat";
        }

        state.StepDetails = $"Intent identified: {state.CurrentIntent}";
        return state;
    }
}
