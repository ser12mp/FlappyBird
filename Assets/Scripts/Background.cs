using UnityEngine;

/// <summary>
/// Fons amb paral·laxi: es fan còpies del sprite una al costat de l'altra
/// (alternant flipX perquè les vores sempre encaixin) i es desplacen a una velocitat
/// més lenta que les canonades. Quan s'acaba la partida, el fons s'atura.
/// </summary>
public class Background : MonoBehaviour
{
    [Tooltip("Velocitat del fons en unitats/s. Ha de ser menor que la de les canonades per donar profunditat.")]
    public float scrollSpeed = 0.6f;
    [Tooltip("Alterna flipX entre còpies perquè la unió sigui contínua encara que la imatge no sigui tileable.")]
    public bool mirrorTiles = true;

    GameManager gm;
    Transform[] tiles;
    float tileWidth;
    float offset;
    float leftEdge;
    Vector3 origin;

    void Start()
    {
        gm = FindFirstObjectByType<GameManager>();
        var sr = GetComponent<SpriteRenderer>();
        sr.enabled = true;

        origin = transform.position;
        tileWidth = sr.bounds.size.x;

        // Nombre de còpies suficient per cobrir la pantalla més un període sencer de desplaçament.
        var cam = Camera.main;
        float viewWidth = cam.orthographicSize * cam.aspect * 2f;
        leftEdge = cam.transform.position.x - viewWidth * 0.5f;
        float period = mirrorTiles ? tileWidth * 2f : tileWidth;
        int count = Mathf.CeilToInt((viewWidth + period) / tileWidth + 0.5f);

        tiles = new Transform[count];
        tiles[0] = CreateTile(sr, 0);
        for (int i = 1; i < count; i++) tiles[i] = CreateTile(sr, i);

        // El propi objecte queda com a pare; amaguem el seu renderer per no duplicar-lo.
        sr.enabled = false;
        LayoutTiles();
    }

    Transform CreateTile(SpriteRenderer source, int index)
    {
        var go = new GameObject("BackgroundTile_" + index);
        go.transform.SetParent(transform, false);
        go.layer = gameObject.layer;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = source.sprite;
        r.sharedMaterial = source.sharedMaterial;
        r.sortingLayerID = source.sortingLayerID;
        r.sortingOrder = source.sortingOrder;
        r.color = source.color;
        r.flipX = mirrorTiles && index % 2 == 1;
        return go.transform;
    }

    void Update()
    {
        if (gm != null && !gm.IsScrolling) return; // aturat en acabar la partida

        float period = mirrorTiles ? tileWidth * 2f : tileWidth;
        offset = Mathf.Repeat(offset + scrollSpeed * Time.deltaTime, period);
        LayoutTiles();
    }

    void LayoutTiles()
    {
        // Totes les rajoles es calculen a partir del mateix offset: no hi pot haver espais.
        // La primera rajola sempre cobreix la vora esquerra de la càmera.
        float startX = leftEdge - offset;
        for (int i = 0; i < tiles.Length; i++)
            tiles[i].position = new Vector3(startX + i * tileWidth, origin.y, origin.z);
    }
}
