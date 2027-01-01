using System.Collections.Generic;
using UnityEngine;

/// <summary>Shows the captured pieces in the panels.</summary>
public class ShowTheDead : MonoBehaviour
{
    public GameObject[] pawnsWhite;
    public GameObject[] rooksWhite;
    public GameObject[] bishopsWhite;
    public GameObject[] knightsWhite;
    public GameObject[] queensWhite;

    public GameObject[] pawnsBlack;
    public GameObject[] rooksBlack;
    public GameObject[] bishopsBlack;
    public GameObject[] knightsBlack;
    public GameObject[] queensBlack;

    public void Show(List<char> white, List<char> black)
    {
        ShowCount(pawnsWhite, white, 'P');
        ShowCount(knightsWhite, white, 'N');
        ShowCount(bishopsWhite, white, 'B');
        ShowCount(rooksWhite, white, 'R');
        ShowCount(queensWhite, white, 'Q');
        ShowCount(pawnsBlack, black, 'p');
        ShowCount(knightsBlack, black, 'n');
        ShowCount(bishopsBlack, black, 'b');
        ShowCount(rooksBlack, black, 'r');
        ShowCount(queensBlack, black, 'q');
    }

    private static void ShowCount(GameObject[] pictures, List<char> lost, char piece)
    {
        int count = lost.FindAll(c => c == piece).Count;
        for (int i = 0; i < pictures.Length; i++)
            pictures[i].SetActive(i < count);
    }
}
