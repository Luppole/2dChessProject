using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Chess.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs a game on the board: the mouse, the clock, the computer and the end of the game.
/// The rules themselves are in the Rules folder.
/// </summary>
public class ChessGame : MonoBehaviour
{
    public static readonly string[] Opponents = { "Two players", "Easy computer", "Medium computer", "Hard computer" };

    public static readonly (string Name, double Minutes, double Bonus)[] Times =
    {
        ("No clock", 0, 0), ("1 minute", 1, 0), ("3 min + 2 s", 3, 2), ("5 minutes", 5, 0),
        ("10 minutes", 10, 0), ("15 min + 10 s", 15, 10)
    };

    private Board board;
    private Pieces pieces;
    private Highlights highlights;
    private ChoosePromotionDropdown promotion;
    private ShowUI ui;
    private ShowTheDead captured;
    private Sound sound;

    private int selected = -1;
    private bool dragging;
    private Move? waiting;
    private Task<Move> thinking;
    private CancellationTokenSource stop;

    // Looking back: the whole game, while Game is the part up to the move on the board.
    private Game whole;
    private bool saved;
    private Task<List<Opinion>> reviewing;
    private CancellationTokenSource stopReview;
    private volatile float reviewed;

    public Game Game { get; private set; }

    public Clock Clock { get; private set; }

    public int Opponent { get; private set; }

    public int Time { get; private set; }

    /// <summary>True while an earlier move or a saved game is on the board. Nobody can move then.</summary>
    public bool LookingBack => whole != null;

    /// <summary>With a clock you can look back after the game, not to win time during it.</summary>
    public bool CanLookBack => LookingBack || ((Game.IsOver || Clock.Unlimited) && Game.Moves.Count > 0);

    public IReadOnlyList<string> AllMoves => (whole ?? Game).Notation;

    /// <summary>Names of the players, or what went wrong with a saved game.</summary>
    public string Title { get; private set; } = "";

    /// <summary>What the computer thinks of every move. Null until it has looked.</summary>
    public List<Opinion> Opinions { get; private set; }

    /// <summary>How much of the game it has looked at, from 0 to 1. Negative when it isn't looking.</summary>
    public float ReviewProgress => reviewing == null ? -1 : reviewed;

    public bool CanUndo => !LookingBack && Game.Moves.Count > 0 && Game.Result != Result.TimeOut;

    private bool ComputerToMove => Opponent > 0 && !Game.Position.WhiteToMove && !Game.IsOver;

    private void Start()
    {
        board = GetComponent<Board>();
        pieces = GetComponent<Pieces>();
        highlights = GetComponent<Highlights>();
        promotion = GetComponent<ChoosePromotionDropdown>();
        ui = GetComponent<ShowUI>();
        captured = GetComponent<ShowTheDead>();
        sound = GetComponent<Sound>();
        promotion.Chosen += Promote;

        Opponent = Mathf.Clamp(PlayerPrefs.GetInt("Opponent", 0), 0, Opponents.Length - 1);
        Time = Mathf.Clamp(PlayerPrefs.GetInt("Time", 0), 0, Times.Length - 1);
        gameObject.AddComponent<GamePanel>();
        NewGame();
    }

    private void OnDestroy()
    {
        StopThinking();
        StopReview();
    }

    public void NewGame()
    {
        StopThinking();
        Leave();
        Game = new Game();
        Clock = new Clock(Times[Time].Minutes * 60, Times[Time].Bonus);
        Refresh(null);
        sound.start();
    }

    /// <summary>Takes back one move, or the computer's answer together with the player's move.</summary>
    public void Undo()
    {
        if (!CanUndo) return;
        StopThinking();
        Game.Undo();
        if (Opponent > 0 && !Game.Position.WhiteToMove) Game.Undo();
        Refresh(null);
    }

    /// <summary>Opens a game that was copied as PGN, from here or from a chess website.</summary>
    public void PastePgn()
    {
        List<SavedGame> games = Pgn.Read(GUIUtility.systemCopyBuffer ?? "");
        if (games.Count == 0)
        {
            Title = "Copy a game (PGN) first";
            return;
        }
        StopThinking();
        Leave();
        Game opened = games[0].Open();
        whole = opened;
        saved = true;
        Title = games[0].Problem == "" ? games[0].Title : games[0].Problem;
        Show(0);
    }

    /// <summary>Puts the board at the position after this many moves.</summary>
    public void LookAt(int count)
    {
        if (!CanLookBack || waiting != null) return;
        count = Mathf.Clamp(count, 0, AllMoves.Count);
        if (count == Game.Moves.Count) return;
        StopThinking();
        if (whole == null) whole = Game;
        Show(count);
    }

    /// <summary>Goes on from the position on the board, as a new game.</summary>
    public void PlayFromHere()
    {
        if (!LookingBack) return;
        Game from = whole.At(Game.Moves.Count);
        Leave();
        Game = from;
        Clock = new Clock(Times[Time].Minutes * 60, Times[Time].Bonus);
        Refresh(null);
    }

    public void FindMistakes()
    {
        if (!LookingBack || reviewing != null || Opinions != null) return;
        Game copy = whole.Copy();
        reviewed = 0;
        stopReview = new CancellationTokenSource();
        CancellationToken token = stopReview.Token;
        reviewing = Task.Run(() => Review.Of(copy, part => reviewed = (float)part, token), token);
    }

    private void Show(int count)
    {
        Game = count == whole.Moves.Count ? whole : whole.At(count, drawsEnd: false);
        // Back at the last move of a game that is still going on here, it simply goes on.
        if (Game == whole && !saved && !whole.IsOver) Leave();
        Refresh(null);
    }

    private void Leave()
    {
        StopReview();
        whole = null;
        saved = false;
        Opinions = null;
        Title = "";
    }

    private void StopReview()
    {
        stopReview?.Cancel();
        stopReview = null;
        reviewing = null;
    }

    public void NextOpponent()
    {
        StopThinking();
        Opponent = (Opponent + 1) % Opponents.Length;
        PlayerPrefs.SetInt("Opponent", Opponent);
    }

    /// <summary>A new time counts from the next game, or right away when nobody has moved yet.</summary>
    public void NextTime()
    {
        Time = (Time + 1) % Times.Length;
        PlayerPrefs.SetInt("Time", Time);
        if (Game.Moves.Count == 0) Clock = new Clock(Times[Time].Minutes * 60, Times[Time].Bonus);
    }

    public void CopyPgn()
    {
        string black = Opponent == 0 ? "Black" : Opponents[Opponent];
        GUIUtility.systemCopyBuffer = (whole ?? Game).ToPgn("White", black, DateTime.Today);
    }

    public void OpenMenu()
    {
        SceneManager.LoadScene(0);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            OpenMenu();
            return;
        }
        ReadArrows();
        if (reviewing != null && reviewing.IsCompleted)
        {
            Opinions = reviewing.GetAwaiter().GetResult();
            reviewing = null;
        }
        if (LookingBack || Game.IsOver) return;

        // The clock starts with the first move.
        if (Game.Moves.Count > 0 && Clock.Run(Game.Position.WhiteToMove, UnityEngine.Time.deltaTime))
        {
            StopThinking();
            Game.RunOutOfTime(Game.Position.WhiteToMove);
            Refresh(null);
            sound.gameover();
            return;
        }

        if (ComputerToMove) Think();
        else if (waiting == null) ReadMouse();
    }

    private void ReadArrows()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow)) LookAt(Game.Moves.Count - 1);
        else if (Input.GetKeyDown(KeyCode.RightArrow)) LookAt(Game.Moves.Count + 1);
        else if (Input.GetKeyDown(KeyCode.Home)) LookAt(0);
        else if (Input.GetKeyDown(KeyCode.End)) LookAt(AllMoves.Count);
    }

    private void Think()
    {
        if (thinking == null)
        {
            Game copy = Game.Copy();
            var computer = new Computer((Level)(Opponent - 1));
            stop = new CancellationTokenSource();
            CancellationToken token = stop.Token;
            thinking = Task.Run(() => computer.Choose(copy, token), token);
            return;
        }
        if (!thinking.IsCompleted) return;

        Task<Move> done = thinking;
        thinking = null;
        Play(done.GetAwaiter().GetResult());
    }

    private void StopThinking()
    {
        stop?.Cancel();
        stop = null;
        thinking = null;
    }

    // A piece can be dragged, or clicked first and then the square it goes to.
    private void ReadMouse()
    {
        Vector3 mouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouse.z = 0;
        int square = Board.SquareAt(mouse);

        if (Input.GetMouseButtonDown(0))
        {
            bool tried = selected >= 0 && square != selected;
            if (tried && TryMove(square)) return;
            Select(square);
            dragging = selected >= 0;
            if (tried && !dragging) WarnAboutCheck();
        }
        else if (dragging && Input.GetMouseButton(0))
        {
            pieces.Drag(selected, mouse);
        }
        else if (dragging)
        {
            dragging = false;
            pieces.Drop();
            if (square == selected || TryMove(square)) return;
            Select(-1);
            WarnAboutCheck();
        }
    }

    private void Select(int square)
    {
        highlights.Clear();
        char piece = square < 0 ? Position.Empty : Game.Position[square];
        bool own = piece != Position.Empty && Position.IsWhite(piece) == Game.Position.WhiteToMove;
        selected = own ? square : -1;
        if (!own) return;
        foreach (Move move in Game.LegalMoves())
            if (move.From == square)
                highlights.Show(move.To, Game.Position.IsCapture(move));
    }

    private bool TryMove(int square)
    {
        if (square < 0) return false;
        foreach (Move move in Game.LegalMoves())
        {
            if (move.From != selected || move.To != square) continue;
            if (move.Promotion == '\0')
            {
                Play(move);
                return true;
            }
            waiting = move;
            dragging = false;
            highlights.Clear();
            promotion.Ask(Game.Position.WhiteToMove);
            return true;
        }
        return false;
    }

    private void WarnAboutCheck()
    {
        if (!Game.Position.InCheck) return;
        sound.cantMoveInCheck();
        highlights.Blink(Game.Position.KingSquare(Game.Position.WhiteToMove));
    }

    private void Promote(char piece)
    {
        if (waiting == null) return;
        Play(new Move(waiting.Value.From, waiting.Value.To, piece));
    }

    private void Play(Move move)
    {
        bool white = Game.Position.WhiteToMove;
        bool capture = Game.Position.IsCapture(move);
        Game.Play(move);
        Clock.Moved(white);
        Refresh(move);

        if (Game.Result == Result.Checkmate) sound.gameoverCheckmate();
        else if (Game.Result == Result.Stalemate) sound.gameoverStalemate();
        else if (Game.IsOver) sound.gameover();
        else if (Game.Position.InCheck) sound.check();
        else if (Game.Notation[Game.Notation.Count - 1].StartsWith("O-O")) sound.castling();
        else if (capture) sound.capture();
        else sound.move();
    }

    private void Refresh(Move? move)
    {
        selected = -1;
        dragging = false;
        waiting = null;
        promotion.Hide();
        highlights.Clear();
        pieces.Show(Game.Position, move);
        int count = Game.Moves.Count;
        board.Mark(count == 0 ? (Move?)null : Game.Moves[count - 1]);
        captured.Show(Game.Captured(true), Game.Captured(false));
        ui.Show(Game);
    }
}
