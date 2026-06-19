using System;
using System.Data;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MARVIS.Domain.Interfaces;
using MARVIS.Infrastructure.Persistence;

namespace MARVIS.Infrastructure.Tools;

public class SqlTool : ITool
{
    private readonly MarvisDbContext _context;

    public SqlTool(MarvisDbContext context)
    {
        _context = context;
    }

    public string Name => "SqlTool";
    public string Description => "Runs read SQL queries on the database. Input schema takes a 'query' string parameter. Unsafe operations (INSERT/UPDATE/DELETE/DROP/ALTER) are blocked.";

    public string InputSchema => JsonSerializer.Serialize(new
    {
        type = "object",
        properties = new
        {
            query = new { type = "string" }
        },
        required = new[] { "query" }
    });

    public Task<bool> ValidateAsync(string jsonInput)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonInput);
            var root = doc.RootElement;
            if (root.TryGetProperty("query", out var queryProp))
            {
                var query = queryProp.GetString()?.Trim().ToUpperInvariant() ?? "";
                
                if (query.Contains("DELETE") || query.Contains("DROP") || query.Contains("UPDATE") || 
                    query.Contains("INSERT") || query.Contains("ALTER") || query.Contains("CREATE") || 
                    query.Contains("TRUNCATE"))
                {
                    return Task.FromResult(false);
                }

                return Task.FromResult(query.StartsWith("SELECT") || query.StartsWith("WITH"));
            }
            return Task.FromResult(false);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public async Task<string> ExecuteAsync(string jsonInput, string userId)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonInput);
            var root = doc.RootElement;
            var query = root.GetProperty("query").GetString()!;

            var connection = _context.Database.GetDbConnection();
            if (connection.State != ConnectionState.Open)
            {
                await connection.OpenAsync();
            }

            using var command = connection.CreateCommand();
            command.CommandText = query;
            
            using var reader = await command.ExecuteReaderAsync();
            var dt = new DataTable();
            dt.Load(reader);

            var rows = new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>>();
            foreach (DataRow row in dt.Rows)
            {
                var dict = new System.Collections.Generic.Dictionary<string, object>();
                foreach (DataColumn col in dt.Columns)
                {
                    dict[col.ColumnName] = row[col] == DBNull.Value ? null! : row[col];
                }
                rows.Add(dict);
            }

            return JsonSerializer.Serialize(new
            {
                success = true,
                rowCount = rows.Count,
                results = rows
            });
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new
            {
                success = false,
                error = ex.Message
            });
        }
    }
}
