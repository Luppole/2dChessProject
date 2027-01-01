using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Chess.Rules;

// The same rules and computer as the Unity game, in a terminal.
internal static class Program
{
    private static int Main(string[] args)
    {
        Level? level = Level.Medium;
        Position start = Position.Start;
        if (args.Length == 2 && args[0] == "open") return Viewer.Open(args[1]);
        foreach (string arg in args)
        {
            if (arg == "two") level = null;
            else if (Enum.TryParse(arg, true, out Level chosen) && !char.IsDigit(arg[0])) level = chosen;
            else if (!TryFen(arg, out start))
            {
                Console.Error.WriteLine("Usage: chess [two|easy|medium|hard] [\"FEN position\"]\n       chess open games.pgn");
                return 2;
            }
        }

        Console.OutputEncoding = Encoding.UTF8;
        Run(new Game(start), level);
        return 0;
    }

    internal static void Run(Game game, Level? level)
    {
        Draw(game);
        Console.WriteLine("Type a move like e4, Nf3 or e2e4. Other commands: undo, moves, pgn, quit.");

        while (!game.IsOver)
        {
            if (level != null && !game.Position.WhiteToMove)
            {
                game.Play(new Computer(level.Value).Choose(game));
                Draw(game);
                continue;
            }
            Console.Write(game.Position.WhiteToMove ? "White> " : "Black> ");
            string line = Console.ReadLine()?.Trim();
            switch (line)
            {
                case null:
                case "quit":
                    return;
                case "":
                    break;
                case "undo":
                    game.Undo();
                    if (level != null && !game.Position.WhiteToMove) game.Undo();
                    Draw(game);
                    break;
                case "moves":
                    Console.WriteLine(string.Join(" ", game.LegalMoves().Select(m => Notation.Write(game.Position, m))));
                    break;
                case "pgn":
                    Console.Write(game.ToPgn(date: DateTime.Today));
                    break;
                default:
                    if (Notation.TryRead(game.Position, line, out Move move))
                    {
                        game.Play(move);
                        Draw(game);
                    }
                    else
                    {
                        Console.WriteLine($"{line} is not possible here. Type moves to see what is.");
                    }
                    break;
            }
        }
        Console.WriteLine(game.Describe());
    }

    private static bool TryFen(string text, out Position position)
    {
        try
        {
            position = Position.FromFen(text);
            return true;
        }
        catch (FormatException)
        {
            position = Position.Start;
            return false;
        }
    }

    internal static void Draw(Game game)
    {
        bool color = !Console.IsOutputRedirected || Environment.GetEnvironmentVariable("FORCE_COLOR") != null;
        IReadOnlyList<Move> moves = game.Moves;
        var text = new StringBuilder("\n");
        for (int rank = 7; rank >= 0; rank--)
        {
            text.Append($" {rank + 1} ");
            for (int file = 0; file < 8; file++)
            {
                int square = Square.At(file, rank);
                char piece = game.Position[square];
                if (!color)
                {
                    text.Append(' ').Append(piece);
                    continue;
                }
                bool last = moves.Count > 0 && (moves[^1].From == square || moves[^1].To == square);
                string back = last ? "178;160;60" : (file + rank) % 2 == 0 ? "181;136;99" : "226;205;170";
                string front = Position.IsWhite(piece) ? "255;255;255" : "0;0;0";
                char symbol = piece == Position.Empty ? ' ' : "♟♞♝♜♛♚"["pnbrqk".IndexOf(char.ToLowerInvariant(piece))];
                text.Append($"\x1b[48;2;{back}m\x1b[38;2;{front}m {symbol} \x1b[0m");
            }
            if (rank == 7 && game.Notation.Count > 0) text.Append("   ").Append(game.Notation[^1]);
            text.Append('\n');
        }
        text.Append(color ? "    a  b  c  d  e  f  g  h\n" : "    a b c d e f g h\n");
        Console.WriteLine(text);
    }
}
