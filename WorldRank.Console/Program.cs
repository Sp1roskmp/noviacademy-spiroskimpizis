using WorldRank;
using WorldRank.Exceptions;
using Microsoft.Extensions.Logging;
using NLog.Extensions.Logging;

IPlayerRepository playerRepo = new InMemoryPlayerRepository();
IWalletRepository walletRepo = new InMemoryWalletRepository();

using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.ClearProviders();
    builder.SetMinimumLevel(LogLevel.Trace);
    builder.AddNLog("nlog.config");
});

var walletService = new WalletService(walletRepo, loggerFactory.CreateLogger<WalletService>());

while (true)
{
	Console.WriteLine("\n=== WorldRank Player Registry ===");
	Console.WriteLine("1. Add player");
	Console.WriteLine("2. List all players");
	Console.WriteLine("3. Find player by name");
	Console.WriteLine("4. Delete player by ID");
	Console.WriteLine("5. Add wallet to player");
    Console.WriteLine("6. List wallets for player");
    Console.WriteLine("7. Group players by score");
    Console.WriteLine("0. Exit");
	Console.Write("> ");

	Action? action = Console.ReadLine() switch
	{
		"1" => AddPlayer,
		"2" => ListPlayers,
		"3" => FindPlayer,
        "4" => DeletePlayer,
        "5" => AddWallet,
        "6" => ListWallets,
        "7" => GroupByScore,
        "0" => null,
		_ => () => Console.WriteLine("Unknown option.")
	};

	if (action is null)
		return; // "0" selected — exit

	action();
}

void AddPlayer()
{
    Console.Write("Name: ");
    var name = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(name))
    {
        Console.WriteLine("Name cannot be empty.");
        return;
    }

    Console.Write("Score: ");
    var scoreInput = Console.ReadLine();
    if (!int.TryParse(scoreInput, out var score))
    {
        Console.WriteLine("Score must be a whole number.");
        return;
    }

    var player = new Player(name);
    player.UpdateScore(score);

    playerRepo.AddPlayer(player);          // was: players.Add(player);
    Console.WriteLine("Player added successfully.");
}

void ListPlayers()
{
    var players = playerRepo.GetAllSortedByScore().ToList();   // was: the field
    if (players.Count == 0)
    {
        Console.WriteLine("No players registered.");
        return;
    }

    foreach (var p in players)
        Console.WriteLine(p);
}

void FindPlayer()
{
    Console.Write("Search by name: ");
    var term = Console.ReadLine() ?? string.Empty;

    var player = playerRepo.FindByName(term);   // was: players.FirstOrDefault(...)

    if (player is null)
    {
        Console.WriteLine("No player found.");
        return;
    }

    Console.WriteLine(player);
}

void DeletePlayer()
{
    Console.Write("Player id: ");
    if (!int.TryParse(Console.ReadLine(), out var id))
    {
        Console.WriteLine("Id must be a whole number.");
        return;
    }

    Console.WriteLine(playerRepo.DeletePlayer(id) ? "Player deleted." : "No player found.");
}

void AddWallet()
{
    Console.Write("Player id: ");
    if (!int.TryParse(Console.ReadLine(), out var id))
    {
        Console.WriteLine("Id must be a whole number.");
        return;
    }

    if (playerRepo.FindPlayer(id) is null)
    {
        Console.WriteLine("No player found.");
        return;
    }

    Console.Write($"Currency ({string.Join(", ", Enum.GetNames<Currency>())}): ");
    if (!Enum.TryParse<Currency>(Console.ReadLine(), true, out var currency))
    {
        Console.WriteLine("Unknown currency.");
        return;
    }

    Console.Write("Initial balance: ");
    if (!decimal.TryParse(Console.ReadLine(), out var balance) || balance < 0)
    {
        Console.WriteLine("Balance must be a non-negative number.");
        return;
    }

    try
    {
        walletService.AddWallet(id, currency, balance);
        Console.WriteLine("Wallet added successfully.");
    }
    catch (WalletException ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}

void ListWallets()
{
    Console.Write("Player id: ");
    if (!int.TryParse(Console.ReadLine(), out var id))
    {
        Console.WriteLine("Id must be a whole number.");
        return;
    }

    var wallets = walletRepo.GetByPlayer(id).ToList();
    if (wallets.Count == 0)
    {
        Console.WriteLine("No wallets for this player.");
        return;
    }

    foreach (var w in wallets)
        Console.WriteLine(w);
}

void GroupByScore()
{
    var groups = playerRepo.GroupPlayersByScore();
    if (groups.Count == 0)
    {
        Console.WriteLine("No players registered.");
        return;
    }

    foreach (var group in groups)
    {
        Console.WriteLine($"Score {group.Key}:");
        foreach (var p in group.Value)
            Console.WriteLine($"  {p.Name}");
    }
}