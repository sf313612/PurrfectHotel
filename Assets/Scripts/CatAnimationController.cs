using UnityEngine;

public class CatAnimationController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer visualRenderer;
    [SerializeField] private float moveThreshold = 0.002f;

    private Vector3 lastPosition;
    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (visualRenderer == null && animator != null)
            visualRenderer = animator.GetComponent<SpriteRenderer>();

        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (animator == null) return;

        Vector3 currentPosition = transform.position;
        Vector3 delta = currentPosition - lastPosition;
        lastPosition = currentPosition;

        // Якщо котика несуть на руках, він залишається в сидячому стані
        bool isCarried = transform.parent != null;
        bool isMoving = !isCarried && delta.sqrMagnitude > moveThreshold * moveThreshold;

        animator.SetBool(IsWalkingHash, isMoving);

        // Поворот котика в бік руху
        if (isMoving && visualRenderer != null && Mathf.Abs(delta.x) > 0.0005f)
        {
            visualRenderer.flipX = delta.x > 0f;
        }
    }
}
