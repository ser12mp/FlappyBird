using UnityEngine;

/// <summary>
/// Parella de canonades. Es mou a velocitat constant (unitats/s) amb el Rigidbody2D
/// cinemàtic, col·loca les dues peces segons el pas indicat i suma un punt
/// (una sola vegada) quan l'ocell travessa el pas.
/// </summary>
public class Pipe : MonoBehaviour
{
    [Tooltip("Velocitat horitzontal en unitats per segon.")]
    public float speed = 3f;
    [Tooltip("Marge (unitats) fora de la càmera a partir del qual es destrueix.")]
    public float destroyMargin = 2f;

    GameManager gm;
    Rigidbody2D rb;
    bool scored;
    float leftLimit;

    SpriteRenderer topPiece;
    SpriteRenderer bottomPiece;
    BoxCollider2D scoreTrigger;

    void Awake()
    {
        gm = FindFirstObjectByType<GameManager>();
        rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // Identifica les peces (les que tenen PipeCollider) i ajusta el collider a la mida del sprite.
        foreach (var pc in GetComponentsInChildren<PipeCollider>())
        {
            var r = pc.GetComponent<SpriteRenderer>();
            var box = pc.GetComponent<BoxCollider2D>();
            if (r == null) continue;
            if (box != null && r.sprite != null)
            {
                box.size = r.sprite.bounds.size;
                box.offset = r.sprite.bounds.center;
            }
            if (topPiece == null || r.bounds.center.y > topPiece.bounds.center.y)
            {
                if (topPiece != null) bottomPiece = topPiece;
                topPiece = r;
            }
            else bottomPiece = r;
        }

        foreach (var c in GetComponentsInChildren<BoxCollider2D>())
            if (c.isTrigger) scoreTrigger = c;

        var cam = Camera.main;
        leftLimit = cam.transform.position.x - cam.orthographicSize * cam.aspect - destroyMargin;
    }

    /// <summary>Altura (en món) de cada peça de canonada.</summary>
    public float PieceHeight => topPiece != null ? topPiece.bounds.size.y : 0f;

    /// <summary>Col·loca les peces perquè el pas quedi centrat a gapCenterY amb l'alçada gapSize.</summary>
    public void Setup(float gapCenterY, float gapSize)
    {
        if (topPiece == null || bottomPiece == null) return;

        float half = gapSize * 0.5f;
        MoveY(topPiece.transform, gapCenterY + half - topPiece.bounds.min.y);
        MoveY(bottomPiece.transform, gapCenterY - half - bottomPiece.bounds.max.y);

        if (scoreTrigger != null)
        {
            // El trigger omple el pas i està al centre de la canonada.
            Transform t = scoreTrigger.transform;
            t.localScale = Vector3.one;
            t.position = new Vector3(topPiece.bounds.center.x, gapCenterY, t.position.z);
            scoreTrigger.offset = Vector2.zero;
            scoreTrigger.size = new Vector2(0.2f, gapSize);
        }
    }

    static void MoveY(Transform t, float dy) => t.position += new Vector3(0f, dy, 0f);

    void FixedUpdate()
    {
        if (gm != null && !gm.IsPlaying) return;

        Vector2 next = rb.position + Vector2.left * (speed * Time.fixedDeltaTime);
        rb.MovePosition(next);

        if (next.x < leftLimit) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (scored || !other.CompareTag("Player")) return;
        if (gm == null || !gm.IsPlaying) return;
        scored = true;
        gm.AddScore(1);
    }
}
