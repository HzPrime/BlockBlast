
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Board : MonoBehaviour
{
    [Header("Board")]
    public int width = 8;
    public int height = 8;
    public float cellSize = 1f;
    public float cellGap = 0.08f;
    public float boardHeight = 0.5f;

    [Header("Board Cell Appearance")]
    [Range(0f, 1f)]
    [Tooltip("Boþ board karelerinin koyuluk oraný.")]
    public float boardCellWhiteMix = 0.82f;

    [Header("Responsive Camera")]
    public bool autoFitOrthographicCamera = true;
    public Camera gameplayCamera;
    [Min(0f)] public float cameraHorizontalPadding = 0.30f;
    [Min(0f)] public float cameraVerticalPadding = 0.35f;
    [Min(0f)] public float spawnAreaPadding = 0.20f;

    [Header("Camera Screen Profiles")]
    public bool useCameraScreenProfiles = true;

    [System.Serializable]
    public class CameraScreenProfile
    {
        public string profileName = "9:16";
        [Min(0.1f)] public float orthographicSize = 7.7f;
        [Min(0f)] public float horizontalPadding = 0.30f;
        [Min(0f)] public float verticalPadding = 0.35f;
        public Vector2 cameraOffset = Vector2.zero;
    }

    public CameraScreenProfile profile16x9 = new CameraScreenProfile
    {
        profileName = "9:16",
        orthographicSize = 7.7f
    };

    public CameraScreenProfile profile18x9 = new CameraScreenProfile
    {
        profileName = "9:18",
        orthographicSize = 8.6f
    };

    public CameraScreenProfile profile20x9 = new CameraScreenProfile
    {
        profileName = "9:20",
        orthographicSize = 9.5f
    };

    private int lastCameraScreenWidth = -1;
    private int lastCameraScreenHeight = -1;

    [Header("Background Images")]
    public Image fullScreenBackground;
    public Image darkAreaBackground;

    [Header("Background Transparency")]
    [Range(0f, 1f)] public float fullBackgroundAlpha = 0.055f;
    [Range(0f, 1f)] public float darkBackgroundAlpha = 0.14f;

    [Header("Score")]
    public int score = 0;
    public TMP_Text scoreText;
    public TMP_Text maxScoreText;

    private const string MaxScoreKey = "BLOKLARI_CORTLAT_MAX_SCORE";
    private const float ForcedBoardDarkness = 0.82f;

    private int maxScore = 0;

    private bool[,] occupied;
    private BlockPiece[,] placedPieces;

    private Color themeColor;
    private Color lightBoardColor;
    private Color darkFrameColor;

    private Material boardCellMaterial;

    private int totalPlacedBlocks = 0;
    private int nextThemeAt = 50;

    private GameManager gameManager;

    private int comboCount = 0;
    private float comboTimer = 0f;
    private const float comboWindow = 2f;

    private readonly Color[] normalThemes =
    {
        new Color(0.10f, 0.55f, 1.00f),
        new Color(0.10f, 0.85f, 0.35f),
        new Color(1.00f, 0.25f, 0.25f),
        new Color(1.00f, 0.65f, 0.10f),
        new Color(0.70f, 0.25f, 1.00f),
        new Color(0.10f, 0.80f, 0.80f),
        new Color(1.00f, 0.25f, 0.65f),
        new Color(0.45f, 0.45f, 0.50f)
    };

    public Color ThemeColor => themeColor;
    public Color BoardColor => lightBoardColor;
    public Color FrameColor => darkFrameColor;

    private CameraScreenProfile activeCameraProfile;

    private void Awake()
    {
        boardCellWhiteMix = ForcedBoardDarkness;

        occupied = new bool[width, height];
        placedPieces = new BlockPiece[width, height];

        gameManager = FindFirstObjectByType<GameManager>();

        maxScore = PlayerPrefs.GetInt(MaxScoreKey, 0);

        SetRandomTheme();
        UpdateMaxScoreText();
    }

    private void Start()
    {
        CreateBoard();
        ApplyBoardColors();
        ApplyBackgroundColors();
        UpdateScoreText();

        if (gameplayCamera == null)
            gameplayCamera = Camera.main;

        UpdateResponsiveCamera(true);
    }

    private void Update()
    {
        if (autoFitOrthographicCamera &&
            (Screen.width != lastCameraScreenWidth ||
             Screen.height != lastCameraScreenHeight))
        {
            UpdateResponsiveCamera(true);
        }

        if (comboCount > 0)
        {
            comboTimer -= Time.deltaTime;

            if (comboTimer <= 0f)
            {
                comboCount = 0;
                comboTimer = 0f;
            }
        }
    }

    private CameraScreenProfile GetActiveCameraProfile()
    {
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);

        if (aspect <= 0.475f)
            return profile20x9;

        if (aspect <= 0.53125f)
            return profile18x9;

        return profile16x9;
    }

    private void UpdateResponsiveCamera(bool force)
    {
        if (!autoFitOrthographicCamera)
            return;

        if (gameplayCamera == null)
            gameplayCamera = Camera.main;

        if (gameplayCamera == null ||
            !gameplayCamera.orthographic ||
            Screen.width <= 0 ||
            Screen.height <= 0)
            return;

        if (!force &&
            Screen.width == lastCameraScreenWidth &&
            Screen.height == lastCameraScreenHeight)
            return;

        lastCameraScreenWidth = Screen.width;
        lastCameraScreenHeight = Screen.height;

        activeCameraProfile = useCameraScreenProfiles
            ? GetActiveCameraProfile()
            : null;

        if (activeCameraProfile != null)
        {
            gameplayCamera.orthographicSize =
                Mathf.Max(0.1f, activeCameraProfile.orthographicSize);

            Vector3 profilePosition = gameplayCamera.transform.position;
            profilePosition.x = activeCameraProfile.cameraOffset.x;
            profilePosition.y = activeCameraProfile.cameraOffset.y;
            gameplayCamera.transform.position = profilePosition;

            cameraHorizontalPadding = activeCameraProfile.horizontalPadding;
            cameraVerticalPadding = activeCameraProfile.verticalPadding;

            return;
        }

        float boardHalfWidth = width * cellSize * 0.5f;
        float boardHalfHeight = height * cellSize * 0.5f;

        float minX = -boardHalfWidth;
        float maxX = boardHalfWidth;
        float minY = boardHeight - boardHalfHeight;
        float maxY = boardHeight + boardHalfHeight;

        GameManager manager = FindFirstObjectByType<GameManager>();

        if (manager != null)
        {
            float blockCellSize = 1f;
            float blockGap = 0.08f;
            float blockPreviewScale = 0.58f;

            Block blockTemplate = FindFirstObjectByType<Block>();

            if (blockTemplate != null)
            {
                blockCellSize = Mathf.Max(0.01f, blockTemplate.cellSize);
                blockGap = Mathf.Max(0f, blockTemplate.gap);
                blockPreviewScale = Mathf.Max(0.01f, blockTemplate.previewScale);
            }

            float maxSpawnBlockExtent =
                3f * (blockCellSize + blockGap) * blockPreviewScale * 0.5f;

            float spawnPadding = maxSpawnBlockExtent + spawnAreaPadding;

            float[] spawnPositions = manager.spawnX;

            if (spawnPositions != null && spawnPositions.Length > 0)
            {
                for (int i = 0; i < spawnPositions.Length; i++)
                {
                    minX = Mathf.Min(minX, spawnPositions[i] - spawnPadding);
                    maxX = Mathf.Max(maxX, spawnPositions[i] + spawnPadding);
                }
            }

            minY = Mathf.Min(minY, manager.spawnY - spawnPadding);
            maxY = Mathf.Max(maxY, manager.spawnY + spawnPadding);
        }

        float requiredWorldWidth =
            (maxX - minX) + cameraHorizontalPadding * 2f;

        float requiredWorldHeight =
            (maxY - minY) + cameraVerticalPadding * 2f;

        float aspectRatio = (float)Screen.width / Screen.height;

        float sizeForHeight = requiredWorldHeight * 0.5f;
        float sizeForWidth = requiredWorldWidth / (2f * aspectRatio);

        gameplayCamera.orthographicSize =
            Mathf.Max(sizeForHeight, sizeForWidth);

        Vector3 cameraPosition = gameplayCamera.transform.position;
        cameraPosition.x = (minX + maxX) * 0.5f;
        cameraPosition.y = (minY + maxY) * 0.5f;
        gameplayCamera.transform.position = cameraPosition;
    }

    private void CreateBoardCellMaterial()
    {
        if (boardCellMaterial != null)
            return;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");

        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        if (shader != null)
        {
            boardCellMaterial = new Material(shader);
            boardCellMaterial.name = "BoardCell_Unlit_Material";
            SetRendererColor(boardCellMaterial, lightBoardColor);
        }
    }

    private void CreateBoard()
    {
        CreateBoardCellMaterial();

        // Hücreler arasýndaki boþluk gerçek dünya birimi olarak hesaplanýr.
        float safeCellSize = Mathf.Max(0.01f, cellSize);
        float safeGap = Mathf.Clamp(cellGap, 0f, safeCellSize * 0.95f);

        float actualCellSize = safeCellSize - safeGap;

        // Board nesnesinin Scale deðerini hesaba kat.
        Vector3 parentScale = transform.lossyScale;

        float scaleX = Mathf.Abs(parentScale.x) > 0.0001f
            ? actualCellSize / Mathf.Abs(parentScale.x)
            : actualCellSize;

        float scaleY = Mathf.Abs(parentScale.y) > 0.0001f
            ? actualCellSize / Mathf.Abs(parentScale.y)
            : actualCellSize;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                GameObject cell =
                    GameObject.CreatePrimitive(PrimitiveType.Quad);

                cell.name = $"Cell_{x}_{y}";

                // Dünya konumunu koruyarak Board altýna al.
                cell.transform.SetParent(transform, true);

                cell.transform.position = new Vector3(
                    GetCellWorldX(x),
                    GetCellWorldY(y),
                    0.5f);

                // Parent Scale'den baðýmsýz gerçek dünya boyutu.
                cell.transform.localScale = new Vector3(
                    scaleX,
                    scaleY,
                    1f);

                Renderer renderer = cell.GetComponent<Renderer>();

                if (renderer != null)
                {
                    if (boardCellMaterial != null)
                        renderer.sharedMaterial = boardCellMaterial;

                    SetRendererColor(renderer, lightBoardColor);
                }

                Collider collider = cell.GetComponent<Collider>();

                if (collider != null)
                    Destroy(collider);
            }
        }

        ApplyBoardColors();
    }

    public float GetCellWorldX(int x)
    {
        float totalWidth = width * cellSize;

        return -totalWidth / 2f +
               cellSize / 2f +
               x * cellSize;
    }

    public float GetCellWorldY(int y)
    {
        float totalHeight = height * cellSize;

        return -totalHeight / 2f +
               cellSize / 2f +
               y * cellSize +
               boardHeight;
    }

    public Vector3 GetWorldPosition(int x, int y)
    {
        return new Vector3(
            GetCellWorldX(x),
            GetCellWorldY(y),
            -0.1f);
    }

    private void UpdateScoreText()
    {
        if (scoreText != null)
            scoreText.text = score.ToString();

        UpdateMaxScore();
    }

    private void UpdateMaxScore()
    {
        if (score > maxScore)
        {
            maxScore = score;

            PlayerPrefs.SetInt(MaxScoreKey, maxScore);
            PlayerPrefs.Save();
        }

        UpdateMaxScoreText();
    }

    private void UpdateMaxScoreText()
    {
        if (maxScoreText != null)
            maxScoreText.text = maxScore.ToString();
    }

    private void SetRendererColor(Material material, Color color)
    {
        if (material == null)
            return;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);

        material.color = color;
    }

    private void SetRendererColor(Renderer renderer, Color color)
    {
        if (renderer == null)
            return;

        Material material = renderer.material;

        if (material == null)
            return;

        SetRendererColor(material, color);
    }

    public bool IsOccupied(int x, int y)
    {
        if (x < 0 || x >= width || y < 0 || y >= height)
            return true;

        return occupied[x, y];
    }

    public bool CanPlaceShape(
        int shapeType,
        Vector2Int[] cells,
        int startX,
        int startY)
    {
        if (cells == null || cells.Length == 0)
            return false;

        for (int i = 0; i < cells.Length; i++)
        {
            int x = startX + cells[i].x;
            int y = startY + cells[i].y;

            if (x < 0 || x >= width || y < 0 || y >= height)
                return false;

            if (occupied[x, y])
                return false;
        }

        return true;
    }

    public bool HasAnyPlacement(Vector2Int[] cells)
    {
        if (cells == null || cells.Length == 0)
            return false;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (CanPlaceShape(0, cells, x, y))
                    return true;
            }
        }

        return false;
    }

    public bool HasAnyPlacement(int shapeType, Vector2Int[] cells)
    {
        return HasAnyPlacement(cells);
    }

    public void PlacePiece(BlockPiece piece, int x, int y)
    {
        if (piece == null ||
            x < 0 || x >= width ||
            y < 0 || y >= height)
            return;

        occupied[x, y] = true;
        placedPieces[x, y] = piece;
    }

    public void AddPlacedBlockScore(Block block)
    {
        if (block == null)
            return;

        totalPlacedBlocks++;

        CreateScorePopups(block);

        while (totalPlacedBlocks >= nextThemeAt)
        {
            nextThemeAt += 50;
            SetRandomTheme();
        }
    }

    private void CreateScorePopups(Block block)
    {
        if (block == null || scoreText == null)
            return;

        Canvas canvas = scoreText.GetComponentInParent<Canvas>();

        if (canvas == null)
            return;

        Transform[] children =
            block.GetComponentsInChildren<Transform>();

        List<Transform> blockPieces =
            new List<Transform>();

        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != block.transform &&
                children[i].name == "BlockPiece")
            {
                blockPieces.Add(children[i]);
            }
        }

        for (int i = 0; i < blockPieces.Count; i++)
        {
            Transform source = blockPieces[i];

            GameObject popupObject = new GameObject("+1");

            popupObject.transform.SetParent(
                canvas.transform,
                false);

            RectTransform popupRect =
                popupObject.AddComponent<RectTransform>();

            TextMeshProUGUI text =
                popupObject.AddComponent<TextMeshProUGUI>();

            text.text = "+1";
            text.fontSize = 30f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.black;
            text.outlineWidth = 0.20f;
            text.outlineColor = Color.white;

            Camera camera = Camera.main;

            if (camera == null)
            {
                Destroy(popupObject);
                continue;
            }

            Vector3 screenPosition =
                camera.WorldToScreenPoint(source.position);

            RectTransform canvasRect =
                canvas.transform as RectTransform;

            Camera canvasCamera =
                canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : canvas.worldCamera;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPosition,
                canvasCamera,
                out Vector2 localPosition);

            popupRect.anchoredPosition = localPosition;
            popupRect.localScale = Vector3.one;

            ScorePopup popup =
                popupObject.AddComponent<ScorePopup>();

            popup.Setup(this, scoreText.rectTransform);
        }
    }

    public void AddAnimatedScore()
    {
        score++;

        UpdateScoreText();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayScoreTick();
    }

    public void CheckAndClearLines()
    {
        List<int> fullRows = new List<int>();
        List<int> fullColumns = new List<int>();

        for (int y = 0; y < height; y++)
        {
            bool full = true;

            for (int x = 0; x < width; x++)
            {
                if (!occupied[x, y])
                {
                    full = false;
                    break;
                }
            }

            if (full)
                fullRows.Add(y);
        }

        for (int x = 0; x < width; x++)
        {
            bool full = true;

            for (int y = 0; y < height; y++)
            {
                if (!occupied[x, y])
                {
                    full = false;
                    break;
                }
            }

            if (full)
                fullColumns.Add(x);
        }

        int totalLines =
            fullRows.Count + fullColumns.Count;

        if (totalLines == 0)
            return;

        HashSet<BlockPiece> piecesToDestroy =
            new HashSet<BlockPiece>();

        for (int i = 0; i < fullRows.Count; i++)
        {
            int y = fullRows[i];

            for (int x = 0; x < width; x++)
            {
                if (placedPieces[x, y] != null)
                    piecesToDestroy.Add(placedPieces[x, y]);
            }
        }

        for (int i = 0; i < fullColumns.Count; i++)
        {
            int x = fullColumns[i];

            for (int y = 0; y < height; y++)
            {
                if (placedPieces[x, y] != null)
                    piecesToDestroy.Add(placedPieces[x, y]);
            }
        }

        foreach (BlockPiece piece in piecesToDestroy)
        {
            if (piece != null)
                Destroy(piece.gameObject);
        }

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (!fullRows.Contains(y) &&
                    !fullColumns.Contains(x))
                    continue;

                occupied[x, y] = false;
                placedPieces[x, y] = null;
            }
        }

        score += totalLines * 10;

        UpdateScoreText();
        PlayLineClearSounds(totalLines);

        if (gameManager != null)
            gameManager.RegisterLineClear();
    }

    private void PlayLineClearSounds(int clearedLineCount)
    {
        if (AudioManager.Instance == null)
            return;

        if (comboCount > 0)
            comboCount++;
        else
            comboCount = 1;

        comboTimer = comboWindow;

        if (comboCount >= 2)
            AudioManager.Instance.PlayCombo();
        else if (clearedLineCount >= 2)
            AudioManager.Instance.PlayMultiLineClear();
        else
            AudioManager.Instance.PlayLineClear();
    }

    public void ResetCombo()
    {
        comboCount = 0;
        comboTimer = 0f;
    }

    public bool IsBoardCompletelyEmpty()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (occupied[x, y])
                    return false;
            }
        }

        return true;
    }

    public bool[,] GetBoardStateCopy()
    {
        bool[,] copy = new bool[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
                copy[x, y] = occupied[x, y];
        }

        return copy;
    }

    public int CountPossiblePlacements(Vector2Int[] cells)
    {
        int count = 0;

        if (cells == null || cells.Length == 0)
            return 0;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (CanPlaceShape(0, cells, x, y))
                    count++;
            }
        }

        return count;
    }

    public void SetRandomTheme()
    {
        int index = Random.Range(0, normalThemes.Length + 2);

        if (index >= normalThemes.Length)
            themeColor = new Color(0.55f, 0.25f, 0.90f);
        else
            themeColor = normalThemes[index];

        boardCellWhiteMix = ForcedBoardDarkness;

        lightBoardColor = Color.Lerp(
            themeColor,
            Color.black,
            boardCellWhiteMix);

        darkFrameColor = Color.Lerp(
            themeColor,
            Color.black,
            0.65f);

        if (boardCellMaterial != null)
            SetRendererColor(boardCellMaterial, lightBoardColor);

        ApplyBoardColors();
        ApplyBackgroundColors();
    }

    private void ApplyBoardColors()
    {
        Renderer[] renderers =
            GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];

            if (renderer == null)
                continue;

            string objectName = renderer.gameObject.name;

            if (objectName.StartsWith("Cell_"))
            {
                if (boardCellMaterial != null)
                {
                    renderer.sharedMaterial = boardCellMaterial;
                    SetRendererColor(boardCellMaterial, lightBoardColor);
                }
                else
                {
                    SetRendererColor(renderer, lightBoardColor);
                }

                continue;
            }

            if (objectName.Contains("Frame") ||
                objectName.Contains("frame") ||
                objectName == "Left" ||
                objectName == "Right" ||
                objectName == "Top" ||
                objectName == "Bottom")
            {
                SetRendererColor(renderer, darkFrameColor);
            }
        }
    }

    private void ApplyBackgroundColors()
    {
        if (fullScreenBackground != null)
        {
            Color fullColor = themeColor;
            fullColor.a = fullBackgroundAlpha;

            fullScreenBackground.color = fullColor;
        }

        if (darkAreaBackground != null)
        {
            Color darkColor = Color.Lerp(
                themeColor,
                Color.black,
                0.16f);

            darkColor.a = darkBackgroundAlpha;

            darkAreaBackground.color = darkColor;
        }
    }

    private void OnDestroy()
    {
        if (boardCellMaterial != null)
            Destroy(boardCellMaterial);
    }
}
