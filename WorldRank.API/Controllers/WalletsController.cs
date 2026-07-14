using MediatR;
using Microsoft.AspNetCore.Mvc;
using WorldRank.Application.Wallets;
using WorldRank.Application.Wallets.AdjustBalance;
using WorldRank.Application.Wallets.CreateWallet;
using WorldRank.Application.Wallets.Deposit;
using WorldRank.Application.Wallets.Queries.GetWallet;
using WorldRank.Domain.Enums;
using WorldRank.Domain.Exceptions;

namespace WorldRank.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WalletsController : ControllerBase
{
    private readonly ISender _sender;

    public WalletsController(ISender sender) => _sender = sender;

    // POST api/wallets -> 201 Created (+ Location), 404 unknown player, 409 duplicate, 400 invalid
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateWalletRequest request, CancellationToken ct)
    {
        try
        {
            var wallet = await _sender.Send(
                new CreateWalletCommand(request.PlayerId, request.Currency, request.InitialBalance), ct);

            return CreatedAtAction(nameof(GetWallet),
                new { playerId = request.PlayerId, currency = request.Currency },
                ToResponse(wallet));
        }
        catch (PlayerNotFoundException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status404NotFound);
        }
        catch (DuplicateWalletException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status409Conflict);
        }
        catch (WalletException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    // GET api/wallets/{playerId}/{currency} -> 200 / 404 (cache-aside inside the service)
    [HttpGet("{playerId:int}/{currency}")]
    public async Task<IActionResult> GetWallet(int playerId, Currency currency, CancellationToken ct)
    {
        var wallet = await _sender.Send(new GetWalletQuery(playerId, currency), ct);

        if (wallet is null)
            return Problem($"Player {playerId} does not have a wallet in {currency}.",
                statusCode: StatusCodes.Status404NotFound);

        return Ok(ToResponse(wallet));
    }

    // POST api/wallets/{playerId}/{currency}/deposit -> 200 / 400 / 404
    [HttpPost("{playerId:int}/{currency}/deposit")]
    public async Task<IActionResult> Deposit(int playerId, Currency currency,
        [FromBody] DepositRequest request, CancellationToken ct)
    {
        try
        {
            var wallet = await _sender.Send(new DepositCommand(playerId, currency, request.Amount), ct);

            return Ok(ToResponse(wallet));
        }
        catch (WalletNotFoundException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status404NotFound);
        }
        catch (WalletException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    // POST api/wallets/{playerId}/{currency}/adjustbalance -> 200 / 400 / 404
    // The strategy key in the body picks the funds behaviour at runtime (factory, no if/switch).
    [HttpPost("{playerId:int}/{currency}/adjustbalance")]
    public async Task<IActionResult> AdjustBalance(int playerId, Currency currency,
        [FromBody] AdjustBalanceRequest request, CancellationToken ct)
    {
        try
        {
            var wallet = await _sender.Send(
                new AdjustBalanceCommand(playerId, currency, request.Amount, request.StrategyKey), ct);

            return Ok(ToResponse(wallet));
        }
        catch (WalletNotFoundException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status404NotFound);
        }
        catch (ArgumentException ex)  // unknown strategy key
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        catch (WalletException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static WalletResponse ToResponse(WalletDto wallet) =>
        new(wallet.PlayerId, wallet.Currency.ToString(), wallet.Balance, wallet.IsBlocked);
}

// Request/response DTOs: the API's wire contract, kept separate from the domain entities.
public record CreateWalletRequest(int PlayerId, Currency Currency, decimal InitialBalance);
public record DepositRequest(decimal Amount);
public record AdjustBalanceRequest(decimal Amount, string StrategyKey);
public record WalletResponse(int PlayerId, string Currency, decimal Balance, bool IsBlocked);
