using System;
using System.Linq;
using Chess.Rules;
using Xunit;

public class RulesTests
{
    // The number of ways to play a few moves is known for these positions. One wrong rule changes it.
    [Theory]
    [InlineData(Position.StartFen, 4, 197281)]
    [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3, 97862)]
    [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4, 43238)]
    [InlineData("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3, 9467)]
    [InlineData("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 3, 62379)]
    public void Counts_all_moves(string fen, int depth, int expected)
    {
        Assert.Equal(expected, Count(Position.FromFen(fen), depth));
    }

    private static int Count(Position position, int depth) =>
        depth == 0 ? 1 : position.LegalMoves().Sum(move => Count(position.Play(move), depth - 1));

    [Fact]
    public void Writes_back_the_same_fen()
    {
        const string fen = "r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 3 12";
        Assert.Equal(fen, Position.FromFen(fen).ToFen());
    }

    [Theory]
    [InlineData("")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP w KQkq - 0 1")]
    [InlineData("rnbqkbnr/pppppppp/9/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1")]
    [InlineData("rnbq1bnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1")]
    public void Refuses_a_broken_fen(string fen)
    {
        Assert.Throws<FormatException>(() => Position.FromFen(fen));
    }

    [Fact]
    public void Takes_en_passant_only_right_away()
    {
        Game game = Played("e4 a6 e5 d5");
        Assert.True(Notation.TryRead(game.Position, "exd6", out Move take));
        Assert.Equal('p', game.Position[Square.Parse("d5")]);
        Assert.Equal(Position.Empty, game.Position.Play(take)[Square.Parse("d5")]);

        game = Played("e4 a6 e5 d5 a3 a5");
        Assert.False(Notation.TryRead(game.Position, "exd6", out _));
    }

    [Fact]
    public void Does_not_castle_through_check()
    {
        Position position = Position.FromFen("4k3/8/8/8/8/5r2/8/R3K2R w KQ - 0 1");
        string[] moves = position.LegalMoves().Select(m => Notation.Write(position, m)).ToArray();
        Assert.Contains("O-O-O", moves);
        Assert.DoesNotContain("O-O", moves);
    }

    [Theory]
    [InlineData("4k3/8/8/8/8/8/4K3/R6R w - - 0 1", "a1d1", "Rad1")]
    [InlineData("4k3/8/8/R7/8/8/4K3/R7 w - - 0 1", "a1a3", "R1a3")]
    [InlineData("1k6/8/8/8/4Q2Q/8/K7/7Q w - - 0 1", "h4e1", "Qh4e1")]
    [InlineData("7k/P7/6K1/8/8/8/8/8 w - - 0 1", "a7a8q", "a8=Q#")]
    [InlineData("7k/P7/6K1/8/8/8/8/8 w - - 0 1", "a7a8n", "a8=N")]
    public void Writes_algebraic_notation(string fen, string move, string expected)
    {
        Position position = Position.FromFen(fen);
        Assert.True(Notation.TryRead(position, move, out Move found));
        Assert.Equal(expected, Notation.Write(position, found));
        Assert.True(Notation.TryRead(position, expected, out Move again));
        Assert.Equal(found, again);
    }

    [Fact]
    public void Ends_with_checkmate()
    {
        Game game = Played("f3 e5 g4 Qh4#");
        Assert.Equal(Result.Checkmate, game.Result);
        Assert.False(game.WhiteWon);
        Assert.Empty(game.LegalMoves());
        Assert.Equal("Black won by checkmate", game.Describe());
    }

    [Fact]
    public void Ends_with_stalemate()
    {
        var game = new Game(Position.FromFen("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1"));
        Assert.Equal(Result.Stalemate, game.Result);
        Assert.Null(game.WhiteWon);
    }

    [Fact]
    public void Ends_when_a_position_comes_back_a_third_time()
    {
        Game game = Played("Nf3 Nf6 Ng1 Ng8 Nf3 Nf6 Ng1");
        Assert.False(game.IsOver);
        Play(game, "Ng8");
        Assert.Equal(Result.Repetition, game.Result);
    }

    [Fact]
    public void Ends_after_fifty_quiet_moves()
    {
        var game = new Game(Position.FromFen("4k3/8/8/8/8/8/8/R3K3 w - - 99 80"));
        Play(game, "Ra2");
        Assert.Equal(Result.FiftyMoves, game.Result);
    }

    [Theory]
    [InlineData("4k3/8/8/8/8/8/8/4K3 w - - 0 1", true)]
    [InlineData("4k3/8/8/8/8/8/8/2B1K3 w - - 0 1", true)]
    [InlineData("4k3/8/8/8/8/8/P7/4K3 w - - 0 1", false)]
    [InlineData("4k1n1/8/8/8/8/8/8/2B1K3 w - - 0 1", false)]
    public void Ends_without_enough_pieces(string fen, bool over)
    {
        Assert.Equal(over, new Game(Position.FromFen(fen)).Result == Result.NotEnoughPieces);
    }

    [Fact]
    public void Time_runs_out()
    {
        var game = new Game(Position.FromFen("4k3/8/8/8/8/8/8/R3K3 w - - 0 1"));
        game.RunOutOfTime(white: true);
        Assert.Equal(Result.TimeOut, game.Result);
        Assert.Null(game.WhiteWon);

        game = Played("e4");
        game.RunOutOfTime(white: false);
        Assert.True(game.WhiteWon);
    }

    [Fact]
    public void Undo_goes_back_to_the_start()
    {
        Game game = Played("e4 d5 exd5 Qxd5");
        Assert.Equal(new[] { 'p' }, game.Captured(white: false));
        Assert.Equal(new[] { 'P' }, game.Captured(white: true));
        game.Undo();
        Assert.Equal(1, game.Lead());
        Assert.Empty(game.Captured(white: true));
        while (game.Undo()) { }
        Assert.Equal(Position.StartFen, game.Position.ToFen());
        Assert.Empty(game.Notation);
    }

    [Fact]
    public void Writes_pgn()
    {
        string pgn = Played("e4 e5 Bc4 Nc6 Qh5 Nf6 Qxf7#").ToPgn("Ann", "Ben", new DateTime(2023, 7, 21));
        Assert.Contains("[Date \"2023.07.21\"]", pgn);
        Assert.EndsWith("\n\n1. e4 e5 2. Bc4 Nc6 3. Qh5 Nf6 4. Qxf7# 1-0\n", pgn);
    }

    [Fact]
    public void Clock_counts_down_and_adds_the_bonus()
    {
        var clock = new Clock(60, 2);
        Assert.False(clock.Run(true, 15));
        clock.Moved(true);
        Assert.Equal("0:47", clock.Show(true));
        Assert.Equal("1:00", clock.Show(false));
        clock.Run(false, 52.75);
        Assert.Equal("7.2", clock.Show(false));
        Assert.True(clock.Run(false, 20));
        Assert.Equal("0.0", clock.Show(false));
        Assert.False(new Clock(0).Run(true, 1000));
    }

    internal static Game Played(string moves)
    {
        var game = new Game();
        Play(game, moves.Split(' '));
        return game;
    }

    internal static void Play(Game game, params string[] moves)
    {
        foreach (string text in moves)
        {
            Assert.True(Notation.TryRead(game.Position, text, out Move move), text);
            Assert.True(game.Play(move));
        }
    }
}
