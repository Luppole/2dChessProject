using System;
using System.Collections.Generic;
using System.Text;

namespace Chess.Rules
{
    /// <summary>One game in a PGN file. The moves are only played when it is opened, so large files load fast.</summary>
    public sealed class SavedGame
    {
        private readonly Dictionary<string, string> tags;
        private readonly List<string> words;
        private readonly string score;

        internal SavedGame(Dictionary<string, string> tags, List<string> words, string score)
        {
            this.tags = tags;
            this.words = words;
            this.score = score;
        }

        /// <summary>For example Tag("White"). Empty when the file doesn't say, or says "?".</summary>
        public string Tag(string name) =>
            tags.TryGetValue(name, out string value) && value.Trim('?', '.', '-', ' ') != "" ? value : "";

        public string Title
        {
            get
            {
                string white = Tag("White"), black = Tag("Black"), year = Tag("Date").Split('.')[0];
                string names = white == "" && black == "" ? "Game" : $"{Or(white, "White")} - {Or(black, "Black")}";
                return names + (year == "" ? "" : $", {year}") + (score == "*" ? "" : $", {score}");
            }
        }

        /// <summary>What is wrong with the game, when a move in it isn't possible. Empty before it is opened.</summary>
        public string Problem { get; private set; } = "";

        /// <summary>Plays the moves. It stops before one that isn't possible, and Problem then says which.</summary>
        public Game Open()
        {
            Position start = Position.Start;
            Problem = "";
            if (Tag("FEN") != "")
            {
                try
                {
                    start = Position.FromFen(Tag("FEN"));
                }
                catch (FormatException)
                {
                    Problem = "The position it starts from is not possible.";
                    return new Game();
                }
            }

            var game = new Game(start, drawsEnd: false);
            foreach (string word in words)
            {
                if (Notation.TryRead(game.Position, word, out Move move) && game.Play(move)) continue;
                string side = game.Position.WhiteToMove ? "White" : "Black";
                Problem = $"Move {game.Position.MoveNumber} for {side}, {word}, is not possible.";
                return game;
            }
            if (score != "*") game.Decide(score == "1-0" ? true : score == "0-1" ? false : (bool?)null);
            return game;
        }

        private static string Or(string text, string otherwise) => text == "" ? otherwise : text;
    }

    /// <summary>Reads games in PGN, the format of chess websites and databases.</summary>
    public static class Pgn
    {
        /// <summary>Every game in the text. Comments, variations and ratings of moves are skipped.</summary>
        public static List<SavedGame> Read(string text)
        {
            var games = new List<SavedGame>();
            var tags = new Dictionary<string, string>();
            var words = new List<string>();
            int variations = 0;

            void Finish(string score)
            {
                if (tags.Count > 0 || words.Count > 0) games.Add(new SavedGame(tags, words, score));
                tags = new Dictionary<string, string>();
                words = new List<string>();
                variations = 0;
            }

            int at = 0;
            while (at < text.Length)
            {
                char c = text[at];
                bool newLine = at == 0 || text[at - 1] == '\n';
                if (c == ';' || (c == '%' && newLine))
                {
                    at = After(text, '\n', at);
                }
                else if (c == '{')
                {
                    at = After(text, '}', at);
                }
                else if (c == '[' && (variations == 0 || newLine))
                {
                    // Some files leave out the result, so a tag after the moves starts the next game.
                    if (words.Count > 0) Finish("*");
                    at = ReadTag(text, at + 1, tags);
                }
                else if (c == '(')
                {
                    variations++;
                    at++;
                }
                else if (c == ')')
                {
                    variations = Math.Max(0, variations - 1);
                    at++;
                }
                else if (char.IsWhiteSpace(c) || "]}\uFEFF".IndexOf(c) >= 0)
                {
                    at++;
                }
                else
                {
                    int end = at + 1;
                    while (end < text.Length && !char.IsWhiteSpace(text[end]) && "{}()[];".IndexOf(text[end]) < 0) end++;
                    string word = text.Substring(at, end - at);
                    at = end;
                    if (variations > 0 || word[0] == '$') continue;
                    if (word == "1-0" || word == "0-1" || word == "1/2-1/2" || word == "*")
                    {
                        Finish(word);
                        continue;
                    }
                    word = WithoutNumber(word);
                    if (word.Trim('!', '?', '.', '+', '-', '=') != "" && word != "e.p.") words.Add(word);
                }
            }
            Finish("*");
            return games;
        }

        private static int After(string text, char end, int from)
        {
            int found = text.IndexOf(end, from);
            return found < 0 ? text.Length : found + 1;
        }

        // "12.Nf3" and "12...Nf6" become the move alone, "12." becomes nothing.
        private static string WithoutNumber(string word)
        {
            int digits = 0;
            while (digits < word.Length && char.IsDigit(word[digits])) digits++;
            if (digits == word.Length) return "";
            if (word[digits] != '.') return digits == 0 || word[0] == '0' ? word : word.Substring(digits);
            return word.Substring(digits).TrimStart('.');
        }

        // [White "Ann \"The Rook\" Lee"]
        private static int ReadTag(string text, int at, Dictionary<string, string> tags)
        {
            int nameEnd = at;
            while (nameEnd < text.Length && "\"]\n".IndexOf(text[nameEnd]) < 0) nameEnd++;
            if (nameEnd == text.Length || text[nameEnd] != '"') return Math.Min(nameEnd + 1, text.Length);

            var value = new StringBuilder();
            int i = nameEnd + 1;
            for (; i < text.Length && text[i] != '"' && text[i] != '\n'; i++)
            {
                if (text[i] == '\\' && i + 1 < text.Length) i++;
                value.Append(text[i]);
            }
            tags[text.Substring(at, nameEnd - at).Trim()] = value.ToString();
            while (i < text.Length && text[i] != ']' && text[i] != '\n') i++;
            return Math.Min(i + 1, text.Length);
        }
    }
}
