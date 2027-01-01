using System;

namespace Chess.Rules
{
    /// <summary>A move between two squares. Squares count from 0 (a1) to 63 (h8), row by row.</summary>
    public readonly struct Move : IEquatable<Move>
    {
        public readonly int From;
        public readonly int To;

        /// <summary>'q', 'r', 'b' or 'n' when a pawn promotes, otherwise '\0'.</summary>
        public readonly char Promotion;

        public Move(int from, int to, char promotion = '\0')
        {
            From = from;
            To = to;
            Promotion = promotion;
        }

        public bool Equals(Move other) =>
            From == other.From && To == other.To && Promotion == other.Promotion;

        public override bool Equals(object obj) => obj is Move other && Equals(other);

        public override int GetHashCode() => From | To << 6 | Promotion << 12;

        /// <summary>For example "e2e4" or "a7a8q".</summary>
        public override string ToString() =>
            Square.Name(From) + Square.Name(To) + (Promotion == '\0' ? "" : Promotion.ToString());
    }

    public static class Square
    {
        public static int At(int file, int rank) => rank * 8 + file;

        public static int File(int square) => square & 7;

        public static int Rank(int square) => square >> 3;

        public static string Name(int square) =>
            ((char)('a' + File(square))).ToString() + (char)('1' + Rank(square));

        public static int Parse(string name)
        {
            if (name == null || name.Length != 2 || name[0] < 'a' || name[0] > 'h' || name[1] < '1' || name[1] > '8')
                throw new FormatException($"\"{name}\" is not a square.");
            return At(name[0] - 'a', name[1] - '1');
        }
    }
}
