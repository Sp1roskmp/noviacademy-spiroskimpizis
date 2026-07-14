using System.Text.Json.Serialization;
using Autofac;
using Autofac.Extensions.DependencyInjection;
using NLog.Extensions.Logging;
using WorldRank.Application;
using WorldRank.Application.Interfaces;
using WorldRank.Infrastructure;
using WorldRank.Infrastructure.Caching;

var builder = WebApplication.CreateBuilder(args);

// Autofac replaces the built-in container (it absorbs every builder.Services.* registration)
// so the keyed strategy registrations + IIndex<,> lookup become available.
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(b => b.RegisterModule(new ApplicationModule()));

builder.Logging.ClearProviders();
builder.Logging.AddNLog("nlog.config");

var connectionString = builder.Configuration.GetConnectionString("WorldRank")
   ?? throw new InvalidOperationException("Connection string 'WorldRank' not found.");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ICache, MemoryCacheStore>();

// Registers MediatR (handlers + logging behavior), the funds strategies, and the
// PlayerService/WalletService the handlers delegate to. Controllers stay thin (ISender).
builder.Services.AddApplication();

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