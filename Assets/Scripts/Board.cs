using Chess.Rules;
using UnityEngine;

/// <summary>The 64 squares. A square is two units wide, and a1 is at the origin.</summary>
public class Board : MonoBehaviour
{
    [SerializeField] public int _width, _height;
    [SerializeField] private Grid _tilePrefab;
    [SerializeField] private Transform _cam;

    private readonly Grid[] tiles = new Grid[64];

    private void Awake()
    {
        for (int square = 0; square < 64; square++)
        {
            Grid tile = Instantiate(_tilePrefab, PlaceOf(square), Quaternion.identity);
            tile.name = $"Tile {Square.Name(square)}";
            tile.Init((Square.File(square) + Square.Rank(square)) % 2 != 0);
            tiles[square] = tile;
        }
        _cam.position = new Vector3(_width / 2f - 1, _height / 2f - 1, -10);
    }

    public static Vector3 PlaceOf(int square) => new Vector3(Square.File(square) * 2, Square.Rank(square) * 2);

    /// <summary>The square at a place, or -1 beside the board.</summary>
    public static int SquareAt(Vector3 place)
    {
        int file = Mathf.RoundToInt(place.x / 2), rank = Mathf.RoundToInt(place.y / 2);
        return file < 0 || file > 7 || rank < 0 || rank > 7 ? -1 : Square.At(file, rank);
    }

    /// <summary>Marks the two squares of the last move.</summary>
    public void Mark(Move? move)
    {
        for (int square = 0; square < 64; square++)
            tiles[square].Mark(move != null && (square == move.Value.From || square == move.Value.To));
    }
}
