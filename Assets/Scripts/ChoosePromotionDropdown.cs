using System;
using TMPro;
using UnityEngine;

/// <summary>Asks which piece a pawn becomes. The lists in the scene call the two Handle methods.</summary>
public class ChoosePromotionDropdown : MonoBehaviour
{
    // The order of the lists in the scene. The first line only says "Choose".
    private const string Choices = " rqbn";

    public GameObject DropdownGameObjectWhite;
    public GameObject DropdownGameObjectBlack;
    public TMP_Dropdown dropdownWhite;
    public TMP_Dropdown dropdownBlack;

    public event Action<char> Chosen;

    public void Ask(bool white)
    {
        DropdownGameObjectWhite.SetActive(white);
        DropdownGameObjectBlack.SetActive(!white);
    }

    public void Hide()
    {
        DropdownGameObjectWhite.SetActive(false);
        DropdownGameObjectBlack.SetActive(false);
        dropdownWhite.SetValueWithoutNotify(0);
        dropdownBlack.SetValueWithoutNotify(0);
    }

    public void HandleInputDataWhite(int val) => Choose(val);

    public void HandleInputDataBlack(int val) => Choose(val);

    private void Choose(int line)
    {
        if (line > 0 && line < Choices.Length) Chosen?.Invoke(Choices[line]);
    }
}
