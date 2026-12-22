using UnityEngine;
using TMPro;

public class ScorePopup : MonoBehaviour
{
    private Board board;
    private RectTransform target;
    private RectTransform popupRect;
    private RectTransform canvasRect;

private Vector2 startPosition;
    private float elapsed;
    private float duration = 0.65f;

    private bool initialized;

    public void Setup(Board boardReference, RectTransform targetReference)
    {
        board = boardReference;
        target = targetReference;

        popupRect = GetComponent<RectTransform>();

        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas != null)
            canvasRect = canvas.GetComponent<RectTransform>();

        if (popupRect != null)
            startPosition = popupRect.anchoredPosition;

        elapsed = 0f;
        initialized = true;
    }

    private void Update()
    {
        if (!initialized || popupRect == null || target == null || canvasRect == null)
            return;

        elapsed += Time.deltaTime;

        float t = Mathf.Clamp01(elapsed / duration);

        // Daha yumuþak hareket
        float smoothT = Mathf.SmoothStep(0f, 1f, t);

        // SCORE yazýsýnýn TAM ORTA noktasýný bul
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);

        Vector3 targetWorldPosition =
            (corners[0] + corners[2]) * 0.5f;

        // Dünya koordinatýndaki hedefi Canvas koordinatýna çevir
        Vector2 targetScreenPosition =
            RectTransformUtility.WorldToScreenPoint(null, targetWorldPosition);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            targetScreenPosition,
            null,
            out Vector2 targetLocalPosition
        );

        popupRect.anchoredPosition =
            Vector2.Lerp(startPosition, targetLocalPosition, smoothT);

        if (t >= 1f)
        {
            if (board != null)
                board.AddAnimatedScore();

            Destroy(gameObject);
        }
    }

}
