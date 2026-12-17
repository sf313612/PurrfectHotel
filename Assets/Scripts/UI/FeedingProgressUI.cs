using UnityEngine;
using UnityEngine.UI;

// Displays a world-space progress bar above a FoodStation while feeding is active.
// Keep this component on FoodStation so it can show its initially hidden canvas.
public class FeedingProgressUI : MonoBehaviour
{
    [SerializeField] FoodStation station;
    [SerializeField] Image       progressFill;   // Type = Filled, FillMethod = Horizontal
    [SerializeField] GameObject  panel;          // root GameObject to show/hide

    void Update()
    {
        if (station == null) return;

        bool active = station.IsProcessing;
        if (panel != null) panel.SetActive(active);
        if (progressFill != null)
            progressFill.fillAmount = active ? station.FeedProgress : 0f;
    }
}
