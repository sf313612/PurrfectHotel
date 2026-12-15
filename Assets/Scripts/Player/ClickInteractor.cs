using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Mouse and Tab input: click a cat to open its info panel, click a station or
// interactable in range to use it (same as pressing E). Never picks up cats.
public class ClickInteractor : MonoBehaviour
{
    [SerializeField] PlayerCarry player;
    [SerializeField] InfoPanelView infoPanel;

    readonly List<float> xs = new List<float>();
    readonly List<float> ys = new List<float>();
    readonly List<CatActor> cats = new List<CatActor>();

    void Start()
    {
        if (player == null) player = FindFirstObjectByType<PlayerCarry>();
        if (infoPanel == null) infoPanel = FindFirstObjectByType<InfoPanelView>();
    }

    void Update()
    {
        if (GameClock.IsPaused) return;

        var kb = Keyboard.current;
        if (kb != null && kb.tabKey.wasPressedThisFrame) ToggleNearestCat();

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) HandleClick(mouse.position.ReadValue());
    }

    void HandleClick(Vector2 screenPos)
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        var cam = Camera.main;
        if (cam == null) return;

        Vector2 world = cam.ScreenToWorldPoint(screenPos);
        var hits = Physics2D.OverlapPointAll(world);

        // 1. Cat: open the panel, never carry.
        foreach (var h in hits)
        {
            var cat = h.GetComponent<CatActor>();
            if (cat == null) continue;
            if (infoPanel != null) infoPanel.Open(cat);
            return;
        }

        // 2. Station or interactable.
        foreach (var h in hits)
        {
            var interactable = h.GetComponent<IInteractable>();
            var station = h.GetComponent<Station>();
            if (interactable == null && station == null) continue;

            if (player == null || !player.IsInRange(h))
            {
                ToastView.Post("Too far");
                return;
            }
            if (interactable != null && interactable.CanInteract(player)) interactable.Interact(player);
            else if (station != null)
            {
                if (player.CarriedCat != null) player.TryUseStation();
                else if (station.IsProcessing) station.ReleaseEarly();
            }
            return;
        }

        // 3. Empty space closes the panel.
        if (infoPanel != null) infoPanel.Close();
    }

    void ToggleNearestCat()
    {
        if (infoPanel == null || player == null) return;
        xs.Clear(); ys.Clear(); cats.Clear();
        foreach (var cat in FindObjectsByType<CatActor>(FindObjectsSortMode.None))
        {
            var col = cat.GetComponent<Collider2D>();
            if (col == null || !col.enabled) continue; // hiding cats are not selectable
            cats.Add(cat);
            xs.Add(cat.transform.position.x);
            ys.Add(cat.transform.position.y);
        }
        int i = NearestSelector.Nearest(player.transform.position.x, player.transform.position.y, xs, ys);
        if (i >= 0) infoPanel.Toggle(cats[i]);
        else infoPanel.Close();
    }
}
