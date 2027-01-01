using System;
using System.Collections.Generic;
using System.Text;

namespace Chess.Rules
{
    public enum Result
    {
        Playing,
        Checkmate,
        Stalemate,
        Repetition,
        FiftyMoves,
        NotEnoughPieces,
        TimeOut,
        Resigned,

        /// <summary>The file of a saved game says who won, but not why.</summary>
        Decided
    }

    /// <summary>One game from the first move to the result.</summary>
    public sealed class Game
    {
        private readonly List<Position> positions = new List<Position>();
        private readonly List<Move> moves = new List<Move>();
        private readonly List<string> notation = new List<string>();

        private readonly bool drawsEnd;

        /// <summary>
        /// With drawsEnd false the game goes on after a repetition or 50 quiet moves. Players have to
        /// claim those draws, so saved games sometimes do.
        /// </summary>
        public Game(Position start = null, bool drawsEnd = true)
        {
            this.drawsEnd = drawsEnd;
            positions.Add(start ?? Position.Start);
            Judge();
        }

        /// <summary>A copy that the computer can read while this game goes on.</summary>
        public Game Copy()
        {
            Game copy = Until(moves.Count, drawsEnd);
            copy.Result = Result;
            copy.WhiteWon = WhiteWon;
            return copy;
        }

        /// <summary>The game as it was after this many moves. It can be played on from there.</summary>
        public Game At(int count, bool drawsEnd = true)
        {
            if (count < 0 || count > moves.Count) throw new ArgumentOutOfRangeException(nameof(count));
            return Until(count, drawsEnd);
        }

        /// <summary>The position after this many moves.</summary>
        public Position PositionAt(int count) => positions[count];

        private Game Until(int count, bool drawsEnd)
        {
            var copy = new Game(positions[0], drawsEnd);
            copy.positions.AddRange(positions.GetRange(1, count));
            copy.moves.AddRange(moves.GetRange(0, count));
            copy.notation.AddRange(notation.GetRange(0, count));
            copy.Judge();
            return copy;
        }

        public Position Position => positions[positions.Count - 1];

        public IReadOnlyList<Move> Moves => moves;

        public IReadOnlyList<string> Notation => notation;

        public Result Result { get; private set; }

        public bool IsOver => Result != Result.Playing;

        /// <summary>True when White won, false when Black won, null for a draw or an unfinished game.</summary>
        public bool? WhiteWon { get; private set; }

        public List<Move> LegalMoves() => IsOver ? new List<Move>() : Position.LegalMoves();

        public bool Play(Move move)
        {
            if (!LegalMoves().Contains(move)) return false;
            notation.Add(Rules.Notation.Write(Position, move));
            moves.Add(move);
            positions.Add(Position.Play(move));
            Judge();
            return true;
        }

        public bool Undo()
        {
            if (moves.Count == 0) return false;
            moves.RemoveAt(moves.Count - 1);
            notation.RemoveAt(notation.Count - 1);
            positions.RemoveAt(positions.Count - 1);
            Judge();
            return true;
        }

        /// <summary>Positions that were on the board before, without the current one.</summary>
        public HashSet<string> EarlierPositions()
        {
            var keys = new HashSet<string>();
            for (int i = 0; i < positions.Count - 1; i++)
                keys.Add(positions[i].Key());
            return keys;
        }

        /// <summary>The time of one side ran out. It is a draw when the other side could never give mate.</summary>
        public void RunOutOfTime(bool white)
        {
            if (IsOver) return;
            Result = Result.TimeOut;
            WhiteWon = CanWin(!white) ? !white : (bool?)null;
        }

        public void Resign(bool white)
        {
            if (IsOver) return;
            Result = Result.Resigned;
            WhiteWon = !white;
        }

        /// <summary>Ends the game with a result from outside. Null is a draw.</summary>
        public void Decide(bool? whiteWon)
        {
            if (IsOver) return;
            Result = Result.Decided;
            WhiteWon = whiteWon;
        }

        /// <summary>Pieces that one side has lost, from pawn to queen. A promoted pawn is not a lost one.</summary>
        public List<char> Captured(bool white)
        {
            var lost = new List<char>();
            for (int i = 0; i < moves.Count; i++)
            {
                if (positions[i].WhiteToMove == white || !positions[i].IsCapture(moves[i])) continue;
                char piece = positions[i][moves[i].To];
                lost.Add(piece == Position.Empty ? (white ? 'P' : 'p') : piece);
            }
            lost.Sort((a, b) => "pnbrq".IndexOf(char.ToLowerInvariant(a)) - "pnbrq".IndexOf(char.ToLowerInvariant(b)));
            return lost;
        }

        /// <summary>How many points White is ahead. Negative when Black is ahead.</summary>
        public int Lead()
        {
            int lead = 0;
            for (int square = 0; square < 64; square++)
            {
                char piece = Position[square];
                int points = Points(piece);
                lead += Position.IsWhite(piece) ? points : -points;
            }
            return lead;
        }

        public static int Points(char piece)
        {
            switch (char.ToLowerInvariant(piece))
            {
                case 'p': return 1;
                case 'n': return 3;
                case 'b': return 3;
                case 'r': return 5;
                case 'q': return 9;
                default: return 0;
            }
        }

        public string Describe()
        {
            string winner = WhiteWon == true ? "White won" : WhiteWon == false ? "Black won" : "Draw";
            switch (Result)
            {
                case Result.Checkmate: return winner + " by checkmate";
                case Result.Stalemate: return winner + " by stalemate";
                case Result.Repetition: return winner + " by repetition";
                case Result.FiftyMoves: return winner + " by the 50-move rule";
                case Result.NotEnoughPieces: return winner + ", not enough pieces";
                case Result.TimeOut: return winner + " on time";
                case Result.Resigned: return winner + ", the other side resigned";
                case Result.Decided: return winner;
                default: return Position.WhiteToMove ? "White to move" : "Black to move";
            }
        }

        /// <summary>The game as PGN, which other chess programs and websites can open.</summary>
        public string ToPgn(string white = "White", string black = "Black", DateTime? date = null)
        {
            string score = !IsOver ? "*" : WhiteWon == null ? "1/2-1/2" : WhiteWon.Value ? "1-0" : "0-1";
            var text = new StringBuilder();
            text.Append("[Event \"2D Chess\"]\n[Site \"?\"]\n");
            text.Append($"[Date \"{(date == null ? "????.??.??" : date.Value.ToString("yyyy'.'MM'.'dd"))}\"]\n[Round \"-\"]\n");
            text.Append($"[White \"{white}\"]\n[Black \"{black}\"]\n[Result \"{score}\"]\n");
            string start = positions[0].ToFen();
            if (start != Position.StartFen)
                text.Append($"[SetUp \"1\"]\n[FEN \"{start}\"]\n");
            text.Append('\n');

            int line = 0;
            for (int i = 0; i <= notation.Count; i++)
            {
                string word = score;
                if (i < notation.Count)
                {
                    Position before = positions[i];
                    string number = before.WhiteToMove ? $"{before.MoveNumber}. " : i == 0 ? $"{before.MoveNumber}... " : "";
                    word = number + notation[i];
                }
                if (line > 0 && line + word.Length + 1 > 79)
                {
                    text.Append('\n');
                    line = 0;
                }
                else if (line > 0)
                {
                    text.Append(' ');
                    line++;
                }
                text.Append(word);
                line += word.Length;
            }
            return text.Append('\n').ToString();
        }

        private void Judge()
        {
            Result = Result.Playing;
            WhiteWon = null;
            if (Position.LegalMoves().Count == 0)
            {
                Result = Position.InCheck ? Result.Checkmate : Result.Stalemate;
                if (Position.InCheck) WhiteWon = !Position.WhiteToMove;
            }
            else if (!drawsEnd)
            {
                return;
            }
            else if (!CanWin(true) && !CanWin(false))
            {
                Result = Result.NotEnoughPieces;
            }
            else if (Position.QuietMoves >= 100)
            {
                Result = Result.FiftyMoves;
            }
            else
            {
                string key = Position.Key();
                int times = 0;
                for (int i = positions.Count - 1; i >= 0 && positions.Count - 1 - i <= Position.QuietMoves; i -= 2)
                    if (positions[i].Key() == key) times++;
                if (times >= 3) Result = Result.Repetition;
            }
        }

        // A lone king, or a king with one knight or bishop, can't give mate.
        // With a piece against a piece a mate is possible, though only if the other side helps.
        private bool CanWin(bool white)
        {
            int small = 0, others = 0;
            for (int square = 0; square < 64; square++)
            {
                char piece = Position[square];
                if (piece == Position.Empty || "Kk".IndexOf(piece) >= 0) continue;
                if (Position.IsWhite(piece) != white)
                {
                    others++;
                    continue;
                }
                if ("NBnb".IndexOf(piece) < 0) return true;
                small++;
            }
            return small > 1 || (small == 1 && others > 0);
        }
    }
}
