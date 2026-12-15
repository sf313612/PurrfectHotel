using UnityEngine;

// Base class for all interaction stations (food, sleep, play, reception…).
// Extend this and implement StartInteraction to add new station types.
public abstract class Station : MonoBehaviour
{
    [SerializeField] protected float interactRadius = 1.5f;
    public float InteractRadius => interactRadius;

    // Return false to block interaction (e.g. already busy).
    public virtual bool CanAccept(CatNeeds cat) => true;

    // Called by PlayerCarry after the cat is detached from the player and placed here.
    public abstract void StartInteraction(CatNeeds cat);

    public abstract bool IsProcessing { get; }

    // Text shown by the interaction prompt.
    public virtual string Prompt => "Place cat";

    // Override to handle player pressing E near this station while it is processing.
    public virtual void ReleaseEarly() { }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
