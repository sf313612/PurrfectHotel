using System;
using UnityEngine;

// A place a cat can hide. The player finds the cat by interacting with the spot.
public class HidingSpot : MonoBehaviour, IInteractable
{
    public Transform[] route;
    public Transform foundPoint;
    public Collider2D interactArea;
    [SerializeField] SpriteRenderer highlight;

    // Raised with short messages such as "Nothing here" (a HUD can subscribe).
    public static event Action<string> Message;

    public bool Reserved { get; private set; }
    public CatActor Occupant { get; private set; }

    public string Prompt => "Search";

    void Awake() => SetHighlight(false);

    // Occupied from reservation until the cat is revealed.
    public void Reserve(CatActor cat)
    {
        Reserved = true;
        Occupant = cat;
    }

    public void Release()
    {
        Reserved = false;
        Occupant = null;
        SetHighlight(false);
    }

    public void SetHighlight(bool on)
    {
        if (highlight != null) highlight.enabled = on;
    }

    public bool CanInteract(PlayerCarry player) => true;

    public void Interact(PlayerCarry player)
    {
        if (GameClock.IsPaused) return;
        if (Occupant != null && Occupant.HasArrivedAtSpot)
        {
            CatActor cat = Occupant;
            Release();
            cat.Reveal();
        }
        else
        {
            Message?.Invoke("Nothing here");
        }
    }
}
