using System;
using System.Collections;
using UnityEngine;

// Per-cat state for day cats. Stations and PlayerCarry talk to this instead of toggling CatMovement.enabled.
[RequireComponent(typeof(CatNeeds))]
[RequireComponent(typeof(CatMovement))]
public class CatActor : MonoBehaviour
{
    [SerializeField] CatProfile profile;
    [SerializeField] float foundGraceSeconds = 1.5f;
    [SerializeField] float hideCooldownSeconds = 20f;

    CatNeeds needs;
    CatMovement movement;
    CatStatusView statusView;
    Collider2D hitCollider;
    readonly System.Collections.Generic.List<Renderer> hiddenRenderers = new System.Collections.Generic.List<Renderer>();
    Station currentStation;
    HidingSpot currentSpot;
    Coroutine graceRoutine;
    float hideBlockedUntil;

    public CatProfile Profile => profile;
    public CatState State { get; private set; } = CatState.Roaming;
    public CatNeeds Needs => needs;
    public CatMovement Movement => movement;
    public HidingSpot CurrentSpot => currentSpot;
    public bool HasArrivedAtSpot { get; private set; }

    public bool CanBeCarried => CatStateMachine.CanBeCarried(State);
    // True when a new hide may start (used by HidingDirector).
    public bool CanHide => State == CatState.Roaming && Time.time >= hideBlockedUntil;

    public event Action<CatState> StateChanged;

    void Awake()
    {
        needs = GetComponent<CatNeeds>();
        movement = GetComponent<CatMovement>();
        statusView = GetComponent<CatStatusView>();
        hitCollider = GetComponent<Collider2D>();
    }

    public void Init(CatProfile catProfile) => profile = catProfile;

    bool TrySetState(CatState next)
    {
        if (!CatStateMachine.CanTransition(State, next))
        {
            Debug.LogWarning($"{name}: illegal cat state change {State} -> {next} ignored.", this);
            return false;
        }
        State = next;
        StateChanged?.Invoke(next);
        return true;
    }

    public void SetCarried(bool carried)
    {
        if (carried)
        {
            if (!CanBeCarried) { Debug.LogWarning($"{name}: cannot be carried while {State}.", this); return; }
            if (!TrySetState(CatState.Carried)) return;
            StopGrace();
            movement.enabled = false;
        }
        else
        {
            if (!TrySetState(CatState.Roaming)) return;
            movement.enabled = true;
        }
    }

    public void EnterStation(Station station)
    {
        if (!TrySetState(CatState.AtStation)) return;
        currentStation = station;
        movement.enabled = false;
    }

    public void ExitStation()
    {
        if (!TrySetState(CatState.Roaming)) return;
        currentStation = null;
        movement.enabled = true;
    }

    public void BeginHiding(HidingSpot spot)
    {
        if (spot == null || !TrySetState(CatState.Hiding)) return;
        currentSpot = spot;
        HasArrivedAtSpot = false;
        if (hitCollider != null) hitCollider.enabled = false;
        movement.enabled = true;
        movement.FollowRoute(spot.route, OnArrivedAtSpot);
    }

    void OnArrivedAtSpot()
    {
        HasArrivedAtSpot = true;
        movement.enabled = false; // stay still until Reveal
        SetBodyVisible(false);
        if (statusView != null) statusView.SetHidden(true);
    }

    // Hides or restores every body renderer (not the status view ones).
    void SetBodyVisible(bool visible)
    {
        if (!visible)
        {
            hiddenRenderers.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (statusView != null && r.transform.IsChildOf(statusView.transform)) continue;
                r.enabled = false;
                hiddenRenderers.Add(r);
            }
            return;
        }

        foreach (var r in hiddenRenderers)
            if (r != null) r.enabled = true;
        hiddenRenderers.Clear();
    }

    public void Reveal()
    {
        if (!TrySetState(CatState.Found)) return;
        AudioSystem.Instance?.PlayAt(SfxId.CatFound, transform.position);
        if (currentSpot != null && currentSpot.foundPoint != null)
            transform.position = currentSpot.foundPoint.position;
        currentSpot = null;
        HasArrivedAtSpot = false;
        if (hitCollider != null) hitCollider.enabled = true;
        SetBodyVisible(true);
        if (statusView != null) statusView.SetHidden(false);
        movement.enabled = false;
        graceRoutine = StartCoroutine(GraceThenRoam());
    }

    IEnumerator GraceThenRoam()
    {
        yield return new WaitForSeconds(foundGraceSeconds);
        graceRoutine = null;
        hideBlockedUntil = Time.time + hideCooldownSeconds;
        if (TrySetState(CatState.Roaming)) movement.enabled = true;
    }

    void StopGrace()
    {
        if (graceRoutine == null) return;
        StopCoroutine(graceRoutine);
        graceRoutine = null;
        hideBlockedUntil = Time.time + hideCooldownSeconds;
    }

    public void RemoveFromHotel()
    {
        if (currentStation != null && currentStation.IsProcessing)
            currentStation.ReleaseEarly();
        currentStation = null;

        var player = FindFirstObjectByType<PlayerCarry>();
        if (player != null && player.CarriedCat == needs)
            player.ReleaseCatAt(transform.position);

        Destroy(gameObject);
    }
}
