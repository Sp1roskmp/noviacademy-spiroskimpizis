using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace WorldRank.Tests.Integration;

// Full-pipeline tests: real routing, model binding, MediatR handlers, EF Core (SQLite),
// caching, and Problem Details - only the database engine, the clock-driven job, and
// the external HTTP feed are swapped for test doubles.
public class WalletsApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public WalletsApiTests(CustomWebApplicationFactory factory) => _client = factory.CreateClient();

    private record PlayerResponse(int Id, string Name, int Score);
    private record WalletResponse(int PlayerId, string Currency, decimal Balance, bool IsBlocked);

    private async Task<int> CreatePlayerAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/players", new { name = $"T-{Guid.NewGuid():N}", score = 10 });
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var player = await response.Content.ReadFromJsonAsync<PlayerResponse>();
        return player!.Id;
    }

    [Fact]
    public async Task PostPlayer_Returns201_AndPlayerIsRetrievable()
    {
        var id = await CreatePlayerAsync();

        var get = await _client.GetAsync($"/api/players/{id}");

        get.StatusCode.Should().Be(HttpStatusCode.OK);
        (await get.Content.ReadFromJsonAsync<PlayerResponse>())!.Id.Should().Be(id);
    }

    [Fact]
    public async Task GetPlayer_Unknown_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync("/api/players/1");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task PostWallet_Returns201_WithLocationHeader()
    {
        var playerId = await CreatePlayerAsync();

        var response = await _client.PostAsJsonAsync("/api/wallets",
            new { playerId, currency = "EUR", initialBalance = 100m });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().ContainEquivalentOf($"/api/wallets/{playerId}/EUR");

        var wallet = await response.Content.ReadFromJsonAsync<WalletResponse>();
        wallet!.Balance.Should().Be(100m);
        wallet.Currency.Should().Be("EUR");
    }

    [Fact]
    public async Task PostWallet_ForUnknownPlayer_Returns404()
    {
        var response = await _client.PostAsJsonAsync("/api/wallets",
            new { playerId = 1, currency = "EUR", initialBalance = 5m });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PostWallet_Duplicate_Returns409()
    {
        var playerId = await CreatePlayerAsync();
        await _client.PostAsJsonAsync("/api/wallets", new { playerId, currency = "EUR", initialBalance = 10m });

        var duplicate = await _client.PostAsJsonAsync("/api/wallets",
            new { playerId, currency = "EUR", initialBalance = 10m });

        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Deposit_Returns200_WithUpdatedBalance()
    {
        var playerId = await CreatePlayerAsync();
        await _client.PostAsJsonAsync("/api/wallets", new { playerId, currency = "EUR", initialBalance = 100m });

        var response = await _client.PostAsJsonAsync($"/api/wallets/{playerId}/EUR/deposit", new { amount = 50m });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<WalletResponse>())!.Balance.Should().Be(150m);
    }

    [Fact]
    public async Task Deposit_NegativeAmount_Returns400()
    {
        var playerId = await CreatePlayerAsync();
        await _client.PostAsJsonAsync("/api/wallets", new { playerId, currency = "EUR", initialBalance = 100m });

        var response = await _client.PostAsJsonAsync($"/api/wallets/{playerId}/EUR/deposit", new { amount = -1m });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AdjustBalance_AddStrategy_Returns200_WithNewBalance()
    {
        var playerId = await CreatePlayerAsync();
        await _client.PostAsJsonAsync("/api/wallets", new { playerId, currency = "EUR", initialBalance = 100m });

        var response = await _client.PostAsJsonAsync($"/api/wallets/{playerId}/EUR/adjustbalance",
            new { amount = 25m, strategyKey = "add" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<WalletResponse>())!.Balance.Should().Be(125m);
    }

    [Fact]
    public async Task AdjustBalance_UnknownStrategyKey_Returns400()
    {
        var playerId = await CreatePlayerAsync();
        await _client.PostAsJsonAsync("/api/wallets", new { playerId, currency = "EUR", initialBalance = 100m });

        var response = await _client.PostAsJsonAsync($"/api/wallets/{playerId}/EUR/adjustbalance",
            new { amount = 25m, strategyKey = "banana" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetWallet_SecondCall_IsServedFromCache_SameBody()
    {
        var playerId = await CreatePlayerAsync();
        await _client.PostAsJsonAsync("/api/wallets", new { playerId, currency = "USD", initialBalance = 77m });

        var first = await _client.GetFromJsonAsync<WalletResponse>($"/api/wallets/{playerId}/USD");
        var second = await _client.GetFromJsonAsync<WalletResponse>($"/api/wallets/{playerId}/USD");

        first.Should().BeEquivalentTo(second); // cache-aside returns the same data
    }

    [Fact]
    public async Task GetRates_Returns200()
    {
        var response = await _client.GetAsync("/api/rates");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
