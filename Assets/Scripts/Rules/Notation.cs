using System;
using System.Collections.Generic;
using System.Text;

namespace Chess.Rules
{
    /// <summary>Algebraic notation, such as Nf3, exd5, O-O and e8=Q#.</summary>
    public static class Notation
    {
        public static string Write(Position position, Move move)
        {
            char kind = char.ToUpperInvariant(position[move.From]);
            var text = new StringBuilder();
            if (kind == 'K' && Math.Abs(move.To - move.From) == 2)
            {
                text.Append(move.To > move.From ? "O-O" : "O-O-O");
            }
            else
            {
                bool capture = position.IsCapture(move);
                if (kind != 'P')
                    text.Append(kind).Append(WhichOne(position, move));
                else if (capture)
                    text.Append(Square.Name(move.From)[0]);
                if (capture) text.Append('x');
                text.Append(Square.Name(move.To));
                if (move.Promotion != '\0')
                    text.Append('=').Append(char.ToUpperInvariant(move.Promotion));
            }

            Position after = position.Play(move);
            if (after.InCheck)
                text.Append(after.LegalMoves().Count == 0 ? '#' : '+');
            return text.ToString();
        }

        /// <summary>Reads notation like "Nf3" or squares like "g1f3". Returns false when no legal move fits.</summary>
        public static bool TryRead(Position position, string text, out Move found)
        {
            string wanted = Simplify(text);
            foreach (Move move in position.LegalMoves())
                if (Simplify(Write(position, move)) == wanted || move.ToString() == wanted.ToLowerInvariant())
                {
                    found = move;
                    return true;
                }
            found = default;
            return false;
        }

        private static string Simplify(string text) =>
            (text ?? "").Trim().TrimEnd('+', '#', '!', '?').Replace("=", "").Replace("x", "").Replace('0', 'O');

        // When two pieces of a kind can reach the square, the file, the rank or both tell them apart.
        private static string WhichOne(Position position, Move move)
        {
            var others = new List<int>();
            foreach (Move other in position.LegalMoves())
                if (other.To == move.To && other.From != move.From && position[other.From] == position[move.From])
                    others.Add(other.From);
            if (others.Count == 0) return "";

            string name = Square.Name(move.From);
            if (!others.Exists(square => Square.File(square) == Square.File(move.From))) return name.Substring(0, 1);
            if (!others.Exists(square => Square.Rank(square) == Square.Rank(move.From))) return name.Substring(1);
            return name;
        }
    }
}
