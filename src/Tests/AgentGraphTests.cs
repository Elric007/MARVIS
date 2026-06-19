using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using MARVIS.Application.Agent;
using MARVIS.Application.Agent.Nodes;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Tests;

public class AgentGraphTests
{
    private class MockOllamaClient : IOllamaClient
    {
        public Task<string> GenerateCompletionAsync(string prompt, string? systemPrompt = null)
        {
            if (prompt.Contains("Executed Tool:"))
            {
                return Task.FromResult("You have 20 days of Annual Leave remaining.");
            }
            if (prompt.Contains("Identified Intent:"))
            {
                return Task.FromResult("TOOL: SqlTool | INPUT: {\"query\": \"SELECT * FROM LeaveBalances\"}");
            }
            if (prompt.Contains("Analyze the user's request:"))
            {
                return Task.FromResult("INTENT: LeaveBalanceCheck");
            }
            return Task.FromResult("I am MARVIS");
        }

        public Task<float[]> GenerateEmbeddingsAsync(string text)
        {
            return Task.FromResult(new float[384]);
        }

        public Task<string> ChatAsync(List<(string role, string content)> messages, string? systemPrompt = null)
        {
            return Task.FromResult("Chat response");
        }
    }

    private class MockSqlTool : Domain.Interfaces.ITool
    {
        public string Name => "SqlTool";
        public string Description => "Mock SQL Tool";
        public string InputSchema => "{}";
        public Task<bool> ValidateAsync(string jsonInput) => Task.FromResult(true);
        public Task<string> ExecuteAsync(string jsonInput, string userId) => 
            Task.FromResult("{\"success\": true, \"data\": \"You have 20 days of Annual Leave remaining.\"}");
    }

    [Fact]
    public async Task AgentGraph_ShouldExecuteSuccessfully_ForLeaveQuery()
    {
        var ollama = new MockOllamaClient();
        var intentNode = new IntentAnalysisNode(ollama);
        var selectNode = new ToolSelectionNode(ollama);
        
        var tools = new List<Domain.Interfaces.ITool> { new MockSqlTool() };
        var execNode = new ToolExecutionNode(tools);
        
        var validationNode = new ResultValidationNode();
        var responseNode = new ResponseGenerationNode(ollama);

        var graph = new AgentGraph(intentNode, selectNode, execNode, validationNode, responseNode);

        var initialState = new AgentState
        {
            ConversationId = Guid.NewGuid().ToString(),
            UserId = "test-user-id",
            UserQuery = "Check my leave balance"
        };

        var finalState = await graph.ExecuteAsync(initialState, (state) => Task.CompletedTask);

        Assert.Equal("LeaveBalanceCheck", finalState.CurrentIntent);
        Assert.Equal("SqlTool", finalState.SelectedTool);
        Assert.True(finalState.ToolResultIsValid);
        Assert.Empty(finalState.Errors);
        Assert.Equal("You have 20 days of Annual Leave remaining.", finalState.FinalResponse);
    }
}
