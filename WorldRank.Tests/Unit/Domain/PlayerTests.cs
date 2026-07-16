using FluentAssertions;
using WorldRank.Domain.Entities;

namespace WorldRank.Tests.Unit.Domain;

public class PlayerTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithEmptyName_Throws(string name)
    {
        var act = () => new Player(1, name);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AddScore_AccumulatesPoints()
    {
        var player = new Player(1, "Alice");

        player.AddScore(30);
        player.AddScore(20);

        player.Score.Should().Be(50);
    }

    [Fact]
    public void AddScore_Negative_Throws()
    {
        var player = new Player(1, "Alice");

        var act = () => player.AddScore(-1);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
