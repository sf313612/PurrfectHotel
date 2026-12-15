using UnityEngine;

// Shows the prompt of the nearest in-range station or interactable.
// Drawn with OnGUI to keep it self-contained; read CurrentPrompt to show it elsewhere.
public class InteractionPrompt : MonoBehaviour
{
    [SerializeField] PlayerCarry player;
    [SerializeField] float range = 1.8f;

    readonly Collider2D[] buffer = new Collider2D[16];
    public string CurrentPrompt { get; private set; } = "";

    void Start()
    {
        if (player == null) player = FindFirstObjectByType<PlayerCarry>();
    }

    void Update()
    {
        CurrentPrompt = "";
        if (player == null || GameClock.IsPaused) return;

        int n = Physics2D.OverlapCircle(player.transform.position, range, new ContactFilter2D().NoFilter(), buffer);
        float best = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var col = buffer[i];
            if (col.gameObject == player.gameObject || !player.IsInRange(col)) continue;

            string prompt = null;
            var interactable = col.GetComponent<IInteractable>();
            var station = col.GetComponent<Station>();
            if (interactable != null && interactable.CanInteract(player)) prompt = interactable.Prompt;
            else if (station != null && (player.CarriedCat != null ? station.CanAccept(player.CarriedCat) : station.IsProcessing))
                prompt = station.Prompt;
            if (string.IsNullOrEmpty(prompt)) continue;

            float d = ((Vector2)player.transform.position - col.ClosestPoint(player.transform.position)).sqrMagnitude;
            if (d < best) { best = d; CurrentPrompt = prompt; }
        }
    }

    void OnGUI()
    {
        if (string.IsNullOrEmpty(CurrentPrompt)) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 50), "[E] " + CurrentPrompt, style);
    }
}
