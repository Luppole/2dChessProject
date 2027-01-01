using System;
using System.Collections.Generic;
using System.Text;

namespace Chess.Rules
{
    /// <summary>
    /// The board and everything else that decides which moves are legal. A position never changes:
    /// playing a move gives a new one.
    /// </summary>
    public sealed class Position
    {
        public const char Empty = '.';
        public const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        private static readonly (int, int)[] Straight = { (1, 0), (-1, 0), (0, 1), (0, -1) };
        private static readonly (int, int)[] Diagonal = { (1, 1), (1, -1), (-1, 1), (-1, -1) };
        private static readonly (int, int)[] AllWays =
            { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };
        private static readonly (int, int)[] Jumps =
            { (1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2) };

        // Castling is lost as soon as anything leaves or reaches one of these squares.
        private static readonly Dictionary<int, string> CastlingSquares = new Dictionary<int, string>
        {
            { 0, "Q" }, { 7, "K" }, { 4, "KQ" }, { 56, "q" }, { 63, "k" }, { 60, "kq" }
        };

        private readonly char[] board;

        public bool WhiteToMove { get; }

        /// <summary>The castling moves still possible, such as "KQkq". Capitals are White's.</summary>
        public string Castling { get; }

        /// <summary>The square behind a pawn that just moved two squares, or -1.</summary>
        public int EnPassant { get; }

        /// <summary>Moves by either side since the last capture or pawn move.</summary>
        public int QuietMoves { get; }

        public int MoveNumber { get; }

        private Position(char[] board, bool whiteToMove, string castling, int enPassant, int quietMoves, int moveNumber)
        {
            this.board = board;
            WhiteToMove = whiteToMove;
            Castling = castling;
            EnPassant = enPassant;
            QuietMoves = quietMoves;
            MoveNumber = moveNumber;
        }

        public static Position Start => FromFen(StartFen);

        /// <summary>The piece on a square: capitals are White's, '.' is empty.</summary>
        public char this[int square] => board[square];

        public static bool IsWhite(char piece) => piece >= 'A' && piece <= 'Z';

        public bool InCheck => IsInCheck(WhiteToMove);

        public static Position FromFen(string fen)
        {
            string[] parts = (fen ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string[] rows = parts.Length == 0 ? parts : parts[0].Split('/');
            if (parts.Length < 4 || rows.Length != 8)
                throw new FormatException($"\"{fen}\" is not a FEN position.");

            var board = new char[64];
            for (int row = 0; row < 8; row++)
            {
                int file = 0;
                foreach (char c in rows[row])
                {
                    int count = c >= '1' && c <= '8' ? c - '0' : 1;
                    if (file + count > 8 || (count == 1 && c != '1' && "pnbrqkPNBRQK".IndexOf(c) < 0))
                        throw new FormatException($"\"{rows[row]}\" is not a row of a board.");
                    for (int i = 0; i < count; i++)
                        board[Square.At(file++, 7 - row)] = c >= '1' && c <= '8' ? Empty : c;
                }
                if (file != 8)
                    throw new FormatException($"\"{rows[row]}\" is not a row of a board.");
            }
            if (Array.FindAll(board, c => c == 'K').Length != 1 || Array.FindAll(board, c => c == 'k').Length != 1)
                throw new FormatException("Each side needs one king.");

            var castling = new StringBuilder();
            foreach (char side in "KQkq")
            {
                int king = char.IsUpper(side) ? 4 : 60;
                int rook = king + (char.ToLowerInvariant(side) == 'k' ? 3 : -4);
                if (parts[2].IndexOf(side) >= 0 && board[king] == (king == 4 ? 'K' : 'k') && board[rook] == (king == 4 ? 'R' : 'r'))
                    castling.Append(side);
            }
            int quiet = parts.Length > 4 ? int.Parse(parts[4]) : 0;
            int number = parts.Length > 5 ? int.Parse(parts[5]) : 1;
            int enPassant = parts[3] == "-" ? -1 : Square.Parse(parts[3]);
            return new Position(board, parts[1] == "w", castling.ToString(), enPassant, quiet, number);
        }

        public string ToFen()
        {
            return $"{Key()} {QuietMoves} {MoveNumber}";
        }

        /// <summary>The part of the FEN that is the same when a position comes back.</summary>
        public string Key()
        {
            var text = new StringBuilder(80);
            for (int rank = 7; rank >= 0; rank--)
            {
                int empty = 0;
                for (int file = 0; file < 8; file++)
                {
                    char piece = board[Square.At(file, rank)];
                    if (piece == Empty)
                    {
                        empty++;
                        continue;
                    }
                    if (empty > 0) text.Append(empty);
                    empty = 0;
                    text.Append(piece);
                }
                if (empty > 0) text.Append(empty);
                if (rank > 0) text.Append('/');
            }
            text.Append(WhiteToMove ? " w " : " b ").Append(Castling.Length == 0 ? "-" : Castling).Append(' ');
            return text.Append(EnPassant < 0 ? "-" : Square.Name(EnPassant)).ToString();
        }

        public List<Move> LegalMoves()
        {
            var moves = new List<Move>(48);
            foreach (Move move in CandidateMoves())
                if (!Play(move).IsInCheck(WhiteToMove))
                    moves.Add(move);
            return moves;
        }

        /// <summary>The position after a move. The move has to come from the list of moves.</summary>
        public Position Play(Move move)
        {
            var next = (char[])board.Clone();
            char piece = next[move.From];
            char kind = char.ToLowerInvariant(piece);
            bool capture = next[move.To] != Empty;
            int direction = WhiteToMove ? 8 : -8;
            int enPassant = -1;

            next[move.From] = Empty;
            next[move.To] = piece;
            if (kind == 'p')
            {
                if (move.To == EnPassant)
                    next[move.To - direction] = Empty;
                if (move.To - move.From == 2 * direction && PawnCanReach(next, move.From + direction))
                    enPassant = move.From + direction;
                if (move.Promotion != '\0')
                    next[move.To] = WhiteToMove ? char.ToUpperInvariant(move.Promotion) : move.Promotion;
            }
            else if (kind == 'k' && Math.Abs(move.To - move.From) == 2)
            {
                bool kingSide = move.To > move.From;
                next[move.From + (kingSide ? 1 : -1)] = next[move.From + (kingSide ? 3 : -4)];
                next[move.From + (kingSide ? 3 : -4)] = Empty;
            }

            string castling = Castling;
            if (castling.Length > 0)
                foreach (int square in new[] { move.From, move.To })
                    if (CastlingSquares.TryGetValue(square, out string lost))
                        foreach (char side in lost)
                            castling = castling.Replace(side.ToString(), "");

            return new Position(next, !WhiteToMove, castling, enPassant,
                capture || kind == 'p' ? 0 : QuietMoves + 1, MoveNumber + (WhiteToMove ? 0 : 1));
        }

        /// <summary>The same position with the other side to move. The computer uses it to skip a move.</summary>
        internal Position Pass() => new Position(board, !WhiteToMove, Castling, -1, QuietMoves + 1, MoveNumber);

        public bool IsCapture(Move move) =>
            board[move.To] != Empty || (move.To == EnPassant && char.ToLowerInvariant(board[move.From]) == 'p');

        public int KingSquare(bool white) => Array.IndexOf(board, white ? 'K' : 'k');

        public bool IsInCheck(bool white) => IsAttacked(KingSquare(white), !white);

        public bool IsAttacked(int square, bool byWhite)
        {
            int file = Square.File(square), rank = Square.Rank(square);
            int pawnRank = rank + (byWhite ? -1 : 1);
            return Holds(file - 1, pawnRank, byWhite ? 'P' : 'p')
                || Holds(file + 1, pawnRank, byWhite ? 'P' : 'p')
                || Reaches(Jumps, 1, byWhite ? "N" : "n")
                || Reaches(AllWays, 1, byWhite ? "K" : "k")
                || Reaches(Straight, 7, byWhite ? "RQ" : "rq")
                || Reaches(Diagonal, 7, byWhite ? "BQ" : "bq");

            bool Reaches((int, int)[] ways, int steps, string pieces)
            {
                foreach ((int x, int y) in ways)
                    for (int step = 1; step <= steps; step++)
                    {
                        int f = file + x * step, r = rank + y * step;
                        if (!OnBoard(f, r)) break;
                        char piece = board[Square.At(f, r)];
                        if (piece == Empty) continue;
                        if (pieces.IndexOf(piece) >= 0) return true;
                        break;
                    }
                return false;
            }
        }

        private static bool OnBoard(int file, int rank) => file >= 0 && file < 8 && rank >= 0 && rank < 8;

        private bool Holds(int file, int rank, char piece) => OnBoard(file, rank) && board[Square.At(file, rank)] == piece;

        // En passant only counts when a pawn stands next to the one that moved. Otherwise
        // the same position would look different and a draw by repetition would be missed.
        private bool PawnCanReach(char[] next, int square)
        {
            int rank = Square.Rank(square) + (WhiteToMove ? 1 : -1);
            foreach (int file in new[] { Square.File(square) - 1, Square.File(square) + 1 })
                if (OnBoard(file, rank) && next[Square.At(file, rank)] == (WhiteToMove ? 'p' : 'P'))
                    return true;
            return false;
        }

        // Every move the pieces can make, including ones that leave the king in check.
        private List<Move> CandidateMoves()
        {
            var moves = new List<Move>(64);
            for (int from = 0; from < 64; from++)
            {
                char piece = board[from];
                if (piece == Empty || IsWhite(piece) != WhiteToMove) continue;
                switch (char.ToLowerInvariant(piece))
                {
                    case 'p': AddPawnMoves(from, moves); break;
                    case 'n': AddMoves(from, Jumps, 1, moves); break;
                    case 'b': AddMoves(from, Diagonal, 7, moves); break;
                    case 'r': AddMoves(from, Straight, 7, moves); break;
                    case 'q': AddMoves(from, AllWays, 7, moves); break;
                    case 'k':
                        AddMoves(from, AllWays, 1, moves);
                        AddCastling(from, moves);
                        break;
                }
            }
            return moves;
        }

        private void AddMoves(int from, (int, int)[] ways, int steps, List<Move> moves)
        {
            int file = Square.File(from), rank = Square.Rank(from);
            foreach ((int x, int y) in ways)
                for (int step = 1; step <= steps && OnBoard(file + x * step, rank + y * step); step++)
                {
                    int to = Square.At(file + x * step, rank + y * step);
                    if (board[to] == Empty)
                    {
                        moves.Add(new Move(from, to));
                        continue;
                    }
                    if (IsWhite(board[to]) != WhiteToMove) moves.Add(new Move(from, to));
                    break;
                }
        }

        private void AddPawnMoves(int from, List<Move> moves)
        {
            int direction = WhiteToMove ? 1 : -1;
            int file = Square.File(from), rank = Square.Rank(from) + direction;
            if (!OnBoard(file, rank)) return;

            if (board[Square.At(file, rank)] == Empty)
            {
                AddPawnMove(from, Square.At(file, rank), moves);
                bool atHome = Square.Rank(from) == (WhiteToMove ? 1 : 6);
                if (atHome && board[Square.At(file, rank + direction)] == Empty)
                    moves.Add(new Move(from, Square.At(file, rank + direction)));
            }
            foreach (int side in new[] { file - 1, file + 1 })
            {
                if (!OnBoard(side, rank)) continue;
                int to = Square.At(side, rank);
                if (to == EnPassant || (board[to] != Empty && IsWhite(board[to]) != WhiteToMove))
                    AddPawnMove(from, to, moves);
            }
        }

        private static void AddPawnMove(int from, int to, List<Move> moves)
        {
            int rank = Square.Rank(to);
            if (rank != 0 && rank != 7)
            {
                moves.Add(new Move(from, to));
                return;
            }
            foreach (char piece in "qrbn")
                moves.Add(new Move(from, to, piece));
        }

        private void AddCastling(int king, List<Move> moves)
        {
            bool kingSide = Castling.IndexOf(WhiteToMove ? 'K' : 'k') >= 0;
            bool queenSide = Castling.IndexOf(WhiteToMove ? 'Q' : 'q') >= 0;
            if ((!kingSide && !queenSide) || IsAttacked(king, !WhiteToMove)) return;

            if (kingSide && board[king + 1] == Empty && board[king + 2] == Empty && !IsAttacked(king + 1, !WhiteToMove))
                moves.Add(new Move(king, king + 2));
            if (queenSide && board[king - 1] == Empty && board[king - 2] == Empty && board[king - 3] == Empty
                && !IsAttacked(king - 1, !WhiteToMove))
                moves.Add(new Move(king, king - 2));
        }
    }
}
