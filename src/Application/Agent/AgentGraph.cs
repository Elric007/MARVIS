using System;
using System.Threading.Tasks;
using MARVIS.Application.Agent.Nodes;

namespace MARVIS.Application.Agent;

public class AgentGraph
{
    private readonly IntentAnalysisNode _intentNode;
    private readonly ToolSelectionNode _toolSelectNode;
    private readonly ToolExecutionNode _toolExecNode;
    private readonly ResultValidationNode _validationNode;
    private readonly ResponseGenerationNode _responseNode;

    public AgentGraph(
        IntentAnalysisNode intentNode,
        ToolSelectionNode toolSelectNode,
        ToolExecutionNode toolExecNode,
        ResultValidationNode validationNode,
        ResponseGenerationNode responseNode)
    {
        _intentNode = intentNode;
        _toolSelectNode = toolSelectNode;
        _toolExecNode = toolExecNode;
        _validationNode = validationNode;
        _responseNode = responseNode;
    }

    public async Task<AgentState> ExecuteAsync(AgentState initialState, Func<AgentState, Task> onStateUpdate)
    {
        var state = initialState;
        state.IterationCount = 0;

        await onStateUpdate(state);
        state = await _intentNode.ExecuteAsync(state);

        while (state.IterationCount < 5)
        {
            state.IterationCount++;

            await onStateUpdate(state);
            state = await _toolSelectNode.ExecuteAsync(state);

            if (state.SelectedTool == "None" || string.IsNullOrEmpty(state.SelectedTool))
            {
                break;
            }

            await onStateUpdate(state);
            state = await _toolExecNode.ExecuteAsync(state);

            await onStateUpdate(state);
            state = await _validationNode.ExecuteAsync(state);

            if (state.ToolResultIsValid)
            {
                break;
            }

            if (state.Errors.Count > 3)
            {
                break;
            }
        }

        await onStateUpdate(state);
        state = await _responseNode.ExecuteAsync(state);

        await onStateUpdate(state);
        return state;
    }
}
