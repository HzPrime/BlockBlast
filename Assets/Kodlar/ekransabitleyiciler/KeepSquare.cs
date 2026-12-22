
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class KeepSquare : MonoBehaviour
{
    private RectTransform rectTransform;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        ApplySquare();
    }

    private void OnEnable()
    {
        rectTransform = GetComponent<RectTransform>();
        ApplySquare();
    }

    private void OnRectTransformDimensionsChange()
    {
        ApplySquare();
    }

    private void ApplySquare()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        if (rectTransform == null)
            return;

        float size = Mathf.Min(
            rectTransform.rect.width,
            rectTransform.rect.height
        );

        if (size > 0)
        {
            rectTransform.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Horizontal, size
            );

            rectTransform.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Vertical, size
            );
        }
    }
}
