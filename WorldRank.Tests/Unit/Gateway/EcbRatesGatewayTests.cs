using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using WorldRank.Domain.Enums;
using WorldRank.Infrastructure.Gateway;

namespace WorldRank.Tests.Unit.Gateway;

// Gateway test from the lab: HttpClient is driven by a stubbed HttpMessageHandler that
// returns a canned ECB XML document - no network involved. This proves the parsing
// (including the default-namespace gotcha) and the anti-corruption filtering.
public class EcbRatesGatewayTests
{
    private const string EcbXml = """
        <?xml version="1.0" encoding="UTF-8"?>
        <gesmes:Envelope xmlns:gesmes="http://www.gesmes.org/xml/2002-08-01"
                         xmlns="http://www.ecb.int/vocabulary/2002-08-01/eurofxref">
          <gesmes:subject>Reference rates</gesmes:subject>
          <Cube>
            <Cube time="2026-07-16">
              <Cube currency="USD" rate="1.1406"/>
              <Cube currency="GBP" rate="0.85093"/>
              <Cube currency="JPY" rate="170.5"/>
              <Cube currency="XXX" rate="9.99"/>
            </Cube>
          </Cube>
        </gesmes:Envelope>
        """;

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpResponseMessage _response;

        public StubHandler(HttpResponseMessage response) => _response = response;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(_response);
    }

    private static EcbRatesGateway GatewayReturning(HttpResponseMessage response)
    {
        var http = new HttpClient(new StubHandler(response)) { BaseAddress = new Uri("https://unit.test/") };
        return new EcbRatesGateway(http, NullLogger<EcbRatesGateway>.Instance);
    }

    [Fact]
    public async Task GetLatestRatesAsync_ParsesKnownCurrencies_AndAddsEurBase()
    {
        var gateway = GatewayReturning(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(EcbXml)
        });

        var rates = await gateway.GetLatestRatesAsync();

        // EUR (base, injected) + USD + GBP. JPY and XXX are not in our Currency enum -> filtered out.
        rates.Should().HaveCount(3);
        rates.Should().ContainSingle(r => r.Currency == Currency.EUR).Which.Rate.Should().Be(1m);
        rates.Should().ContainSingle(r => r.Currency == Currency.USD).Which.Rate.Should().Be(1.1406m);
        rates.Should().ContainSingle(r => r.Currency == Currency.GBP).Which.Rate.Should().Be(0.85093m);
    }

    [Fact]
    public async Task GetLatestRatesAsync_NonSuccessStatus_Throws()
    {
        var gateway = GatewayReturning(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        var act = () => gateway.GetLatestRatesAsync();

        await act.Should().ThrowAsync<HttpRequestException>();
    }
}
