
using UnityEngine;

[ExecuteAlways]
public class ResponsiveUI : MonoBehaviour
{
    [Header("Reference Screen")]
    public Vector2 referenceResolution = new Vector2(1080, 1920);

    [Header("Scaling")]
    [Range(0f, 1f)]
    public float matchWidthOrHeight = 0.5f;

    public float minScale = 0.75f;
    public float maxScale = 1.25f;

    [Header("Target")]
    public RectTransform target;

    private Vector3 initialScale;
    private Vector2 lastResolution;

    private void Awake()
    {
        if (target == null)
            target = GetComponent<RectTransform>();

        initialScale = target.localScale;
        UpdateScale();
    }

    private void OnEnable()
    {
        if (target == null)
            target = GetComponent<RectTransform>();

        if (target != null)
        {
            initialScale = target.localScale;
            UpdateScale();
        }
    }

    private void Update()
    {
        if (target == null)
            return;

        Vector2 currentResolution =
            new Vector2(Screen.width, Screen.height);

        if (currentResolution != lastResolution)
            UpdateScale();
    }

    private void UpdateScale()
    {
        if (target == null ||
            Screen.width <= 0 ||
            Screen.height <= 0)
            return;

        float widthScale =
            Screen.width / referenceResolution.x;

        float heightScale =
            Screen.height / referenceResolution.y;

        float scale = Mathf.Lerp(
            widthScale,
            heightScale,
            matchWidthOrHeight
        );

        scale = Mathf.Clamp(scale, minScale, maxScale);

        target.localScale = initialScale * scale;

        lastResolution =
            new Vector2(Screen.width, Screen.height);
    }
}
