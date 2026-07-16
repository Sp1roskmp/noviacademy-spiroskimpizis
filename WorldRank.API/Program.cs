using System.Text.Json.Serialization;
using Autofac;
using Autofac.Extensions.DependencyInjection;
using NLog.Extensions.Logging;
using Polly;
using Polly.Extensions.Http;
using Quartz;
using WorldRank.API.Jobs;
using WorldRank.Application;
using WorldRank.Application.Interfaces;
using WorldRank.Infrastructure;
using WorldRank.Infrastructure.Caching;
using WorldRank.Infrastructure.Gateway;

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

// ---- Day 8: typed HTTP gateway + Polly resilience ----
// The circuit breaker MUST be one shared instance: its open/closed state only means
// something if every request sees the same circuit (deck's #1 Polly mistake).
var circuitBreaker = HttpPolicyExtensions
    .HandleTransientHttpError()
    .CircuitBreakerAsync(handledEventsAllowedBeforeBreaking: 3, durationOfBreak: TimeSpan.FromSeconds(30));

builder.Services.AddHttpClient<IExternalRatesGateway, EcbRatesGateway>(client =>
    {
        client.BaseAddress = new Uri("https://www.ecb.europa.eu/");
        client.Timeout = TimeSpan.FromSeconds(15);
    })
    // Retry 3 times with exponential back-off (2s, 4s, 8s) on 5xx / 408 / network errors...
    .AddPolicyHandler(HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt))))
    // ...and give up fast while the (shared) circuit is open.
    .AddPolicyHandler(circuitBreaker);

// ---- Day 8: Quartz - the periodic sync job (every minute, second 0) ----
builder.Services.AddQuartz(q =>
{
    var jobKey = new JobKey("RatesSyncJob");
    q.AddJob<RatesSyncJob>(opts => opts.WithIdentity(jobKey));
    q.AddTrigger(opts => opts
        .ForJob(jobKey)
        .WithIdentity("RatesSyncJob-trigger")
        .WithCronSchedule("0 0/1 * * * ?"));   // sec min hour day month day-of-week
});
builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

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

// Makes the implicit top-level-statements Program class visible to
// WebApplicationFactory<Program> in the integration tests.
public partial class Program { }