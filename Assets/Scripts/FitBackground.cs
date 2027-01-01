using UnityEngine;

/// <summary>Stretches the background picture over the whole screen.</summary>
public class FitBackground : MonoBehaviour
{
    public bool isAspectRatio;

    private void Start()
    {
        float height = Camera.main.orthographicSize * 2;
        float width = height * Camera.main.aspect;
        Vector3 size = GetComponent<SpriteRenderer>().sprite.bounds.size;

        float x = width / size.x;
        float y = height / size.y;
        if (isAspectRatio) x = y = Mathf.Max(x, y);

        // The picture is upside down in the file.
        transform.localScale = new Vector3(x, -y, 1);
    }
}
