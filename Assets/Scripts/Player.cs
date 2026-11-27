using UnityEngine;

/// <summary>
/// Ocell: física de l'impuls, inclinació segons la velocitat vertical i
/// animació per fotogrames (vol / impacte). L'entrada la gestiona el GameManager.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    [Header("Física")]
    [Tooltip("Velocitat vertical (unitats/s) que rep l'ocell a cada impuls. Substitueix la velocitat actual.")]
    public float flapVelocity = 7f;
    [Tooltip("Multiplicador de la gravetat de Physics2D (-9.81).")]
    public float gravityScale = 2.6f;
    [Tooltip("Velocitat màxima de caiguda (unitats/s).")]
    public float maxFallSpeed = 10f;
    [Tooltip("Factor (0-1) aplicat a la mida del sprite per calcular la caixa de col·lisió.")]
    [Range(0.5f, 1f)] public float hitboxScale = 0.85f;

    [Header("Inclinació")]
    public float maxUpAngle = 25f;
    public float maxDownAngle = -70f;
    [Tooltip("Graus d'inclinació per cada unitat/s de velocitat vertical.")]
    public float degreesPerSpeed = 6f;
    [Tooltip("Rapidesa de la transició quan puja.")]
    public float rotateUpSharpness = 14f;
    [Tooltip("Rapidesa de la transició quan cau.")]
    public float rotateDownSharpness = 5f;

    [Header("Animació")]
    public Sprite[] flyFrames;
    public Sprite[] hitFrames;
    public float flyFps = 12f;
    public float hitFps = 8f;

    [Header("Pantalla d'inici")]
    public float idleBobAmplitude = 0.15f;
    public float idleBobSpeed = 6f;

    Rigidbody2D rb;
    SpriteRenderer sr;
    GameManager gm;
    bool alive = true;
    bool playing;
    bool flapQueued;
    Vector3 startPos;

    Sprite[] currentFrames;
    float frameTimer;
    int frameIndex;
    bool loopFrames;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        gm = FindFirstObjectByType<GameManager>();

        rb.gravityScale = gravityScale;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.constraints = RigidbodyConstraints2D.FreezePositionX; // l'ocell no es desplaça en X
        rb.simulated = false; // quiet fins que comenci la partida
        startPos = transform.position;

        // Caixa de col·lisió ajustada a la part visible del sprite.
        var box = GetComponent<BoxCollider2D>();
        if (box != null && sr.sprite != null)
        {
            Bounds b = sr.sprite.bounds;
            box.size = (Vector2)b.size * hitboxScale;
            box.offset = b.center;
        }

        PlayAnimation(flyFrames, true);
    }

    void Update()
    {
        AnimateFrames();

        if (!playing && alive)
        {
            // Pantalla d'inici: l'ocell flota amunt i avall.
            float y = startPos.y + Mathf.Sin(Time.time * idleBobSpeed) * idleBobAmplitude;
            transform.position = new Vector3(startPos.x, y, startPos.z);
        }
    }

    void FixedUpdate()
    {
        if (!playing) return;

        Vector2 v = rb.linearVelocity;
        if (flapQueued && alive)
        {
            // Impuls immediat i consistent: substituïm la velocitat en lloc de sumar força.
            v.y = flapVelocity;
            flapQueued = false;
        }
        v.y = Mathf.Max(v.y, -maxFallSpeed);
        v.x = 0f;
        rb.linearVelocity = v;

        // Inclinació suau i limitada segons la velocitat vertical.
        float target = Mathf.Clamp(v.y * degreesPerSpeed, maxDownAngle, maxUpAngle);
        float sharpness = target > rb.rotation ? rotateUpSharpness : rotateDownSharpness;
        float t = 1f - Mathf.Exp(-sharpness * Time.fixedDeltaTime);
        rb.angularVelocity = 0f;
        rb.MoveRotation(Mathf.LerpAngle(rb.rotation, target, t));
    }

    /// <summary>Activa la física. El toc d'inici dona un primer impuls sense so.</summary>
    public void BeginPlay()
    {
        playing = true;
        transform.position = new Vector3(startPos.x, transform.position.y, startPos.z);
        rb.simulated = true;
        rb.linearVelocity = Vector2.zero;
        Flap(false);
    }

    public void Flap(bool withSound)
    {
        if (!alive || !playing) return;
        flapQueued = true;
        frameIndex = 0; // reinicia el cicle d'ales perquè coincideixi amb l'impuls
        frameTimer = 0f;
        if (withSound && gm != null) gm.PlayFlapSound();
    }

    public void Die()
    {
        if (!alive) return;
        alive = false;
        flapQueued = false;
        PlayAnimation(hitFrames, false);
        if (!playing)
        {
            // Mort abans de començar (no hauria de passar): deixem l'ocell caure igualment.
            playing = true;
            rb.simulated = true;
        }
    }

    // ---------------------------------------------------------------- Animació per fotogrames

    void PlayAnimation(Sprite[] frames, bool loop)
    {
        if (frames == null || frames.Length == 0) return;
        currentFrames = frames;
        loopFrames = loop;
        frameIndex = 0;
        frameTimer = 0f;
        sr.sprite = frames[0];
    }

    void AnimateFrames()
    {
        if (currentFrames == null || currentFrames.Length == 0) return;
        float fps = alive ? flyFps : hitFps;
        frameTimer += Time.deltaTime;
        float frameTime = 1f / fps;
        while (frameTimer >= frameTime)
        {
            frameTimer -= frameTime;
            if (frameIndex < currentFrames.Length - 1) frameIndex++;
            else if (loopFrames) frameIndex = 0;
        }
        sr.sprite = currentFrames[frameIndex];
    }
}
