using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using StackExchange.Redis;
using System.Text.Json.Serialization;
using MARVIS.Application.Common.Interfaces;
using MARVIS.Application.Agent;
using MARVIS.Application.Agent.Nodes;
using MARVIS.Domain.Interfaces;
using MARVIS.Infrastructure.Persistence;
using MARVIS.Infrastructure.Cache;
using MARVIS.Infrastructure.AI;
using MARVIS.Infrastructure.Knowledge;
using MARVIS.Infrastructure.Auth;
using MARVIS.Infrastructure.Repositories;
using MARVIS.Infrastructure.Tools;
using MARVIS.Infrastructure.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.SetIsOriginAllowed(origin => true)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddDbContext<MarvisDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IMarvisDbContext>(provider => provider.GetRequiredService<MarvisDbContext>());

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var config = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";
    return ConnectionMultiplexer.Connect(config);
});
builder.Services.AddScoped<IRedisCacheService, RedisCacheService>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddMediatR(cfg => 
    cfg.RegisterServicesFromAssembly(typeof(MARVIS.Application.Features.Conversations.CreateConversationCommand).Assembly));

builder.Services.AddHttpClient();
builder.Services.AddHttpClient<IVectorDbService, QdrantVectorDbService>();
builder.Services.AddHttpClient<IOllamaClient, OllamaClient>(client =>
{
    client.Timeout = System.TimeSpan.FromSeconds(300);
});
builder.Services.AddHttpClient<IDoclingClient, DoclingClient>();

builder.Services.AddSignalR();
builder.Services.AddScoped<IChatHubContext, ChatHubContextWrapper>();

builder.Services.AddScoped<IntentAnalysisNode>();
builder.Services.AddScoped<ToolSelectionNode>();
builder.Services.AddScoped<ToolExecutionNode>();
builder.Services.AddScoped<ResultValidationNode>();
builder.Services.AddScoped<ResponseGenerationNode>();
builder.Services.AddScoped<AgentGraph>();

builder.Services.AddScoped<IGetLeaveBalanceRepository, GetLeaveBalanceRepository>();
builder.Services.AddScoped<IApplyLeaveRepository, ApplyLeaveRepository>();
builder.Services.AddScoped<ICreateTicketRepository, CreateTicketRepository>();
builder.Services.AddScoped<IUpdateTicketRepository, UpdateTicketRepository>();
builder.Services.AddScoped<IGetTicketsRepository, GetTicketsRepository>();
builder.Services.AddScoped<ISaveAuditLogRepository, SaveAuditLogRepository>();

builder.Services.AddScoped<ITool, ApiTool>();
builder.Services.AddScoped<ITool, SqlTool>();
builder.Services.AddScoped<ITool, ReportTool>();
builder.Services.AddScoped<ITool, KnowledgeTool>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Keycloak:Authority"] ?? "http://localhost/realms/marvis";
        options.Audience = builder.Configuration["Keycloak:Audience"] ?? "account";
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = false, // relaxed for local dev
            ValidateLifetime = true,
            ValidateIssuerSigningKey = false,
            SignatureValidator = delegate (string token, Microsoft.IdentityModel.Tokens.TokenValidationParameters parameters)
            {
                var jwtHandler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
                return jwtHandler.ReadJwtToken(token);
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.UseStaticFiles();

// Automigrate database on startup with retries
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<MarvisDbContext>();
    int retries = 5;
    while (retries > 0)
    {
        try
        {
            context.Database.EnsureCreated();
            System.Console.WriteLine("Database initialized successfully.");
            break;
        }
        catch (System.Exception ex)
        {
            retries--;
            System.Console.WriteLine($"Database initialization failed: {ex.Message}. Retries remaining: {retries}");
            if (retries == 0)
            {
                throw;
            }
            System.Threading.Thread.Sleep(2000);
        }
    }
}

app.MapControllers();
app.MapHub<ChatHub>("/chathub");

app.Run();
