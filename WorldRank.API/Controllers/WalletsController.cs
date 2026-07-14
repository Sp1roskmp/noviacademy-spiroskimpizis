using Microsoft.AspNetCore.Mvc;
using WorldRank.Application.Services;
using WorldRank.Domain.Entities;
using WorldRank.Domain.Enums;
using WorldRank.Domain.Exceptions;

namespace WorldRank.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WalletsController : ControllerBase
{
    private readonly WalletService _wallets;

    public WalletsController(WalletService wallets) => _wallets = wallets;

    // POST api/wallets -> 201 Created (+ Location), 404 unknown player, 409 duplicate, 400 invalid
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateWalletRequest request, CancellationToken ct)
    {
        try
        {
            await _wallets.CreateWalletAsync(request.PlayerId, request.Currency, request.InitialBalance, ct);

            var wallet = await _wallets.GetWalletAsync(request.PlayerId, request.Currency, ct);

            return CreatedAtAction(nameof(GetWallet),
                new { playerId = request.PlayerId, currency = request.Currency },
                ToResponse(wallet!));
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
        var wallet = await _wallets.GetWalletAsync(playerId, currency, ct);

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
            var wallet = await _wallets.DepositAsync(playerId, currency, request.Amount, ct);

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

    private static WalletResponse ToResponse(Wallet wallet) =>
        new(wallet.PlayerId, wallet.Currency.ToString(), wallet.Balance, wallet.IsBlocked);
}

// Request/response DTOs: the API's wire contract, kept separate from the domain entities.
public record CreateWalletRequest(int PlayerId, Currency Currency, decimal InitialBalance);
public record DepositRequest(decimal Amount);
public record WalletResponse(int PlayerId, string Currency, decimal Balance, bool IsBlocked);
