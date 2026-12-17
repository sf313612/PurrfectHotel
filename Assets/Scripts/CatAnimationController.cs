using UnityEngine;

public class CatAnimationController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer visualRenderer;
    [SerializeField] private Sprite sleepingSprite;
    [SerializeField] private float moveThreshold = 0.002f;

    private Vector3 lastPosition;
    private CatActor catActor;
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

        catActor = GetComponent<CatActor>();
        movement = GetComponent<CatMovement>();
        needs = GetComponent<CatNeeds>();

        lastPosition = transform.position;
    }

    private void LateUpdate()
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

        if (shouldSleep || animator == null) return;

        Vector3 currentPosition = transform.position;
        Vector3 delta = currentPosition - lastPosition;
        lastPosition = currentPosition;

        bool canWalk = catActor != null
            ? catActor.State == CatState.Roaming || catActor.State == CatState.Hiding
            : movement != null ? movement.enabled && transform.parent == null : transform.parent == null;
        bool isMoving = canWalk && delta.sqrMagnitude > moveThreshold * moveThreshold;

        animator.SetBool(IsWalkingHash, isMoving);

        // Поворот котика в бік руху
        if (isMoving && visualRenderer != null && Mathf.Abs(delta.x) > 0.0005f)
        {
            visualRenderer.flipX = delta.x > 0f;
        }
    }
}
