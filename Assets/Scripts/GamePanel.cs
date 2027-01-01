using System.Text;
using Chess.Rules;
using UnityEngine;

/// <summary>The clocks, the list of moves and the buttons below the two score panels.</summary>
public class GamePanel : MonoBehaviour
{
    // The canvas of the scene is 800 units wide, and its panels are 180 wide and end at 340.
    private const float CanvasWidth = 800, PanelWidth = 180, Top = 342, Row = 20, Gap = 2;

    private ChessGame chess;
    private GUIStyle clock, moves, button;

    private void Awake()
    {
        chess = GetComponent<ChessGame>();
    }

    private void OnGUI()
    {
        if (chess.Game == null) return;
        if (clock == null) MakeStyles();

        float scale = Screen.width / CanvasWidth;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float height = Screen.height / scale;
        float y = Mathf.Min(Top, height - 5 * (Row + Gap) - Gap);

        DrawLeft(y);
        DrawRight(y, height);
    }

    private void DrawLeft(float y)
    {
        Row1(0, ref y, chess.Clock.Show(false));
        float half = (PanelWidth - 3 * Gap) / 2;
        if (GUI.Button(new Rect(Gap, y, half, Row), "New game", button)) chess.NewGame();
        var second = new Rect(2 * Gap + half, y, half, Row);
        if (chess.LookingBack)
        {
            if (GUI.Button(second, "Play from here", button)) chess.PlayFromHere();
        }
        else
        {
            GUI.enabled = chess.CanUndo;
            if (GUI.Button(second, "Undo", button)) chess.Undo();
            GUI.enabled = true;
        }
        y += Row + Gap;
        float full = PanelWidth - 2 * Gap;
        if (GUI.Button(new Rect(Gap, y, full, Row), ChessGame.Opponents[chess.Opponent], button)) chess.NextOpponent();
        y += Row + Gap;
        if (!chess.LookingBack)
        {
            if (GUI.Button(new Rect(Gap, y, full, Row), ChessGame.Times[chess.Time].Name, button)) chess.NextTime();
        }
        else if (chess.ReviewProgress >= 0 || chess.Opinions != null)
        {
            GUI.Label(new Rect(Gap, y, full, Row), ReviewText(), moves);
        }
        else if (GUI.Button(new Rect(Gap, y, full, Row), "Find mistakes", button))
        {
            chess.FindMistakes();
        }
        y += Row + Gap;
        DrawSteps(y);
    }

    // Start, back, next and end. The arrow keys do the same.
    private void DrawSteps(float y)
    {
        int at = chess.Game.Moves.Count, last = chess.AllMoves.Count;
        int[] goals = { 0, at - 1, at + 1, last };
        string[] names = { "|<", "<", ">", ">|" };
        float width = (PanelWidth - 5 * Gap) / 4;
        for (int i = 0; i < 4; i++)
        {
            GUI.enabled = chess.CanLookBack && (i < 2 ? at > 0 : at < last);
            if (GUI.Button(new Rect(Gap + i * (width + Gap), y, width, Row), names[i], button)) chess.LookAt(goals[i]);
        }
        GUI.enabled = true;
    }

    // The opinion about the move on the board, such as "?? better: Nf3".
    private string ReviewText()
    {
        if (chess.Opinions == null) return $"Looking... {chess.ReviewProgress:P0}";
        int at = chess.Game.Moves.Count;
        if (at == 0)
        {
            int found = chess.Opinions.FindAll(o => o.Mark != "").Count;
            return found == 0 ? "No mistakes found" : found == 1 ? "1 mistake, marked with ?" : $"{found} mistakes, marked with ?";
        }
        Opinion opinion = chess.Opinions[at - 1];
        return opinion.ShowScore() + (opinion.Better == "" ? "" : $"   better: {opinion.Better}");
    }

    private void DrawRight(float y, float height)
    {
        float x = CanvasWidth - PanelWidth;
        Row1(x, ref y, chess.Clock.Show(true));
        float third = (PanelWidth - 4 * Gap) / 3;
        if (GUI.Button(new Rect(x + Gap, y, third, Row), "Copy", button)) chess.CopyPgn();
        if (GUI.Button(new Rect(x + 2 * Gap + third, y, third, Row), "Paste", button)) chess.PastePgn();
        if (GUI.Button(new Rect(x + 3 * Gap + 2 * third, y, third, Row), "Menu", button)) chess.OpenMenu();
        y += Row + Gap;
        if (chess.Title != "")
        {
            GUI.Label(new Rect(x + Gap, y, PanelWidth - 2 * Gap, Row), chess.Title, moves);
            y += Row + Gap;
        }
        int lines = Mathf.Max(1, Mathf.FloorToInt((height - y - 6) / 14));
        GUI.Label(new Rect(x + Gap, y, PanelWidth - 2 * Gap, height - y), LastMoves(lines), moves);
    }

    private void Row1(float x, ref float y, string time)
    {
        if (time.Length > 0) GUI.Label(new Rect(x + Gap, y, PanelWidth - 2 * Gap, Row), time, clock);
        y += Row + Gap;
    }

    private string LastMoves(int lines)
    {
        // Rows of two moves, so that the one on the board is in the last row that is shown.
        int count = chess.AllMoves.Count, shown = chess.Game.Moves.Count;
        int first = Mathf.Max(0, (shown + 1) / 2 - lines) * 2;
        var text = new StringBuilder();
        for (int i = first; i < count && i < first + lines * 2; i += 2)
            text.Append($"{i / 2 + 1}. {MoveText(i)}   {(i + 1 < count ? MoveText(i + 1) : "")}\n");
        return text.ToString();
    }

    private string MoveText(int move)
    {
        string text = chess.AllMoves[move] + (chess.Opinions == null ? "" : chess.Opinions[move].Mark);
        return chess.LookingBack && move == chess.Game.Moves.Count - 1 ? $"<b>[{text}]</b>" : text;
    }

    private void MakeStyles()
    {
        clock = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        moves = new GUIStyle(GUI.skin.box) { fontSize = 11, alignment = TextAnchor.UpperLeft, wordWrap = false, richText = true };
        button = new GUIStyle(GUI.skin.button) { fontSize = 11 };
    }
}
