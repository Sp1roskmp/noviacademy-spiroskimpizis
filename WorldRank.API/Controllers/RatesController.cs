using MediatR;
using Microsoft.AspNetCore.Mvc;
using WorldRank.Application.Rates.Queries.GetRates;

namespace WorldRank.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RatesController : ControllerBase
{
    private readonly ISender _sender;

    public RatesController(ISender sender) => _sender = sender;

    // GET api/rates -> 200 (rates kept fresh by the RatesSyncJob; cache-aside in the handler)
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var rates = await _sender.Send(new GetRatesQuery(), ct);

        return Ok(rates.Select(r => new RateResponse(r.Currency.ToString(), r.Rate, r.FetchedAtUtc)));
    }
}

public record RateResponse(string Currency, decimal Rate, DateTime FetchedAtUtc);
