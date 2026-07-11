using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WorldRank.Infrastructure.Persistence.Context;

// Used ONLY by the dotnet-ef tools (Add-Migration / Update-Database) to create the
// context at design time, since this class library has no composition root of its own.
public class WorldRankDbContextFactory : IDesignTimeDbContextFactory<WorldRankDbContext>
{
    public WorldRankDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<WorldRankDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=WorldRank;Integrated Security=true;TrustServerCertificate=true")
            .Options;

        return new WorldRankDbContext(options);
    }
}
