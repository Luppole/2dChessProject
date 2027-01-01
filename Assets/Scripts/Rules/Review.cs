using System;
using System.Collections.Generic;
using System.Threading;

namespace Chess.Rules
{
    /// <summary>What the computer thinks of one move that was played.</summary>
    public sealed class Opinion
    {
        /// <summary>"??" for a blunder, "?" for a mistake, "?!" for a small one, otherwise empty.</summary>
        public string Mark { get; internal set; } = "";

        /// <summary>The move it would have played, in notation. Empty when the played move is as good.</summary>
        public string Better { get; internal set; } = "";

        /// <summary>How far White is ahead after the move, in hundredths of a pawn.</summary>
        public int Score { get; internal set; }

        /// <summary>The score for people, such as "+1.3" or "White mates in 2".</summary>
        public string ShowScore()
        {
            if (Math.Abs(Score) < Computer.Mate - 1000)
                return (Score / 100.0).ToString("+0.0;-0.0;0.0", System.Globalization.CultureInfo.InvariantCulture);
            int moves = (Computer.Mate - Math.Abs(Score) + 1) / 2;
            string side = Score > 0 ? "White" : "Black";
            return moves == 0 ? "checkmate" : $"{side} mates in {moves}";
        }
    }

    /// <summary>Goes through a game and finds the moves that gave something away.</summary>
    public static class Review
    {
        private const int Depth = 4;
        private const int Milliseconds = 1000;

        /// <summary>One opinion for every move. `progress` gets a number from 0 to 1.</summary>
        public static List<Opinion> Of(Game game, Action<double> progress = null, CancellationToken cancel = default)
        {
            var computer = new Computer(Level.Hard, 1);
            var opinions = new List<Opinion>();
            int count = game.Moves.Count;
            (Move Move, int Score) before = Look(computer, game.PositionAt(0), cancel);
            for (int i = 0; i < count; i++)
            {
                cancel.ThrowIfCancellationRequested();
                Position position = game.PositionAt(i);
                (Move Move, int Score) after = Look(computer, game.PositionAt(i + 1), cancel);
                int played = -after.Score;
                var opinion = new Opinion { Score = position.WhiteToMove ? played : -played };
                if (!before.Move.Equals(game.Moves[i]))
                {
                    opinion.Mark = MarkOf(Chance(before.Score) - Chance(played));
                    if (opinion.Mark != "") opinion.Better = Notation.Write(position, before.Move);
                }
                opinions.Add(opinion);
                before = after;
                progress?.Invoke((i + 1.0) / count);
            }
            return opinions;
        }

        private static (Move, int) Look(Computer computer, Position position, CancellationToken cancel)
        {
            if (position.LegalMoves().Count > 0) return computer.Best(position, Depth, Milliseconds, cancel);
            return (default, position.InCheck ? -Computer.Mate : 0);
        }

        // A lost pawn matters in an even game and hardly at all when a queen ahead, so moves are
        // compared by the chance to win. The curve and the limits are the ones Lichess uses.
        private static double Chance(int score) => 100 / (1 + Math.Exp(-0.00368208 * score));

        private static string MarkOf(double lost) => lost >= 30 ? "??" : lost >= 20 ? "?" : lost >= 10 ? "?!" : "";
    }
}
