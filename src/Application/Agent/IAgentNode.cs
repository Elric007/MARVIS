using System.Threading.Tasks;

namespace MARVIS.Application.Agent;

public interface IAgentNode
{
    string Name { get; }
    Task<AgentState> ExecuteAsync(AgentState state);
}
