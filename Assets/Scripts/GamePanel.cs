using System.Collections.Generic;
using System.Text;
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
        float y = Mathf.Min(Top, height - 5 * (Row + Gap));

        DrawLeft(y);
        DrawRight(y, height);
    }

    private void DrawLeft(float y)
    {
        Row1(0, ref y, chess.Clock.Show(false));
        float half = (PanelWidth - 3 * Gap) / 2;
        if (GUI.Button(new Rect(Gap, y, half, Row), "New game", button)) chess.NewGame();
        GUI.enabled = chess.CanUndo;
        if (GUI.Button(new Rect(2 * Gap + half, y, half, Row), "Undo", button)) chess.Undo();
        GUI.enabled = true;
        y += Row + Gap;
        float full = PanelWidth - 2 * Gap;
        if (GUI.Button(new Rect(Gap, y, full, Row), ChessGame.Opponents[chess.Opponent], button)) chess.NextOpponent();
        y += Row + Gap;
        if (GUI.Button(new Rect(Gap, y, full, Row), ChessGame.Times[chess.Time].Name, button)) chess.NextTime();
    }

    private void DrawRight(float y, float height)
    {
        float x = CanvasWidth - PanelWidth;
        Row1(x, ref y, chess.Clock.Show(true));
        float half = (PanelWidth - 3 * Gap) / 2;
        if (GUI.Button(new Rect(x + Gap, y, half, Row), "Copy moves", button)) chess.CopyPgn();
        if (GUI.Button(new Rect(x + 2 * Gap + half, y, half, Row), "Menu", button)) chess.OpenMenu();
        y += Row + Gap;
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
        IReadOnlyList<string> notation = chess.Game.Notation;
        var text = new StringBuilder();
        for (int i = Mathf.Max(0, (notation.Count + 1) / 2 - lines) * 2; i < notation.Count; i += 2)
            text.Append($"{i / 2 + 1}. {notation[i]}   {(i + 1 < notation.Count ? notation[i + 1] : "")}\n");
        return text.ToString();
    }

    private void MakeStyles()
    {
        clock = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        moves = new GUIStyle(GUI.skin.box) { fontSize = 11, alignment = TextAnchor.UpperLeft, wordWrap = false };
        button = new GUIStyle(GUI.skin.button) { fontSize = 11 };
    }
}
