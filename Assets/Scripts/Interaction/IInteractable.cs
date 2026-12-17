// Anything the player can use by pressing E or clicking (e.g. hiding spots).
public interface IInteractable
{
    string Prompt { get; }
    bool CanInteract(PlayerCarry player);
    void Interact(PlayerCarry player);
}
