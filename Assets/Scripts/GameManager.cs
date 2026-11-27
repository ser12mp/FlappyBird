using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Controla l'estat de la partida (Ready -> Playing -> GameOver), la puntuació,
/// el rècord persistent (PlayerPrefs), l'entrada (teclat, ratolí i tàctil),
/// la UI (marcadors, pantalla d'inici, diàleg de nou rècord) i els efectes de so.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Ready, Playing, GameOver }

    const string BestScoreKey = "BestScore";

    [Header("Referències de l'escena")]
    public GameObject gameOverPanel;
    public GameObject pipeSpawner;
    public TextMeshProUGUI scoreText;
    public Player player;

    [Header("Efectes de so")]
    public AudioClip flapClip;
    public AudioClip hitClip;
    public AudioClip startClip;
    public AudioClip newRecordClip;
    public AudioClip pointClip;
    [Range(0f, 1f)] public float flapVolume = 0.45f;
    [Range(0f, 1f)] public float hitVolume = 0.9f;
    [Range(0f, 1f)] public float startVolume = 0.6f;
    [Range(0f, 1f)] public float newRecordVolume = 0.8f;
    [Range(0f, 1f)] public float pointVolume = 0.55f;

    [Header("Final de partida")]
    [Tooltip("Segons entre la col·lisió i l'aparició del diàleg / panell de Game Over.")]
    public float gameOverDelay = 0.6f;

    public GameState State { get; private set; } = GameState.Ready;
    public bool IsPlaying => State == GameState.Playing;
    public bool IsScrolling => State != GameState.GameOver;

    int score;
    int bestScore;

    AudioSource sfx;
    PipeSpawner spawner;
    TextMeshProUGUI bestText;
    GameObject startOverlay;
    GameObject newRecordDialog;
    TextMeshProUGUI newRecordScoreText;

    void Awake()
    {
        // Android limita per defecte a 30 FPS: demanem 60 perquè el joc sigui fluid.
        Application.targetFrameRate = 60;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        spawner = pipeSpawner != null ? pipeSpawner.GetComponent<PipeSpawner>() : null;
        if (player == null) player = FindFirstObjectByType<Player>();

        // Si no hi ha cap rècord desat, GetInt retorna 0.
        bestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
        score = 0;

        BuildUI();
    }

    void Start()
    {
        gameOverPanel.SetActive(false);
        newRecordDialog.SetActive(false);
        startOverlay.SetActive(true);
        UpdateScoreInfo();
    }

    void Update()
    {
        if (State == GameState.GameOver) return;
        if (!TapPressedThisFrame()) return;

        if (State == GameState.Ready)
            StartGame();
        else
            player.Flap(true);
    }

    // ---------------------------------------------------------------- Input

    /// <summary>
    /// Espai, clic o toc a la pantalla. Els tocs sobre botons/panells de la UI
    /// s'ignoren perquè no es comptin com a impuls.
    /// </summary>
    bool TapPressedThisFrame()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            return true;

        var touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            return !IsOverUI(touch.primaryTouch.position.ReadValue());

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            return !IsOverUI(mouse.position.ReadValue());

        return false;
    }

    static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    static bool IsOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = screenPos };
        uiHits.Clear();
        EventSystem.current.RaycastAll(data, uiHits);
        return uiHits.Count > 0;
    }

    // ---------------------------------------------------------------- Game flow

    /// <summary>Cridat pel botó Start o pel primer toc a la pantalla.</summary>
    public void StartGame()
    {
        if (State != GameState.Ready) return;
        State = GameState.Playing;

        score = 0;
        UpdateScoreInfo();
        startOverlay.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        PlaySound(startClip, startVolume);
        player.BeginPlay();
        if (spawner != null) spawner.BeginSpawning();
    }

    public void AddScore(int amount)
    {
        if (State != GameState.Playing) return;
        score += amount;
        UpdateScoreInfo();
        PlaySound(pointClip, pointVolume);
    }

    /// <summary>Final de partida. És idempotent: només té efecte la primera vegada.</summary>
    public void StopGame()
    {
        if (State == GameState.GameOver) return;
        bool wasPlaying = State == GameState.Playing;
        State = GameState.GameOver;

        player.Die();
        if (spawner != null) spawner.StopSpawning();
        PlaySound(hitClip, hitVolume);

        bool newRecord = wasPlaying && score > bestScore; // igualar-lo no compta
        if (newRecord)
        {
            bestScore = score;
            PlayerPrefs.SetInt(BestScoreKey, bestScore);
            PlayerPrefs.Save();
            UpdateScoreInfo();
        }

        StartCoroutine(ShowEndScreen(newRecord));
    }

    IEnumerator ShowEndScreen(bool newRecord)
    {
        yield return new WaitForSeconds(gameOverDelay);
        if (newRecord)
        {
            newRecordScoreText.SetText("Score: " + score);
            newRecordDialog.SetActive(true);
            PlaySound(newRecordClip, newRecordVolume);
        }
        else
        {
            gameOverPanel.SetActive(true);
        }
    }

    void CloseNewRecordDialog()
    {
        newRecordDialog.SetActive(false);
        gameOverPanel.SetActive(true);
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void UpdateScoreInfo()
    {
        scoreText.SetText("Score: " + score);
        if (bestText != null) bestText.SetText("Best: " + bestScore);
    }

    public void PlayFlapSound() => PlaySound(flapClip, flapVolume);

    void PlaySound(AudioClip clip, float volume)
    {
        if (clip != null) sfx.PlayOneShot(clip, volume);
    }

    // ---------------------------------------------------------------- UI

    /// <summary>
    /// Crea la UI que falta (Best Score, pantalla d'inici i diàleg de nou rècord)
    /// clonant el text i el botó existents perquè mantinguin el mateix estil.
    /// </summary>
    void BuildUI()
    {
        Transform canvas = scoreText.canvas.transform;
        Button restartButton = gameOverPanel.GetComponentInChildren<Button>(true);

        // Marcadors: Score i Best a dalt a l'esquerra.
        StyleText(scoreText, 64, TextAlignmentOptions.Left);
        Place(scoreText.rectTransform, new Vector2(0, 1), new Vector2(40, -30), new Vector2(700, 80), new Vector2(0, 1));
        bestText = CloneText(canvas, "BestScoreText", "Best: 0", 64, TextAlignmentOptions.Left);
        Place(bestText.rectTransform, new Vector2(0, 1), new Vector2(40, -110), new Vector2(700, 80), new Vector2(0, 1));

        // Pantalla d'inici.
        startOverlay = new GameObject("StartOverlay", typeof(RectTransform));
        startOverlay.transform.SetParent(canvas, false);
        Stretch((RectTransform)startOverlay.transform);
        var title = CloneText(startOverlay.transform, "StartTitle", "Tap or press Space to start", 80, TextAlignmentOptions.Center);
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1600, 120));
        CloneButton(restartButton, startOverlay.transform, "StartButton", "Start", new Vector2(0, -60), StartGame);

        // Diàleg de nou rècord.
        newRecordDialog = new GameObject("NewRecordDialog", typeof(RectTransform), typeof(Image));
        newRecordDialog.transform.SetParent(canvas, false);
        var bg = newRecordDialog.GetComponent<Image>();
        var panelImage = gameOverPanel.GetComponent<Image>();
        bg.sprite = panelImage.sprite;
        bg.type = panelImage.type;
        bg.color = new Color(1f, 0.82f, 0.25f, 0.95f);
        Place((RectTransform)newRecordDialog.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 520));
        var recTitle = CloneText(newRecordDialog.transform, "Title", "NEW RECORD!", 110, TextAlignmentOptions.Center);
        Place(recTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(860, 140));
        newRecordScoreText = CloneText(newRecordDialog.transform, "Score", "Score: 0", 80, TextAlignmentOptions.Center);
        Place(newRecordScoreText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(860, 110));
        CloneButton(restartButton, newRecordDialog.transform, "OkButton", "OK", new Vector2(0, -160), CloseNewRecordDialog);

        // El diàleg ha de quedar per sobre de tot.
        newRecordDialog.transform.SetAsLastSibling();
    }

    TextMeshProUGUI CloneText(Transform parent, string name, string text, float size, TextAlignmentOptions align)
    {
        var t = Instantiate(scoreText, parent);
        t.name = name;
        t.SetText(text);
        StyleText(t, size, align);
        return t;
    }

    static void StyleText(TextMeshProUGUI t, float size, TextAlignmentOptions align)
    {
        t.enableAutoSizing = false;
        t.fontSize = size;
        t.alignment = align;
        t.margin = Vector4.zero;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false; // els textos no han de bloquejar els tocs
    }

    static void CloneButton(Button template, Transform parent, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var b = Instantiate(template, parent);
        b.name = name;
        b.onClick = new Button.ButtonClickedEvent(); // treu la crida persistent a RestartGame
        b.onClick.AddListener(onClick);
        b.GetComponentInChildren<TextMeshProUGUI>(true).SetText(label);
        Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), pos, ((RectTransform)template.transform).sizeDelta);
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }
}
