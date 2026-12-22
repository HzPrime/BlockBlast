using UnityEngine;

public class Face : MonoBehaviour
{
    [Header("Face Sprite")]
    [SerializeField] private SpriteRenderer faceRenderer;

    [Header("Idle Animation")]
    [SerializeField] private Sprite[] idleSprites;
    [SerializeField] private float idleSpeed = 0.08f;

    private int currentFrame;
    private float timer;

    private void Awake()
    {
        if (faceRenderer == null)
            faceRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        PlayIdleAnimation();
    }

    private void PlayIdleAnimation()
    {
        if (idleSprites == null || idleSprites.Length == 0)
            return;

        timer += Time.deltaTime;

        if (timer >= idleSpeed)
        {
            timer = 0f;

            currentFrame++;

            if (currentFrame >= idleSprites.Length)
                currentFrame = 0;

            faceRenderer.sprite = idleSprites[currentFrame];
        }
    }

    public void SetFace(Sprite newSprite)
    {
        if (faceRenderer == null)
            return;

        faceRenderer.sprite = newSprite;
    }
}