using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Crea parelles de canonades fora de la pantalla per la dreta, a intervals regulars,
/// amb el pas centrat a una altura aleatòria entre els marcadors Bottom i Top.
/// </summary>
public class PipeSpawner : MonoBehaviour
{
    [Tooltip("Segons entre canonades.")]
    public float timeToSpawn = 1.5f;
    [Tooltip("Alçada del pas entre la canonada de dalt i la de baix (unitats).")]
    public float gapSize = 2.7f;
    [Tooltip("Distància (unitats) fora de la càmera on apareixen les canonades.")]
    public float spawnMargin = 1f;
    public GameObject pipePrefab;
    public Transform spawnTop;
    public Transform spawnBottom;

    float spawnX;

    void Start()
    {
        // Els marcadors només serveixen per definir el rang d'altures: no s'han de veure.
        foreach (var t in new[] { spawnTop, spawnBottom })
        {
            var r = t != null ? t.GetComponent<SpriteRenderer>() : null;
            if (r != null) r.enabled = false;
        }

        var cam = Camera.main;
        spawnX = cam.transform.position.x + cam.orthographicSize * cam.aspect + spawnMargin;
    }

    public void BeginSpawning()
    {
        CancelInvoke(nameof(CreateNewPipe));
        InvokeRepeating(nameof(CreateNewPipe), 0f, timeToSpawn);
    }

    public void StopSpawning()
    {
        CancelInvoke(nameof(CreateNewPipe));
    }

    void CreateNewPipe()
    {
        GameObject o = Instantiate(pipePrefab, new Vector3(spawnX, 0f, 0f), Quaternion.identity, transform);
        var pipe = o.GetComponent<Pipe>();

        float minY = Mathf.Min(spawnBottom.position.y, spawnTop.position.y);
        float maxY = Mathf.Max(spawnBottom.position.y, spawnTop.position.y);

        // Assegura que cap peça deixi un buit visible a dalt o a baix de la pantalla.
        var cam = Camera.main;
        float camTop = cam.transform.position.y + cam.orthographicSize;
        float camBottom = cam.transform.position.y - cam.orthographicSize;
        float h = pipe.PieceHeight;
        if (h > 0f)
        {
            minY = Mathf.Max(minY, camTop - h - gapSize * 0.5f);
            maxY = Mathf.Min(maxY, camBottom + h + gapSize * 0.5f);
        }

        pipe.Setup(Random.Range(minY, maxY), gapSize);
    }
}
