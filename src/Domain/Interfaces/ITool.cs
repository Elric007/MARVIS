using System.Threading.Tasks;

namespace MARVIS.Domain.Interfaces;

public interface ITool
{
    string Name { get; }
    string Description { get; }
    string InputSchema { get; }
    Task<bool> ValidateAsync(string jsonInput);
    Task<string> ExecuteAsync(string jsonInput, string userId);
}
