using PurrfectHotel.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

// Wires menu, tutorial, day, results and final screen together.
// Pausing is PauseController's job; it only works while the state is Day.
public class GameFlow : MonoBehaviour
{
    enum State { Menu, Tutorial, Day, Results, Final }

    [SerializeField] DayConfig[] days;              // exactly 5, in order
    [SerializeField] Transform uiParent;            // the Canvas
    [SerializeField] DayController dayController;
    [SerializeField] FirstDayIntro intro;
    [SerializeField] PauseController pause;
    [SerializeField] GameObject tutorialCat;        // hidden when the tutorial is skipped (Continue)
    [SerializeField] Sprite menuBackground;

    State state = State.Menu;
    SaveData save;                                  // null until a game is started or continued
    SaveData loaded;                                // what was on disk when the scene loaded
    bool[] dayOk;
    MainMenuScreen menu;
    ResultsScreen results;
    DayResult lastResult;

    void Awake()
    {
        GameClock.Resume();
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (!SaveSystem.TryLoad(out loaded)) loaded = null;
        SetVolume(loaded != null ? loaded.masterVolume : 1f);

        int spots = FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).Length;
        dayOk = DayConfigValidator.ValidateAll(days, spots);

        if (uiParent == null)
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("GameFlow: no Canvas found.", this);
                return;
            }
            uiParent = canvas.transform;
        }

        if (pause != null)
        {
            pause.CanPause = () => state == State.Day;
            pause.ExitToMenuRequested += ExitToMenu;
        }
        if (intro != null) intro.Finished += OnTutorialFinished;
        if (dayController != null) dayController.DayFinished += OnDayFinished;

        ShowMenu();
    }

    void OnDestroy()
    {
        if (pause != null) pause.ExitToMenuRequested -= ExitToMenu;
        if (intro != null) intro.Finished -= OnTutorialFinished;
        if (dayController != null) dayController.DayFinished -= OnDayFinished;
    }

    void ShowMenu()
    {
        state = State.Menu;
        menu = MainMenuScreen.Create(uiParent, loaded, DayAvailable, OnNewGame, OnContinue, menuBackground);
    }

    bool DayAvailable(int day) => day >= 1 && dayOk != null && day <= dayOk.Length && dayOk[day - 1];

    void SetVolume(float volume)
    {
        if (AudioSystem.Instance != null) AudioSystem.Instance.SetMasterVolume(volume);
        else AudioListener.volume = Mathf.Clamp01(volume);
    }

    void OnNewGame()
    {
        CloseMenu();
        save = ProgressRules.NewGame(AudioListener.volume);
        SaveSystem.Save(save);
        if (intro == null)
        {
            StartDay(1);
            return;
        }
        state = State.Tutorial;
        intro.Begin();
    }

    void OnContinue()
    {
        CloseMenu();
        save = loaded;
        if (tutorialCat != null) tutorialCat.SetActive(false);
        StartDay(save.day);
    }

    void CloseMenu()
    {
        if (menu != null) menu.Close();
        menu = null;
    }

    void OnTutorialFinished()
    {
        if (state == State.Tutorial) StartDay(1);
    }

    void StartDay(int dayNumber)
    {
        if (!DayAvailable(dayNumber))
        {
            Debug.LogError("GameFlow: day " + dayNumber + " is unavailable, returning to menu.", this);
            ReloadScene();
            return;
        }
        state = State.Day;
        dayController.StartDay(days[dayNumber - 1], save.coins);
    }

    void OnDayFinished(DayResult result)
    {
        state = State.Results;
        lastResult = result;
        bool lastDay = result.dayNumber >= SaveValidator.LastDay;
        results = ResultsScreen.Create(uiParent, result, OnNextDay, lastDay);
    }

    void OnNextDay()
    {
        if (results != null) results.Close();
        results = null;

        save = ProgressRules.CompleteDay(save, lastResult.dayNumber, lastResult.coins);
        save.masterVolume = AudioListener.volume;
        SaveSystem.Save(save);

        if (lastResult.dayNumber >= SaveValidator.LastDay)
        {
            state = State.Final;
            FinalScreen.Create(uiParent, save.coins, ReloadScene);
            return;
        }
        StartDay(save.day);
    }

    void ExitToMenu()
    {
        if (state == State.Day) dayController.StopDay();
        if (save != null)
        {
            save.masterVolume = AudioListener.volume;
            SaveSystem.Save(save);
        }
        ReloadScene();
    }

    void ReloadScene()
    {
        Time.timeScale = 1f;
        GameClock.Resume();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
