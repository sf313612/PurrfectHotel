using UnityEngine;
using UnityEngine.UI;

// Shows one short message at the top of the screen. The newest message replaces the old one.
// Anyone can call ToastView.Post("Too far"); HudController creates the view.
public class ToastView : MonoBehaviour
{
    public static ToastView Instance { get; private set; }

    Text text;
    GameObject panel;
    float hideAt;
    float seconds = 3f;

    // Builds the toast under parent (a 1920x1080 reference page).
    public static ToastView Create(Transform parent, float toastSeconds)
    {
        var rect = UiKit.Box(parent, "Toast", 0, 400, 900, 90);
        var view = rect.gameObject.AddComponent<ToastView>();
        view.seconds = toastSeconds;
        view.panel = rect.gameObject;
        UiKit.Surface(rect, 900, 90, UiKit.Cream);
        view.text = UiKit.Label(rect, "", 0, 0, 840, 80, 30, true);
        rect.gameObject.SetActive(false);
        return view;
    }

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void Post(string message) => Instance?.Show(message);

    public void Show(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        text.text = message;
        panel.SetActive(true);
        hideAt = Time.unscaledTime + seconds;
    }

    void Update()
    {
        if (panel.activeSelf && Time.unscaledTime >= hideAt) panel.SetActive(false);
    }
}
