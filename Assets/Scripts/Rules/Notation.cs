using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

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

        // The piece, where it comes from, where it goes, and what a pawn becomes: N g 1 x f3, or e7 e8 =Q.
        private static readonly Regex Shape = new Regex("^([KQRBNP]?)([a-h]?)([1-8]?)[x:-]?([a-h][1-8])(?:=?\\(?([QRBNqrbn])\\)?)?$");

        /// <summary>
        /// Reads notation like "Nf3" or squares like "g1f3". It may say more than it has to, like "Ng1f3".
        /// Returns false when no legal move fits, or more than one.
        /// </summary>
        public static bool TryRead(Position position, string text, out Move found)
        {
            found = default;
            string wanted = (text ?? "").Trim().TrimEnd('+', '#', '!', '?');
            string castle = wanted.Replace('0', 'O').ToUpperInvariant();
            bool castling = castle == "O-O" || castle == "O-O-O";
            Match parts = Shape.Match(wanted);
            if (!castling && !parts.Success) return false;

            int fits = 0;
            foreach (Move move in position.LegalMoves())
            {
                char kind = char.ToUpperInvariant(position[move.From]);
                if (castling ? kind != 'K' || Math.Abs(move.To - move.From) != 2 || (move.To > move.From) != (castle == "O-O")
                    : !Fits(move, kind, parts.Groups)) continue;
                found = move;
                fits++;
            }
            return fits == 1;
        }

        private static bool Fits(Move move, char kind, GroupCollection parts)
        {
            string piece = parts[1].Value, file = parts[2].Value, rank = parts[3].Value, become = parts[5].Value;
            string from = Square.Name(move.From);
            // Two whole squares say enough without the piece: g1f3.
            bool named = piece == "" ? kind == 'P' || (file != "" && rank != "") : piece[0] == kind;
            return named && (file == "" || file[0] == from[0]) && (rank == "" || rank[0] == from[1])
                && parts[4].Value == Square.Name(move.To)
                && (become == "" ? move.Promotion == '\0' : char.ToLowerInvariant(become[0]) == move.Promotion);
        }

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
