using System;
using System.Threading;
using Chess.Rules;
using Xunit;

public class ComputerTests
{
    [Theory]
    [InlineData("6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1", "Ra8#")]
    [InlineData("r1bqkb1r/pppp1ppp/2n2n2/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR w KQkq - 4 4", "Qxf7#")]
    [InlineData("4k3/8/8/3q4/8/2N5/8/4K3 w - - 0 1", "Nxd5")]
    public void Finds_the_best_move(string fen, string expected)
    {
        foreach (Level level in new[] { Level.Medium, Level.Hard })
        {
            var game = new Game(Position.FromFen(fen));
            Assert.Equal(expected, Notation.Write(game.Position, new Computer(level, 1).Choose(game)));
        }
    }

    [Fact]
    public void Finds_a_mate_in_two()
    {
        var game = new Game(Position.FromFen("7k/8/8/8/8/8/R7/1R4K1 w - - 0 1"));
        var computer = new Computer(Level.Hard, 1);
        game.Play(computer.Choose(game));
        game.Play(game.LegalMoves()[0]);
        game.Play(computer.Choose(game));
        Assert.Equal(Result.Checkmate, game.Result);
    }

    [Fact]
    public void Does_not_repeat_a_won_game_into_a_draw()
    {
        var game = new Game(Position.FromFen("6k1/8/8/8/8/8/3Q4/3K4 w - - 0 1"));
        var computer = new Computer(Level.Medium, 3);
        while (!game.IsOver && game.Moves.Count < 100)
            game.Play(computer.Choose(game));
        Assert.Equal(Result.Checkmate, game.Result);
    }

    [Fact]
    public void Medium_beats_easy()
    {
        var game = new Game();
        var medium = new Computer(Level.Medium, 5);
        var easy = new Computer(Level.Easy, 5);
        while (!game.IsOver && game.Moves.Count < 200)
            Assert.True(game.Play((game.Position.WhiteToMove ? easy : medium).Choose(game)));
        Assert.Equal("Black won by checkmate", game.Describe());
    }

    [Fact]
    public void Stops_when_asked()
    {
        var stop = new CancellationTokenSource(50);
        Assert.ThrowsAny<OperationCanceledException>(() => new Computer(Level.Hard).Choose(new Game(), stop.Token));
    }
}
