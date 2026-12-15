using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Esc opens and closes the pause menu, but only while GameFlow says it is the Day state.
// GameFlow sets CanPause and ExitToMenuRequested; Exit to Menu itself (save, reload) is GameFlow's job.
public class PauseController : MonoBehaviour
{
    [SerializeField] Transform uiParent;

    PauseMenuView view;

    public Func<bool> CanPause { get; set; }
    public event Action ExitToMenuRequested;

    public bool IsOpen => view != null;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

        if (IsOpen) Close();
        else if (CanPause != null && CanPause()) Open();
    }

    public void Open()
    {
        if (IsOpen || GameClock.IsPaused) return;
        if (uiParent == null)
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("PauseController: no Canvas found, pause menu disabled.", this);
                return;
            }
            uiParent = canvas.transform;
        }
        GameClock.Pause();
        view = PauseMenuView.Create(uiParent, AudioListener.volume, Close, SetVolume, ExitToMenu);
    }

    public void Close()
    {
        if (!IsOpen) return;
        view.Close();
        view = null;
        GameClock.Resume();
    }

    void SetVolume(float volume)
    {
        AudioSystem.Instance?.SetMasterVolume(volume);
        SaveSystem.SaveVolume(volume);
    }

    void ExitToMenu()
    {
        // Close first so time scale is back to normal before GameFlow saves and reloads.
        Close();
        ExitToMenuRequested?.Invoke();
    }
}
