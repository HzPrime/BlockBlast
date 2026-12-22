
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Block : MonoBehaviour
{
    [Header("Block")]
    public Color blockColor = Color.blue;
    public float cellSize = 1f;
    public float gap = 0.08f;

    [Header("Preview")]
    [Range(0.1f, 2f)]
    public float previewScale = 1f;

    [Range(0.1f, 2f)]
    public float normalScale = 1.2f;

    [Header("Preview Screen Profiles")]
    public bool usePreviewScreenProfiles = false;

    [System.Serializable]
    public class PreviewScreenProfile
    {
        public string profileName = "9:16";

        [Range(0.1f, 2f)]
        public float previewScale = 1f;
    }

    public PreviewScreenProfile profile16x9 = new PreviewScreenProfile
    {
        profileName = "9:16",
        previewScale = 1f
    };

    public PreviewScreenProfile profile18x9 = new PreviewScreenProfile
    {
        profileName = "9:18",
        previewScale = 1f
    };

    public PreviewScreenProfile profile20x9 = new PreviewScreenProfile
    {
        profileName = "9:20",
        previewScale = 1f
    };

    [Header("Shape")]
    [Range(0, 18)]
    public int shapeType = 0;

    [Header("Effects")]
    public float pickupScale = 1f;
    public float pickupDuration = 0.10f;
    public float placePopScale = 1.08f;
    public float placeDuration = 0.16f;
    public float invalidShakeAmount = 0.10f;

    [Header("FACE SYSTEM")]
    public Sprite normalFace;
    public Sprite holdingFace;
    public Sprite placedFace;
    public Sprite adjacentFace;

    [Header("Rastgele Yüz Seçenekleri")]
    public Sprite[] normalFaces;
    public Sprite[] holdingFaces;
    public Sprite[] placedFaces;
    public Sprite[] adjacentFaces;

    [Range(0.1f, 2f)]
    public float faceScale = 0.82f;

    public int faceSortingOrder = 101;
    public bool diagonalCountsAsAdjacent = false;

    private Board board;
    private GameManager gameManager;

    private bool isDragging;
    private bool isPlaced;

    private Vector3 dragOffset;
    private Vector3 originalPosition;

    private BoxCollider blockCollider;
    private Coroutine scaleCoroutine;
    private Coroutine shakeCoroutine;

    private static Sprite whiteSprite;
    private static Block activeDragBlock;

    private static Sprite cachedNormalFace;
    private static Sprite cachedHoldingFace;
    private static Sprite cachedPlacedFace;
    private static Sprite cachedAdjacentFace;
    private static bool faceCacheReady;

    private float previewBaseScale = 1f;

    private static readonly Vector2Int[][] shapes =
    {
        new Vector2Int[] { new Vector2Int(0, 0) },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(0, 1)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(2, 0)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, 2)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(2, 0),
            new Vector2Int(0, 1),
            new Vector2Int(1, 1),
            new Vector2Int(2, 1),
            new Vector2Int(0, 2),
            new Vector2Int(1, 2),
            new Vector2Int(2, 2)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(2, 0),
            new Vector2Int(0, 1),
            new Vector2Int(1, 1),
            new Vector2Int(2, 1)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, 2),
            new Vector2Int(1, 0),
            new Vector2Int(1, 1),
            new Vector2Int(1, 2)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(0, 1),
            new Vector2Int(1, 0)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(0, 1),
            new Vector2Int(1, 1)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(1, 1)
        },

        new Vector2Int[] {
            new Vector2Int(1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(1, 1)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, 2),
            new Vector2Int(1, 0)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(2, 0),
            new Vector2Int(2, 1)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, 2),
            new Vector2Int(1, 2)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(2, 0),
            new Vector2Int(2, 1)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(1, 1)
        },

        new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(1, 1),
            new Vector2Int(0, 2),
            new Vector2Int(1, 2)
        }
    };

    public static int ShapeCount
    {
        get { return shapes.Length; }
    }

    public static Vector2Int[] GetShapeCellsForIndex(int index)
    {
        if (index < 0 || index >= shapes.Length)
            return shapes[0];

        return shapes[index];
    }

    public Vector2Int[] GetShapeCells()
    {
        return GetShapeCellsForIndex(shapeType);
    }

    public int GetCellCount()
    {
        return GetShapeCells().Length;
    }

    public bool IsPlaced()
    {
        return isPlaced;
    }

    private void Awake()
    {
        blockCollider = GetComponent<BoxCollider>();

        if (blockCollider == null)
            blockCollider = gameObject.AddComponent<BoxCollider>();
    }

    private void Start()
    {
        board = FindFirstObjectByType<Board>();
        gameManager = FindFirstObjectByType<GameManager>();

        if (board != null)
        {
            cellSize = board.cellSize;
            gap = board.cellGap;
        }

        ApplyPreviewScreenProfile();
        previewBaseScale = previewScale;

        ResolveFaceSprites();

        originalPosition = transform.position;

        CreateBlock();
        CenterPreviewInSlot();
        ApplyThemeColor();

        transform.localScale = Vector3.one * previewBaseScale;

        UpdateCollider();
        UpdateAllFaces();
    }

    private void ApplyPreviewScreenProfile()
    {
        if (!usePreviewScreenProfiles)
            return;

        float aspect = (float)Screen.width /
                       Mathf.Max(1, Screen.height);

        if (aspect <= 0.475f)
            previewScale = profile20x9.previewScale;
        else if (aspect <= 0.53125f)
            previewScale = profile18x9.previewScale;
        else
            previewScale = profile16x9.previewScale;
    }

    private void ResolveFaceSprites()
    {
        normalFace = PickFace(normalFaces, normalFace);
        holdingFace = PickFace(holdingFaces, holdingFace);
        placedFace = PickFace(placedFaces, placedFace);
        adjacentFace = PickFace(adjacentFaces, adjacentFace);

        if (normalFace == null) normalFace = cachedNormalFace;
        if (holdingFace == null) holdingFace = cachedHoldingFace;
        if (placedFace == null) placedFace = cachedPlacedFace;
        if (adjacentFace == null) adjacentFace = cachedAdjacentFace;

        if (normalFace != null) cachedNormalFace = normalFace;
        if (holdingFace != null) cachedHoldingFace = holdingFace;
        if (placedFace != null) cachedPlacedFace = placedFace;
        if (adjacentFace != null) cachedAdjacentFace = adjacentFace;

        faceCacheReady =
            cachedNormalFace != null ||
            cachedHoldingFace != null ||
            cachedPlacedFace != null ||
            cachedAdjacentFace != null;

        if (!faceCacheReady)
        {
            Block[] existingBlocks =
                FindObjectsByType<Block>(FindObjectsSortMode.None);

            for (int i = 0; i < existingBlocks.Length; i++)
            {
                Block other = existingBlocks[i];

                if (other == null || other == this)
                    continue;

                if (other.normalFace == null &&
                    other.holdingFace == null &&
                    other.placedFace == null &&
                    other.adjacentFace == null &&
                    !HasAnyFaces(other.normalFaces) &&
                    !HasAnyFaces(other.holdingFaces) &&
                    !HasAnyFaces(other.placedFaces) &&
                    !HasAnyFaces(other.adjacentFaces))
                    continue;

                normalFace = PickFace(other.normalFaces, other.normalFace);
                holdingFace = PickFace(other.holdingFaces, other.holdingFace);
                placedFace = PickFace(other.placedFaces, other.placedFace);
                adjacentFace = PickFace(other.adjacentFaces, other.adjacentFace);

                if (normalFace != null) cachedNormalFace = normalFace;
                if (holdingFace != null) cachedHoldingFace = holdingFace;
                if (placedFace != null) cachedPlacedFace = placedFace;
                if (adjacentFace != null) cachedAdjacentFace = adjacentFace;

                faceCacheReady = true;
                break;
            }
        }
    }

    private Sprite PickFace(Sprite[] options, Sprite fallback)
    {
        if (options != null && options.Length > 0)
        {
            int validCount = 0;

            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] != null)
                    validCount++;
            }

            if (validCount > 0)
            {
                int selected = Random.Range(0, validCount);

                for (int i = 0; i < options.Length; i++)
                {
                    if (options[i] == null)
                        continue;

                    if (selected == 0)
                        return options[i];

                    selected--;
                }
            }
        }

        return fallback;
    }

    private bool HasAnyFaces(Sprite[] options)
    {
        if (options == null)
            return false;

        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] != null)
                return true;
        }

        return false;
    }

    private Sprite GetWhiteSprite()
    {
        if (whiteSprite != null)
            return whiteSprite;

        const int textureSize = 128;
        const float cornerRadius = 19f;

        Texture2D texture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false);

        texture.name = "RoundedBlockTexture";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[textureSize * textureSize];

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;

                float cx = Mathf.Clamp(px, cornerRadius, textureSize - cornerRadius);
                float cy = Mathf.Clamp(py, cornerRadius, textureSize - cornerRadius);

                float distance = Vector2.Distance(
                    new Vector2(px, py),
                    new Vector2(cx, cy));

                float alpha = 1f - Mathf.Clamp01(
                    distance - cornerRadius + 0.5f);

                if (px < cornerRadius && py < cornerRadius)
                    alpha = 1f - Mathf.Clamp01(
                        Vector2.Distance(
                            new Vector2(px, py),
                            new Vector2(cornerRadius, cornerRadius))
                        - cornerRadius + 0.5f);

                else if (px < cornerRadius && py > textureSize - cornerRadius)
                    alpha = 1f - Mathf.Clamp01(
                        Vector2.Distance(
                            new Vector2(px, py),
                            new Vector2(cornerRadius, textureSize - cornerRadius))
                        - cornerRadius + 0.5f);

                else if (px > textureSize - cornerRadius && py < cornerRadius)
                    alpha = 1f - Mathf.Clamp01(
                        Vector2.Distance(
                            new Vector2(px, py),
                            new Vector2(textureSize - cornerRadius, cornerRadius))
                        - cornerRadius + 0.5f);

                else if (px > textureSize - cornerRadius && py > textureSize - cornerRadius)
                    alpha = 1f - Mathf.Clamp01(
                        Vector2.Distance(
                            new Vector2(px, py),
                            new Vector2(textureSize - cornerRadius, textureSize - cornerRadius))
                        - cornerRadius + 0.5f);

                float verticalLight = Mathf.Lerp(
                    0.91f,
                    1.04f,
                    py / textureSize);

                float edgeShade = Mathf.Lerp(
                    0.88f,
                    1f,
                    Mathf.Clamp01(
                        Mathf.Min(px, py, textureSize - px, textureSize - py) / 13f));

                float highlight =
                    (py > textureSize * 0.78f &&
                     px > textureSize * 0.18f &&
                     px < textureSize * 0.82f)
                    ? 0.035f
                    : 0f;

                float shade = Mathf.Clamp01(verticalLight * edgeShade + highlight);

                pixels[y * textureSize + x] =
                    new Color(shade, shade, shade, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);

        whiteSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, textureSize, textureSize),
            new Vector2(0.5f, 0.5f),
            textureSize);

        whiteSprite.name = "RoundedBlockSprite";

        return whiteSprite;
    }

    private void CreateBlock()
    {
        Vector2Int[] cells = GetShapeCells();

        float pieceSize = Mathf.Max(0.01f, cellSize - gap);

        for (int i = 0; i < cells.Length; i++)
        {
            GameObject piece = new GameObject("BlockPiece");

            piece.transform.SetParent(transform);

            piece.transform.localPosition = new Vector3(
                cells[i].x * (cellSize + gap),
                cells[i].y * (cellSize + gap),
                0f);

            piece.transform.localScale = new Vector3(
                pieceSize,
                pieceSize,
                1f);

            SpriteRenderer spriteRenderer =
                piece.AddComponent<SpriteRenderer>();

            spriteRenderer.sprite = GetWhiteSprite();
            spriteRenderer.color = blockColor;
            spriteRenderer.sortingOrder = 100;

            CreateFace(piece.transform);
        }
    }

    private void CreateFace(Transform piece)
    {
        GameObject face = new GameObject("Face");

        face.transform.SetParent(piece);
        face.transform.localPosition = new Vector3(0f, 0f, -0.05f);
        face.transform.localRotation = Quaternion.identity;
        face.transform.localScale = Vector3.one * faceScale;

        SpriteRenderer renderer = face.AddComponent<SpriteRenderer>();

        renderer.sprite = normalFace != null ? normalFace : cachedNormalFace;
        renderer.color = Color.white;
        renderer.sortingOrder = faceSortingOrder;
    }

    private void UpdateCollider()
    {
        if (blockCollider == null)
            return;

        Vector2Int[] cells = GetShapeCells();

        if (cells.Length == 0)
            return;

        int minX = int.MaxValue;
        int maxX = int.MinValue;
        int minY = int.MaxValue;
        int maxY = int.MinValue;

        for (int i = 0; i < cells.Length; i++)
        {
            minX = Mathf.Min(minX, cells[i].x);
            maxX = Mathf.Max(maxX, cells[i].x);
            minY = Mathf.Min(minY, cells[i].y);
            maxY = Mathf.Max(maxY, cells[i].y);
        }

        blockCollider.size = new Vector3(
            (maxX - minX + 1) * (cellSize + gap),
            (maxY - minY + 1) * (cellSize + gap),
            1f);
    }

    public void ApplyThemeColor()
    {
        if (board == null)
            board = FindFirstObjectByType<Board>();

        if (board == null)
            return;

        blockColor = board.ThemeColor;

        SpriteRenderer[] renderers =
            GetComponentsInChildren<SpriteRenderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || renderers[i].gameObject.name == "Face")
                continue;

            renderers[i].color = blockColor;
            renderers[i].sortingOrder = 100;
        }
    }

    private void CenterPreviewInSlot()
    {
        Vector2Int[] cells = GetShapeCells();

        if (cells.Length == 0)
            return;

        int minX = int.MaxValue;
        int maxX = int.MinValue;
        int minY = int.MaxValue;
        int maxY = int.MinValue;

        for (int i = 0; i < cells.Length; i++)
        {
            minX = Mathf.Min(minX, cells[i].x);
            maxX = Mathf.Max(maxX, cells[i].x);
            minY = Mathf.Min(minY, cells[i].y);
            maxY = Mathf.Max(maxY, cells[i].y);
        }

        float centerX = (minX + maxX) * 0.5f * (cellSize + gap);
        float centerY = (minY + maxY) * 0.5f * (cellSize + gap);

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);

            if (child == null || child.name != "BlockPiece")
                continue;

            child.localPosition -= new Vector3(centerX, centerY, 0f);
        }
    }

    private void Update()
    {
        if (isPlaced)
            return;

        if (activeDragBlock != null && activeDragBlock != this)
            return;

        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;

            bool touchActive =
                touch.press.isPressed ||
                touch.press.wasPressedThisFrame ||
                touch.press.wasReleasedThisFrame;

            if (touchActive)
            {
                Vector2 touchPosition = touch.position.ReadValue();

                if (touch.press.wasPressedThisFrame)
                    TryBeginDrag(touchPosition);

                if (isDragging && touch.press.isPressed)
                    UpdateDragPosition(touchPosition);

                if (isDragging && touch.press.wasReleasedThisFrame)
                    FinishDrag();

                return;
            }
        }

        if (Mouse.current == null)
            return;

        Vector2 mousePosition = Mouse.current.position.ReadValue();

        if (Mouse.current.leftButton.wasPressedThisFrame)
            TryBeginDrag(mousePosition);

        if (isDragging && Mouse.current.leftButton.isPressed)
            UpdateDragPosition(mousePosition);

        if (isDragging && Mouse.current.leftButton.wasReleasedThisFrame)
            FinishDrag();
    }

    private void TryBeginDrag(Vector2 screenPosition)
    {
        if (isPlaced || isDragging || activeDragBlock != null)
            return;

        Camera cam = Camera.main;

        if (cam == null || blockCollider == null || !blockCollider.enabled)
            return;

        Ray ray = cam.ScreenPointToRay(screenPosition);

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            100f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide);

        bool hitThisBlock = false;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider == blockCollider)
            {
                hitThisBlock = true;
                break;
            }
        }

        if (!hitThisBlock)
            return;

        Plane dragPlane = new Plane(
            Vector3.forward,
            new Vector3(0f, 0f, transform.position.z));

        if (!dragPlane.Raycast(ray, out float enter))
            return;

        Vector3 pointerWorld = ray.GetPoint(enter);

        activeDragBlock = this;
        isDragging = true;
        originalPosition = transform.position;
        dragOffset = transform.position - pointerWorld;

        SetFaceForAllPieces(holdingFace);

        if (scaleCoroutine != null)
            StopCoroutine(scaleCoroutine);

        scaleCoroutine = StartCoroutine(AnimatePickup());

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayBlockPickup();
    }

    private void OnDisable()
    {
        if (activeDragBlock == this)
            activeDragBlock = null;

        isDragging = false;
    }

    private void UpdateDragPosition(Vector2 screenPosition)
    {
        if (!isDragging || isPlaced)
            return;

        Camera cam = Camera.main;

        if (cam == null)
            return;

        Ray ray = cam.ScreenPointToRay(screenPosition);

        Plane dragPlane = new Plane(
            Vector3.forward,
            new Vector3(0f, 0f, transform.position.z));

        if (!dragPlane.Raycast(ray, out float enter))
            return;

        transform.position = ray.GetPoint(enter) + dragOffset;
    }

    private void FinishDrag()
    {
        if (!isDragging || isPlaced)
            return;

        isDragging = false;
        activeDragBlock = null;

        if (!TryPlaceOnBoard())
        {
            transform.position = originalPosition;
            SetFaceForAllPieces(normalFace);

            if (shakeCoroutine != null)
                StopCoroutine(shakeCoroutine);

            shakeCoroutine = StartCoroutine(InvalidPlacementEffect());

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayInvalidPlace();
        }
    }

    private IEnumerator AnimatePickup()
    {
        Vector3 startScale = transform.localScale;
        Vector3 targetScale = Vector3.one * normalScale * pickupScale;

        float elapsed = 0f;

        while (elapsed < pickupDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / pickupDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            transform.localScale = Vector3.Lerp(startScale, targetScale, smoothT);

            yield return null;

            if (this == null || gameObject == null)
                yield break;
        }

        if (this != null && gameObject != null)
            transform.localScale = targetScale;
    }

    private IEnumerator InvalidPlacementEffect()
    {
        Vector3 basePosition = originalPosition;

        float elapsed = 0f;
        float duration = 0.22f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float strength =
                Mathf.Sin(t * Mathf.PI * 5f) *
                (1f - t) *
                invalidShakeAmount;

            transform.position = basePosition + new Vector3(strength, 0f, 0f);

            yield return null;
        }

        if (this == null || gameObject == null)
            yield break;

        transform.position = basePosition;
        transform.localScale = Vector3.one * previewBaseScale;

        SetFaceForAllPieces(normalFace);
    }

    private IEnumerator PlacementPopEffect()
    {
        Transform[] pieces = new Transform[transform.childCount];
        int pieceCount = 0;

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);

            if (child == null || child.name != "BlockPiece")
                continue;

            pieces[pieceCount] = child;
            pieceCount++;
        }

        Vector3[] finalScales = new Vector3[pieceCount];
        Vector3[] startScales = new Vector3[pieceCount];

        for (int i = 0; i < pieceCount; i++)
        {
            if (pieces[i] == null)
                continue;

            finalScales[i] = pieces[i].localScale;
            startScales[i] = finalScales[i] * 0.94f;
            pieces[i].localScale = startScales[i];
        }

        float elapsed = 0f;
        float firstPart = placeDuration * 0.45f;

        while (elapsed < firstPart)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / firstPart);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            for (int i = 0; i < pieceCount; i++)
            {
                if (pieces[i] == null)
                    continue;

                pieces[i].localScale = Vector3.Lerp(
                    startScales[i],
                    finalScales[i] * placePopScale,
                    smoothT);
            }

            yield return null;

            if (this == null || gameObject == null)
                yield break;
        }

        elapsed = 0f;
        float secondPart = placeDuration * 0.55f;

        while (elapsed < secondPart)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / secondPart);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            for (int i = 0; i < pieceCount; i++)
            {
                if (pieces[i] == null)
                    continue;

                pieces[i].localScale = Vector3.Lerp(
                    finalScales[i] * placePopScale,
                    finalScales[i],
                    smoothT);
            }

            yield return null;

            if (this == null || gameObject == null)
                yield break;
        }

        for (int i = 0; i < pieceCount; i++)
        {
            if (pieces[i] != null)
                pieces[i].localScale = finalScales[i];
        }

        transform.localScale = Vector3.one;
        UpdateAllFaces();
    }

    private bool TryPlaceOnBoard()
    {
        if (board == null)
            board = FindFirstObjectByType<Board>();

        if (board == null)
            return false;

        Vector2Int[] cells = GetShapeCells();

        int minX = int.MaxValue;
        int maxX = int.MinValue;
        int minY = int.MaxValue;
        int maxY = int.MinValue;

        for (int i = 0; i < cells.Length; i++)
        {
            minX = Mathf.Min(minX, cells[i].x);
            maxX = Mathf.Max(maxX, cells[i].x);
            minY = Mathf.Min(minY, cells[i].y);
            maxY = Mathf.Max(maxY, cells[i].y);
        }

        Vector3 desiredPosition = transform.position;

        int bestStartX = -1;
        int bestStartY = -1;
        float bestDistance = float.MaxValue;

        for (int startY = 0; startY < board.height; startY++)
        {
            for (int startX = 0; startX < board.width; startX++)
            {
                if (startX + maxX >= board.width)
                    continue;

                if (startY + maxY >= board.height)
                    continue;

                if (!board.CanPlaceShape(shapeType, cells, startX, startY))
                    continue;

                Vector3 minCellPosition = board.GetWorldPosition(
                    startX + minX,
                    startY + minY);

                Vector3 maxCellPosition = board.GetWorldPosition(
                    startX + maxX,
                    startY + maxY);

                Vector3 candidateCenter =
                    (minCellPosition + maxCellPosition) * 0.5f;

                float distance = Vector2.Distance(
                    new Vector2(desiredPosition.x, desiredPosition.y),
                    new Vector2(candidateCenter.x, candidateCenter.y));

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestStartX = startX;
                    bestStartY = startY;
                }
            }
        }

        const float maxPlacementDistance = 1.45f;

        if (bestStartX < 0 || bestStartY < 0 ||
            bestDistance > maxPlacementDistance)
            return false;

        if (gameManager != null)
            gameManager.RecordBeforePlacement(this);

        transform.localScale = Vector3.one;

        for (int i = 0; i < cells.Length; i++)
        {
            int x = bestStartX + cells[i].x;
            int y = bestStartY + cells[i].y;

            if (i >= transform.childCount)
                continue;

            Transform piece = transform.GetChild(i);

            if (piece == null)
                continue;

            Vector3 worldPosition = board.GetWorldPosition(x, y);

            piece.position = new Vector3(
                worldPosition.x,
                worldPosition.y,
                -0.1f);

            float boardPieceSize = Mathf.Max(
                0.01f,
                board.cellSize - board.cellGap);

            piece.localScale = new Vector3(
                boardPieceSize,
                boardPieceSize,
                1f);

            BlockPiece blockPiece = piece.GetComponent<BlockPiece>();

            if (blockPiece == null)
                blockPiece = piece.gameObject.AddComponent<BlockPiece>();

            blockPiece.owner = this;
            blockPiece.boardX = x;
            blockPiece.boardY = y;

            SpriteRenderer spriteRenderer = piece.GetComponent<SpriteRenderer>();

            if (spriteRenderer != null)
            {
                spriteRenderer.color = blockColor;
                spriteRenderer.sortingOrder = 100;
            }

            board.PlacePiece(blockPiece, x, y);
        }

        isPlaced = true;

        if (blockCollider != null)
            blockCollider.enabled = false;

        transform.localScale = Vector3.one;

        SetFaceForAllPieces(placedFace);

        if (scaleCoroutine != null)
            StopCoroutine(scaleCoroutine);

        scaleCoroutine = StartCoroutine(PlacementPopEffect());

        board.AddPlacedBlockScore(this);
        board.CheckAndClearLines();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayBlockPlace();

        UpdateAllFaces();

        if (gameManager != null)
            gameManager.BlockPlaced(this);

        return true;
    }

    private void SetFaceForAllPieces(Sprite faceSprite)
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform piece = transform.GetChild(i);

            if (piece == null || piece.name != "BlockPiece")
                continue;

            Transform face = piece.Find("Face");

            if (face == null)
                continue;

            SpriteRenderer renderer = face.GetComponent<SpriteRenderer>();

            if (renderer == null)
                continue;

            renderer.sprite = faceSprite;
            renderer.sortingOrder = faceSortingOrder;
        }
    }

    private void UpdateAllFaces()
    {
        if (!isPlaced)
        {
            if (!isDragging)
                SetFaceForAllPieces(normalFace);

            return;
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform piece = transform.GetChild(i);

            if (piece == null || piece.name != "BlockPiece")
                continue;

            BlockPiece blockPiece = piece.GetComponent<BlockPiece>();

            if (blockPiece == null)
                continue;

            Sprite faceToUse = placedFace;

            if (HasAdjacentBlock(blockPiece.boardX, blockPiece.boardY))
            {
                if (adjacentFace != null)
                    faceToUse = adjacentFace;
            }

            SetFace(piece, faceToUse);
        }
    }

    private void SetFace(Transform piece, Sprite sprite)
    {
        if (piece == null)
            return;

        Transform face = piece.Find("Face");

        if (face == null)
            return;

        SpriteRenderer renderer = face.GetComponent<SpriteRenderer>();

        if (renderer == null)
            return;

        renderer.sprite = sprite;
        renderer.sortingOrder = faceSortingOrder;
    }

    private bool HasAdjacentBlock(int x, int y)
    {
        if (board == null)
            return false;

        if (IsOccupied(x + 1, y)) return true;
        if (IsOccupied(x - 1, y)) return true;
        if (IsOccupied(x, y + 1)) return true;
        if (IsOccupied(x, y - 1)) return true;

        if (diagonalCountsAsAdjacent)
        {
            if (IsOccupied(x + 1, y + 1)) return true;
            if (IsOccupied(x - 1, y + 1)) return true;
            if (IsOccupied(x + 1, y - 1)) return true;
            if (IsOccupied(x - 1, y - 1)) return true;
        }

        return false;
    }

    private bool IsOccupied(int x, int y)
    {
        if (board == null)
            return false;

        if (x < 0 || x >= board.width ||
            y < 0 || y >= board.height)
            return false;

        return board.IsOccupied(x, y);
    }
}

public class BlockPiece : MonoBehaviour
{
    public Block owner;
    public int boardX = -1;
    public int boardY = -1;
}
