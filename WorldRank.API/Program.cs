using System.Text.Json.Serialization;
using NLog.Extensions.Logging;
using WorldRank.Application.Interfaces;
using WorldRank.Application.Services;
using WorldRank.Application.Strategies;
using WorldRank.Infrastructure;
using WorldRank.Infrastructure.Caching;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddNLog("nlog.config");

var connectionString = builder.Configuration.GetConnectionString("WorldRank")
   ?? throw new InvalidOperationException("Connection string 'WorldRank' not found.");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ICache, MemoryCacheStore>();

// The services own the caching (cache-aside + write-through); controllers stay thin.
builder.Services.AddScoped<PlayerService>();
builder.Services.AddScoped<WalletService>();
builder.Services.AddSingleton<IFundsStrategy, AddFundsStrategy>();
builder.Services.AddSingleton<IFundsStrategy, SubtractFundsStrategy>();
builder.Services.AddSingleton<IFundsStrategy, ForceSubtractFundsStrategy>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/",() => Results.Redirect("/swagger"));
}

app.MapControllers();
app.Run();