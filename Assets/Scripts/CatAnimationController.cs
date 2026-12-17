using UnityEngine;

[DefaultExecutionOrder(100)] // Read the step after CatMovement, before Animator evaluates.
public class CatAnimationController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer visualRenderer;
    [SerializeField] private Sprite sleepingSprite;

    private CatMovement movement;
    private CatNeeds needs;
    private Sprite defaultSprite;
    private bool isShowingSleepSprite;
    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");

    public SpriteRenderer VisualRenderer => visualRenderer;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (visualRenderer == null && animator != null)
            visualRenderer = animator.GetComponent<SpriteRenderer>();
        if (visualRenderer != null) defaultSprite = visualRenderer.sprite;

        movement = GetComponent<CatMovement>();
        needs = GetComponent<CatNeeds>();
    }

    private void Update()
    {
        bool shouldSleep = sleepingSprite != null && visualRenderer != null && needs != null && needs.IsResting;
        if (shouldSleep != isShowingSleepSprite)
        {
            if (shouldSleep)
            {
                if (visualRenderer.sprite != sleepingSprite) defaultSprite = visualRenderer.sprite;
                if (animator != null) animator.enabled = false;
                visualRenderer.sprite = sleepingSprite;
            }
            else
            {
                if (animator != null) animator.enabled = true;
                if (defaultSprite != null) visualRenderer.sprite = defaultSprite;
            }
            isShowingSleepSprite = shouldSleep;
        }

        if (shouldSleep || animator == null || !animator.isActiveAndEnabled) return;

        Vector2 step = movement != null && movement.isActiveAndEnabled ? movement.WalkingStep : Vector2.zero;
        bool isMoving = step.sqrMagnitude > 0f;
        animator.SetBool(IsWalkingHash, isMoving);

        if (visualRenderer != null && step.x != 0f)
            visualRenderer.flipX = step.x > 0f;
    }
}
