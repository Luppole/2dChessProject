using Chess.Rules;
using UnityEngine;

/// <summary>The pieces on the board. Their names come from the picture files: l is light, d is dark.</summary>
public class Pieces : MonoBehaviour
{
    private const float Speed = 50;

    [SerializeField] private GameObject rlt;
    [SerializeField] private GameObject rdt;
    [SerializeField] private GameObject qlt;
    [SerializeField] private GameObject qdt;
    [SerializeField] private GameObject plt;
    [SerializeField] private GameObject pdt;
    [SerializeField] private GameObject nlt;
    [SerializeField] private GameObject ndt;
    [SerializeField] private GameObject klt;
    [SerializeField] private GameObject kdt;
    [SerializeField] private GameObject blt;
    [SerializeField] private GameObject bdt;

    private readonly GameObject[] objects = new GameObject[64];
    private readonly char[] kinds = new char[64];
    private int dragged = -1;

    /// <summary>Makes the board look like the position. With a move, its piece slides to the new square.</summary>
    public void Show(Position position, Move? move)
    {
        dragged = -1;
        if (move != null)
        {
            int from = move.Value.From, to = move.Value.To;
            if (objects[to] != null) Destroy(objects[to]);
            objects[to] = objects[from];
            kinds[to] = kinds[from];
            objects[from] = null;
            kinds[from] = Position.Empty;
        }
        for (int square = 0; square < 64; square++)
        {
            char piece = position[square];
            if (objects[square] != null && kinds[square] == piece) continue;
            if (objects[square] != null) Destroy(objects[square]);
            objects[square] = piece == Position.Empty
                ? null
                : Instantiate(Prefab(piece), Board.PlaceOf(square), Quaternion.identity);
            kinds[square] = piece;
        }
    }

    public void Drag(int square, Vector3 place)
    {
        dragged = square;
        objects[square].transform.position = place;
    }

    public void Drop()
    {
        dragged = -1;
    }

    private void Update()
    {
        for (int square = 0; square < 64; square++)
        {
            if (objects[square] == null || square == dragged) continue;
            Transform piece = objects[square].transform;
            piece.position = Vector3.MoveTowards(piece.position, Board.PlaceOf(square), Speed * Time.deltaTime);
        }
    }

    private GameObject Prefab(char piece)
    {
        switch (piece)
        {
            case 'P': return plt;
            case 'N': return nlt;
            case 'B': return blt;
            case 'R': return rlt;
            case 'Q': return qlt;
            case 'K': return klt;
            case 'p': return pdt;
            case 'n': return ndt;
            case 'b': return bdt;
            case 'r': return rdt;
            case 'q': return qdt;
            default: return kdt;
        }
    }
}
