using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class HotelDoor : MonoBehaviour
{
    [SerializeField] PlayerController player;
    [SerializeField] Sprite closedSprite;
    [SerializeField] Sprite openSprite;

    SpriteRenderer doorRenderer;
    bool wasTogglePressed;
    public bool IsOpen { get; private set; }

    void Awake()
    {
        doorRenderer = GetComponent<SpriteRenderer>();
        SetOpen(false);
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        bool togglePressed = keyboard != null && keyboard.fKey.isPressed;
        if (player.isActiveAndEnabled && togglePressed && !wasTogglePressed)
            SetOpen(!IsOpen);
        wasTogglePressed = togglePressed;
    }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        doorRenderer.sprite = open ? openSprite : closedSprite;
    }
}
