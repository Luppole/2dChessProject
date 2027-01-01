using Chess.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The points, the "check" pictures and the message at the end of the game.</summary>
public class ShowUI : MonoBehaviour
{
    public TMP_Text whiteScore;
    public TMP_Text blackScore;

    public TMP_Text winShow;
    public RawImage winShowBG;

    public GameObject checkWhite;
    public GameObject checkBlack;

    public void Show(Game game)
    {
        int lead = game.Lead();
        whiteScore.text = lead > 0 ? $"+{lead}" : "";
        blackScore.text = lead < 0 ? $"+{-lead}" : "";

        bool check = game.Position.InCheck;
        checkWhite.SetActive(check && game.Position.WhiteToMove);
        checkBlack.SetActive(check && !game.Position.WhiteToMove);

        winShowBG.gameObject.SetActive(game.IsOver);
        if (!game.IsOver) return;
        bool blackWon = game.WhiteWon == false;
        winShow.text = TwoLines(game.Describe());
        winShow.color = blackWon ? Color.black : Color.white;
        winShowBG.color = blackWon ? Color.white : Color.black;
    }

    // "White won by checkmate" becomes a large and a small line.
    private static string TwoLines(string text)
    {
        int end = text.StartsWith("Draw") ? 4 : text.IndexOf(" won") + 4;
        return $"{text.Substring(0, end)}\n<size=50%>{text.Substring(end).TrimStart(',', ' ')}</size>";
    }
}
