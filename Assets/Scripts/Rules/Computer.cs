using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace Chess.Rules
{
    public enum Level
    {
        Easy,
        Medium,
        Hard
    }

    /// <summary>
    /// The computer opponent. It looks a few moves ahead, a little deeper each time, and
    /// stops at the time limit of its level.
    /// </summary>
    public sealed class Computer
    {
        /// <summary>The score of a mate on the board. One in a few moves scores a little less.</summary>
        internal const int Mate = 100000;

        private const int Infinite = 1000000;

        private static readonly Dictionary<char, int> Value = new Dictionary<char, int>
        {
            { 'p', 100 }, { 'n', 320 }, { 'b', 330 }, { 'r', 500 }, { 'q', 900 }, { 'k', 0 }
        };

        private readonly Level level;
        private readonly Random random;
        private readonly Dictionary<string, Move> best = new Dictionary<string, Move>();
        private readonly Stopwatch watch = new Stopwatch();
        private CancellationToken cancel;
        private HashSet<string> seen;
        private int limit;
        private int looked;

        public Computer(Level level, int? seed = null)
        {
            this.level = level;
            random = seed == null ? new Random() : new Random(seed.Value);
        }

        /// <summary>The move the computer wants to play. Call it only while the game is going.</summary>
        public Move Choose(Game game, CancellationToken cancel = default)
        {
            Position position = game.Position;
            List<Move> moves = position.LegalMoves();
            if (moves.Count == 0) throw new InvalidOperationException("The game is over.");

            if (moves.Count == 1) return moves[0];

            seen = game.EarlierPositions();
            int time = level == Level.Easy ? 300 : level == Level.Medium ? 1000 : 3000;
            int depth = level == Level.Easy ? 1 : level == Level.Medium ? 3 : 20;
            Shuffle(moves);

            // An easy opponent overlooks something in one of four moves.
            if (level == Level.Easy && random.Next(4) == 0) return moves[0];

            return Look(position, moves, depth, time, cancel).Move;
        }

        /// <summary>The best move and its score for the side to move, in hundredths of a pawn.</summary>
        public (Move Move, int Score) Best(Position position, int depth, int milliseconds, CancellationToken cancel = default)
        {
            seen = new HashSet<string>();
            return Look(position, position.LegalMoves(), depth, milliseconds, cancel);
        }

        private (Move Move, int Score) Look(Position position, List<Move> moves, int depth, int milliseconds, CancellationToken cancel)
        {
            this.cancel = cancel;
            limit = milliseconds;
            best.Clear();
            looked = 0;
            watch.Restart();
            int score = Evaluate(position);
            var scores = new Dictionary<Move, int>();
            try
            {
                for (int i = 1; i <= depth; i++)
                {
                    int alpha = -Infinite;
                    var round = new Dictionary<Move, int>();
                    foreach (Move move in moves)
                    {
                        int found = -Search(position.Play(move), i - 1, -Infinite, -alpha, 1, true);
                        round[move] = found;
                        alpha = Math.Max(alpha, found);
                    }
                    scores = round;
                    // The best move first makes the next, deeper round much faster.
                    Move first = moves[0];
                    foreach (Move move in moves)
                        if (scores[move] > scores[first]) first = move;
                    moves.Remove(first);
                    moves.Insert(0, first);
                    score = alpha;
                    if (alpha > Mate - 100) break;
                }
            }
            catch (OutOfTime)
            {
                // The last complete round counts.
            }
            return (moves[0], score);
        }

        private int Search(Position position, int depth, int alpha, int beta, int ply, bool maySkip)
        {
            CheckTime();
            string key = position.Key();
            if (position.QuietMoves >= 100 || seen.Contains(key)) return 0;
            bool check = position.InCheck;
            if (check) depth++;
            if (depth <= 0) return Captures(position, alpha, beta);

            // If passing is already good enough, a real move is too.
            if (maySkip && !check && depth >= 3 && beta < Mate - 100 && HasPieces(position)
                && -Search(position.Pass(), depth - 3, -beta, -beta + 1, ply + 1, false) >= beta)
                return beta;

            List<Move> moves = position.LegalMoves();
            if (moves.Count == 0) return check ? ply - Mate : 0;
            best.TryGetValue(key, out Move remembered);
            Order(position, moves, remembered);

            foreach (Move move in moves)
            {
                int score = -Search(position.Play(move), depth - 1, -beta, -alpha, ply + 1, true);
                if (score <= alpha) continue;
                alpha = score;
                best[key] = move;
                if (alpha >= beta) break;
            }
            return alpha;
        }

        // Plays captures to the end, so the search never stops in the middle of an exchange.
        private int Captures(Position position, int alpha, int beta)
        {
            CheckTime();
            int standing = Evaluate(position);
            if (standing >= beta) return standing;
            alpha = Math.Max(alpha, standing);

            List<Move> moves = position.LegalMoves().FindAll(m => position.IsCapture(m) || m.Promotion == 'q');
            Order(position, moves, default);
            foreach (Move move in moves)
            {
                int score = -Captures(position.Play(move), -beta, -alpha);
                if (score >= beta) return score;
                alpha = Math.Max(alpha, score);
            }
            return alpha;
        }

        /// <summary>How good a position is for the side to move, in hundredths of a pawn.</summary>
        public static int Evaluate(Position position)
        {
            int score = 0, pieces = 0;
            for (int square = 0; square < 64; square++)
                if ("qrbnQRBN".IndexOf(position[square]) >= 0)
                    pieces += Value[char.ToLowerInvariant(position[square])];
            bool endgame = pieces < 2600;

            for (int square = 0; square < 64; square++)
            {
                char piece = position[square];
                if (piece == Position.Empty) continue;
                bool white = Position.IsWhite(piece);
                char kind = char.ToLowerInvariant(piece);
                int points = Value[kind] + Place(kind, square, white, endgame);
                score += white ? points : -points;
            }
            return position.WhiteToMove ? score : -score;
        }

        // Small rewards for good squares: pieces in the center, pawns that advance, a safe king.
        private static int Place(char kind, int square, bool white, bool endgame)
        {
            int file = Square.File(square);
            int rank = white ? Square.Rank(square) : 7 - Square.Rank(square);
            int center = Math.Min(Math.Min(file, 7 - file), Math.Min(rank, 7 - rank));
            switch (kind)
            {
                case 'p':
                    bool middle = file == 3 || file == 4;
                    return endgame ? rank * rank * 3 : rank * 3 + (middle ? rank * 8 - 8 : 0);
                case 'n': return center * 12 - 20 - (rank == 0 ? 10 : 0);
                case 'b': return center * 6 - (rank == 0 ? 12 : 0);
                case 'r': return rank == 6 ? 20 : file == 3 || file == 4 ? 6 : 0;
                case 'q': return endgame ? center * 4 : 0;
                default:
                    if (endgame) return center * 10;
                    return rank > 0 ? -25 * rank : file == 6 || file == 2 || file == 1 ? 30 : 0;
            }
        }

        private static bool HasPieces(Position position)
        {
            string own = position.WhiteToMove ? "QRBN" : "qrbn";
            for (int square = 0; square < 64; square++)
                if (own.IndexOf(position[square]) >= 0) return true;
            return false;
        }

        // Good captures with cheap pieces come first, because they cut the search short.
        private static void Order(Position position, List<Move> moves, Move first)
        {
            var keys = new Dictionary<Move, int>(moves.Count);
            foreach (Move move in moves)
            {
                int key = move.Promotion == 'q' ? 800 : 0;
                if (position.IsCapture(move))
                {
                    char taken = position[move.To];
                    key += 1000 + Value[taken == Position.Empty ? 'p' : char.ToLowerInvariant(taken)]
                        - Value[char.ToLowerInvariant(position[move.From])] / 10;
                }
                keys[move] = move.Equals(first) ? int.MaxValue : key;
            }
            moves.Sort((a, b) => keys[b].CompareTo(keys[a]));
        }

        private void Shuffle(List<Move> moves)
        {
            for (int i = moves.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (moves[i], moves[j]) = (moves[j], moves[i]);
            }
        }

        private void CheckTime()
        {
            if ((++looked & 255) != 0) return;
            cancel.ThrowIfCancellationRequested();
            if (watch.ElapsedMilliseconds > limit) throw new OutOfTime();
        }

        private sealed class OutOfTime : Exception
        {
        }
    }
}
