using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chess.Rules;
using Xunit;

public class PgnTests
{
    // Morphy's famous game from 1858, with what other programs add to a file.
    private const string Opera = @"[Event ""Paris""]
[Date ""1858.??.??""]
[White ""Paul Morphy""]
[Black ""Duke \""Karl\""""]
[Result ""1-0""]

1. e4 e5 2. Nf3 d6 3. d4 Bg4 {This is a weak move (already).} 4. dxe5 Bxf3
5.Qxf3 dxe5 6.Bc4 Nf6 7.Qb3! Qe7 8.Nc3 $1 (8.Qxb7 Qb4+ (8...Nbd7 9.O-O) 9.Qxb4) 8...c6
9. Bg5 b5?! ; 9...Na6 was better
10. Nxb5 cxb5 11. Bxb5+ Nbd7 12. 0-0-0 Rd8 13. Rxd7 Rxd7 14. Rd1 Qe6
15. Bxd7+ Nxd7 16. Qb8+!! Nxb8 17. Rd8# 1-0
";

    private static SavedGame One(string text) => Assert.Single(Pgn.Read(text));

    [Fact]
    public void Reads_a_game_with_comments_and_variations()
    {
        SavedGame saved = One(Opera);
        Game game = saved.Open();
        Assert.Equal("", saved.Problem);
        Assert.Equal("Paul Morphy - Duke \"Karl\", 1858, 1-0", saved.Title);
        Assert.Equal(33, game.Moves.Count);
        Assert.Equal("White won by checkmate", game.Describe());
        Assert.Equal("O-O-O", game.Notation[22]);
    }

    [Fact]
    public void Reads_several_games_also_without_results()
    {
        List<SavedGame> games = Pgn.Read(Opera + "\r\n[White \"A\"]\r\n1. e4\r\n[White \"B\"]\r\n\r\n1. d4 d5 1/2-1/2\r\n");
        Assert.Equal(new[] { 33, 1, 2 }, games.Select(g => g.Open().Moves.Count));
        Assert.Equal("A - Black", games[1].Title);
        Assert.Equal("Draw", games[2].Open().Describe());
    }

    [Fact]
    public void Reads_what_it_writes()
    {
        Game game = RulesTests.Played("e4 e5 Bc4 Nc6 Qh5 Nf6 Qxf7#");
        Assert.Equal(game.ToPgn(), One(game.ToPgn()).Open().ToPgn());

        var end = new Game(Position.FromFen("7k/P7/6K1/8/8/8/8/8 b - - 0 41"));
        RulesTests.Play(end, "Kg8", "a8=Q#");
        Assert.Equal(end.ToPgn(), One(end.ToPgn()).Open().ToPgn());
    }

    [Fact]
    public void Opens_the_example_games()
    {
        string folder = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(folder, "docs", "games"))) folder = Path.GetDirectoryName(folder);
        List<SavedGame> games = Pgn.Read(File.ReadAllText(Path.Combine(folder, "docs", "games", "classics.pgn")));
        Assert.Equal(2, games.Count);
        Assert.All(games, saved => Assert.Equal(Result.Checkmate, saved.Open().Result));
    }

    [Fact]
    public void Says_which_move_is_wrong_and_keeps_the_rest()
    {
        SavedGame saved = One("1. e4 e5 2. Ke3 Nc6");
        Assert.Equal(2, saved.Open().Moves.Count);
        Assert.Equal("Move 2 for White, Ke3, is not possible.", saved.Problem);

        saved = One("[FEN \"nonsense\"]\n1. e4");
        Assert.Empty(saved.Open().Moves);
        Assert.NotEqual("", saved.Problem);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n\n")]
    [InlineData("{only a comment")]
    public void Finds_no_game(string text)
    {
        Assert.Empty(Pgn.Read(text));
    }

    [Fact]
    public void A_saved_game_goes_on_after_a_repetition()
    {
        Game game = One("1. Nf3 Nf6 2. Ng1 Ng8 3. Nf3 Nf6 4. Ng1 Ng8 5. e4 *").Open();
        Assert.Equal(9, game.Moves.Count);
        Assert.False(game.IsOver);
        Assert.Equal(Result.Repetition, game.At(8).Result);
    }

    [Theory]
    [InlineData("4k3/8/8/8/8/8/4K3/6N1 w - - 0 1", "Ng1f3", "Nf3")]
    [InlineData("4k3/8/8/8/8/8/4K3/6N1 w - - 0 1", "Ngf3!?", "Nf3")]
    [InlineData("7k/P7/6K1/8/8/8/8/8 w - - 0 1", "a8Q", "a8=Q#")]
    [InlineData("4k3/8/8/8/8/2b5/1P6/4K3 w - - 0 1", "b2xc3", "bxc3")]
    public void Reads_longer_notation(string fen, string text, string expected)
    {
        Position position = Position.FromFen(fen);
        Assert.True(Notation.TryRead(position, text, out Move move));
        Assert.Equal(expected, Notation.Write(position, move));
    }

    [Theory]
    [InlineData("4k3/8/8/8/8/8/4K3/R6R w - - 0 1", "Rd1")] // two rooks can
    [InlineData("7k/P7/6K1/8/8/8/8/8 w - - 0 1", "a8")] // into what?
    [InlineData("7k/P7/6K1/8/8/8/8/8 w - - 0 1", "Ka8")]
    [InlineData("4k3/8/8/8/8/8/4K3/R6R w - - 0 1", "e2")]
    public void Refuses_what_is_unclear(string fen, string text)
    {
        Assert.False(Notation.TryRead(Position.FromFen(fen), text, out _));
    }

    [Fact]
    public void Plays_on_from_the_middle()
    {
        Game game = One(Opera).Open();
        Game middle = game.At(4);
        Assert.Equal(4, middle.Moves.Count);
        RulesTests.Play(middle, "h3");
        Assert.Equal(33, game.Moves.Count);
    }

    [Fact]
    public void A_review_finds_the_blunder()
    {
        Game game = One("1. e4 e5 2. Nf3 Nc6 3. Bc4 Nd4 4. Nc3 Qg5 5. O-O Qg4 6. Nxe5 Qxd1 7. Rxd1 *").Open();
        List<Opinion> opinions = Review.Of(game);
        Assert.Equal(game.Moves.Count, opinions.Count);
        Assert.Equal("", opinions[0].Mark);
        Assert.Contains(opinions, o => o.Mark != "" && o.Better != "");
    }

    [Fact]
    public void A_review_sees_mate()
    {
        List<Opinion> opinions = Review.Of(One("1. f3 e5 2. g4 Qh4#").Open());
        Assert.Equal("??", opinions[2].Mark);
        Assert.Equal("Black mates in 1", opinions[2].ShowScore());
        Assert.Equal("", opinions[3].Mark);
        Assert.Equal("checkmate", opinions[3].ShowScore());
    }
}
