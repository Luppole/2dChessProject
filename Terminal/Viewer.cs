using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Chess.Rules;

/// <summary>Opens a file with saved games and goes through them move by move.</summary>
internal static class Viewer
{
    private const string Help =
        "Enter shows the next move. Other commands: back, start, end, a move number, review, play, games, quit.";

    public static int Open(string path)
    {
        List<SavedGame> games;
        try
        {
            games = Pgn.Read(File.ReadAllText(path));
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not open {path}: {error.Message}");
            return 1;
        }
        if (games.Count == 0)
        {
            Console.Error.WriteLine($"There are no games in {path}.");
            return 1;
        }

        Console.OutputEncoding = Encoding.UTF8;
        while (true)
        {
            SavedGame chosen = games.Count == 1 ? games[0] : Choose(games);
            if (chosen == null || !Show(chosen) || games.Count == 1) return 0;
        }
    }

    private static SavedGame Choose(List<SavedGame> games)
    {
        const int page = 20;
        for (int first = 0; ;)
        {
            int end = Math.Min(first + page, games.Count);
            for (int i = first; i < end; i++) Console.WriteLine($"{i + 1,4}  {games[i].Title}");
            Console.Write(end < games.Count ? $"Number of a game from 1 to {games.Count}, or Enter for more> " : "Number of a game> ");
            string line = Console.ReadLine()?.Trim();
            if (line == null || line == "quit") return null;
            if (int.TryParse(line, out int number) && number >= 1 && number <= games.Count) return games[number - 1];
            first = end < games.Count ? end : 0;
        }
    }

    /// <summary>Returns false to leave the program, true to go back to the list of games.</summary>
    private static bool Show(SavedGame saved)
    {
        Game game = saved.Open();
        List<Opinion> opinions = null;
        int at = 0, count = game.Moves.Count;
        Console.WriteLine($"\n{saved.Title}");
        if (saved.Problem != "") Console.WriteLine($"{saved.Problem} The game stops before it.");
        Program.Draw(game.At(0));
        Console.WriteLine(Help);

        while (true)
        {
            Console.Write($"{at} of {count}> ");
            string line = Console.ReadLine()?.Trim().ToLowerInvariant();
            int before = at;
            switch (line)
            {
                case null:
                case "quit":
                    return false;
                case "games":
                    return true;
                case "":
                case "next":
                    at++;
                    break;
                case "back":
                    at--;
                    break;
                case "start":
                    at = 0;
                    break;
                case "end":
                    at = count;
                    break;
                case "review":
                    opinions ??= Look(game);
                    WriteMistakes(game, opinions);
                    continue;
                case "play":
                    Console.WriteLine("You have White, the computer plays Black.");
                    Program.Run(game.At(at), Level.Medium);
                    return true;
                default:
                    if (!int.TryParse(line, out int number))
                    {
                        Console.WriteLine(Help);
                        continue;
                    }
                    at = number * 2 - 1; // after White's move with that number
                    if (!game.PositionAt(0).WhiteToMove) at--;
                    break;
            }
            at = Math.Clamp(at, 0, count);
            if (at == before)
            {
                Console.WriteLine(at == count ? $"That was the last move. {game.Describe()}." : "This is the start.");
                continue;
            }
            Program.Draw(game.At(at));
            if (at > 0) Console.WriteLine(Describe(game, at - 1, opinions));
            if (at == count) Console.WriteLine($"{game.Describe()}.");
        }
    }

    private static List<Opinion> Look(Game game)
    {
        bool show = !Console.IsOutputRedirected;
        List<Opinion> found = Review.Of(game, part =>
        {
            if (show) Console.Write($"\rLooking at every move... {part:P0} ");
        });
        if (show) Console.WriteLine();
        return found;
    }

    private static void WriteMistakes(Game game, List<Opinion> opinions)
    {
        int found = 0;
        for (int i = 0; i < opinions.Count; i++)
        {
            if (opinions[i].Mark == "") continue;
            Console.WriteLine(Describe(game, i, opinions));
            found++;
        }
        Console.WriteLine(found == 0 ? "No mistakes found." : "?? is a blunder, ? a mistake, ?! a small one. + is good for White.");
    }

    private static string Describe(Game game, int move, List<Opinion> opinions)
    {
        Position before = game.PositionAt(move);
        string text = $"{before.MoveNumber}{(before.WhiteToMove ? "." : "...")} {game.Notation[move]}";
        if (opinions == null) return text;
        Opinion opinion = opinions[move];
        return $"{text}{opinion.Mark}  {opinion.ShowScore()}" + (opinion.Better == "" ? "" : $"  better: {opinion.Better}");
    }
}
