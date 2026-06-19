using System.Threading.Tasks;

namespace MARVIS.Application.Common.Interfaces;

public interface IChatHubContext
{
    Task SendStateUpdateAsync(string conversationId, string stepName, string details, string toolName, string toolInput);
    Task SendTokenAsync(string conversationId, string token);
}
