using UnityEngine;

/// <summary>One square of the board.</summary>
public class Grid : MonoBehaviour
{
    private static readonly Color LastMove = new Color(0.95f, 0.85f, 0.25f);

    [SerializeField] private Color _baseColor, _offsetColor;
    [SerializeField] private SpriteRenderer _renderer;

    private Color normal;

    public void Init(bool isOffset)
    {
        normal = isOffset ? _offsetColor : _baseColor;
        _renderer.color = normal;
    }

    public void Mark(bool marked)
    {
        _renderer.color = marked ? Color.Lerp(normal, LastMove, 0.5f) : normal;
    }
}
