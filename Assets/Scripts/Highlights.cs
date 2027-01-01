using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Shows where the selected piece can go.</summary>
public class Highlights : MonoBehaviour
{
    public GameObject GridThatShow;
    public GameObject GridThatShowDeath;

    private readonly List<GameObject> shown = new List<GameObject>();

    public void Show(int square, bool capture)
    {
        GameObject prefab = capture ? GridThatShowDeath : GridThatShow;
        shown.Add(Instantiate(prefab, Board.PlaceOf(square), Quaternion.identity));
    }

    public void Clear()
    {
        StopAllCoroutines();
        foreach (GameObject tile in shown)
            Destroy(tile);
        shown.Clear();
    }

    public void Blink(int square)
    {
        Clear();
        StartCoroutine(BlinkThreeTimes(square));
    }

    private IEnumerator BlinkThreeTimes(int square)
    {
        Show(square, true);
        GameObject tile = shown[shown.Count - 1];
        for (int i = 0; i < 6; i++)
        {
            tile.SetActive(i % 2 == 0);
            yield return new WaitForSeconds(0.3f);
        }
    }
}
