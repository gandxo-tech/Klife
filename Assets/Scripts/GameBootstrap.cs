using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Construit toute la scène au démarrage (caméra, sol, joueur, HUD).
/// La scène Unity ne contient donc qu'un seul GameObject : ce script.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    public static GameBootstrap Instance { get; private set; }

    // Matériau par défaut des primitives, utilisé comme base pour toutes les teintes.
    // On évite Shader.Find, qui peut échouer dans un build si le shader n'est pas inclus.
    private static Material baseMaterial;

    private static Material cachedPlayerMaterial;
    private static Material cachedLaneMaterial;

    public PlayerController Player { get; private set; }

    void Awake()
    {
        Instance = this;

        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        BuildLighting();
        BuildWorld();
        BuildStripes();
        BuildPlayer();
        BuildSpawner();
        BuildUi();
    }

    // ------------------------------------------------------------------ rendu

    /// <summary>Duplique le matériau de base et le teinte.</summary>
    public static Material Tinted(Color color)
    {
        Material material = null;

        if (baseMaterial != null)
            material = new Material(baseMaterial);
        else
        {
            Shader fallback = Shader.Find("Sprites/Default");
            if (fallback != null) material = new Material(fallback);
        }

        if (material == null) return null;

        material.color = color;
        return material;
    }

    /// <summary>Teinte le renderer d'un GameObject (le matériau de base est capturé au premier appel).</summary>
    private static void Paint(GameObject target, Color color)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null) return;

        if (baseMaterial == null) baseMaterial = renderer.sharedMaterial;

        Material material = Tinted(color);
        if (material != null) renderer.sharedMaterial = material;
    }

    private void BuildLighting()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        camera.transform.position = new Vector3(0f, 5.6f, -8.5f);
        camera.transform.rotation = Quaternion.Euler(16f, 0f, 0f);
        camera.fieldOfView = 62f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.09f, 0.11f, 0.18f);
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 260f;

        if (FindObjectOfType<Light>() == null)
        {
            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.86f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.09f, 0.11f, 0.18f);
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 150f;
        RenderSettings.ambientLight = new Color(0.34f, 0.36f, 0.44f);
    }

    private void BuildWorld()
    {
        // Route
        GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
        road.name = "Road";
        road.transform.position = new Vector3(0f, -0.25f, 100f);
        road.transform.localScale = new Vector3(10f, 0.5f, 320f);
        Paint(road, new Color(0.16f, 0.17f, 0.21f));
        Destroy(road.GetComponent<Collider>());

        if (cachedLaneMaterial == null)
            cachedLaneMaterial = Tinted(new Color(0.85f, 0.86f, 0.6f));

        // Trottoirs
        for (int i = 0; i < 2; i++)
        {
            GameObject sidewalk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sidewalk.name = "Sidewalk";
            sidewalk.transform.position = new Vector3((i == 0 ? -5.7f : 5.7f), 0.15f, 100f);
            sidewalk.transform.localScale = new Vector3(1.4f, 0.8f, 320f);
            Paint(sidewalk, new Color(0.26f, 0.29f, 0.36f));
            Destroy(sidewalk.GetComponent<Collider>());
        }
    }

    private void BuildStripes()
    {
        GameObject stripesObject = new GameObject("RoadStripes");
        RoadStripes stripes = stripesObject.AddComponent<RoadStripes>();
        stripes.material = cachedLaneMaterial != null ? cachedLaneMaterial : Tinted(new Color(0.85f, 0.86f, 0.6f));
        stripes.speed = 9f;
    }

    private void BuildPlayer()
    {
        GameObject playerObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        playerObject.name = "Player";
        playerObject.transform.position = new Vector3(0f, 1f, 0f);
        Paint(playerObject, new Color(0.18f, 0.78f, 0.75f));

        // Aucun collider ni Rigidbody : les collisions sont calculées dans PlayerController.
        Collider collider = playerObject.GetComponent<Collider>();
        if (collider != null) Destroy(collider);

        Player = playerObject.AddComponent<PlayerController>();
    }

    private void BuildSpawner()
    {
        GameObject spawnerObject = new GameObject("ObstacleSpawner");
        spawnerObject.AddComponent<ObstacleSpawner>();
    }

    // -------------------------------------------------------------------- HUD

    private void BuildUi()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform));
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Score (haut de l'écran)
        Text scoreText = CreateText(canvasObject.transform, "ScoreText", font, "Score 0", 64, TextAnchor.UpperLeft);
        RectTransform scoreRect = scoreText.rectTransform;
        scoreRect.anchorMin = new Vector2(0f, 1f);
        scoreRect.anchorMax = new Vector2(1f, 1f);
        scoreRect.pivot = new Vector2(0.5f, 1f);
        scoreRect.anchoredPosition = new Vector2(0f, -40f);
        scoreRect.sizeDelta = new Vector2(-80f, 100f);
        scoreText.color = Color.white;

        // Panneau de fin de partie
        GameObject panel = new GameObject("GameOverPanel", typeof(RectTransform));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.04f, 0.05f, 0.09f, 0.88f);

        Text title = CreateText(panel.transform, "Title", font, "Partie terminée", 96, TextAnchor.MiddleCenter);
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0.62f);
        titleRect.anchorMax = new Vector2(1f, 0.78f);
        titleRect.sizeDelta = Vector2.zero;
        titleRect.anchoredPosition = Vector2.zero;
        title.color = new Color(0.18f, 0.78f, 0.75f);

        Text best = CreateText(panel.transform, "HighScore", font, "Meilleur score : 0", 56, TextAnchor.MiddleCenter);
        RectTransform bestRect = best.rectTransform;
        bestRect.anchorMin = new Vector2(0f, 0.52f);
        bestRect.anchorMax = new Vector2(1f, 0.62f);
        bestRect.sizeDelta = Vector2.zero;
        bestRect.anchoredPosition = Vector2.zero;
        best.color = Color.white;

        Button restartButton = CreateButton(panel.transform, "RestartButton", font, "Rejouer",
            new Vector2(0f, 0.36f), new Vector2(1f, 0.44f), new Color(0.18f, 0.78f, 0.4f));

        Button quitButton = CreateButton(panel.transform, "QuitButton", font, "Quitter",
            new Vector2(0f, 0.24f), new Vector2(1f, 0.32f), new Color(0.45f, 0.45f, 0.5f));

        // Manager
        GameObject managerObject = new GameObject("GameManager");
        GameManager manager = managerObject.AddComponent<GameManager>();
        manager.scoreText = scoreText;
        manager.highScoreText = best;
        manager.gameOverPanel = panel;
        manager.player = Player;

        restartButton.onClick.AddListener(manager.Restart);
        quitButton.onClick.AddListener(manager.Quit);

        panel.SetActive(false);
    }

    private static Text CreateText(Transform parent, string name, Font font, string content, int size, TextAnchor anchor)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, Font font, string label,
        Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = new Vector2(200f, 0f);
        rect.offsetMax = new Vector2(-200f, 0f);

        Image image = buttonObject.AddComponent<Image>();
        image.color = color;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;

        Text text = CreateText(buttonObject.transform, "Label", font, label, 60, TextAnchor.MiddleCenter);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        text.color = Color.white;

        return button;
    }
}
