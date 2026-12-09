using UnityEngine;

public enum GamePhase { Menu, Marking, Cleaning, Shop, Battle, Victory, GameOver }

// Фазы игры: главное меню → разметка грязи → уборка → магазин → бой с призраками → победа или поражение.
// После победы начинается новый раунд. В любой момент игры можно поставить паузу.
// Переходы делают кнопки меню (Menus), а A/B на контроллере работают как быстрые клавиши.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public GamePhase Phase { get; private set; } = GamePhase.Menu;
    public bool Paused { get; private set; }

    private static readonly int[] GhostsByDifficulty = { 5, 8, 12 };
    public int GhostsToWin => GhostsByDifficulty[Settings.Difficulty];

    // Сколько призраков побеждено в текущем бою.
    public int GhostsDefeated => Ghost.Defeated - defeatedBeforeBattle;
    private int defeatedBeforeBattle;

    private void Awake()
    {
        Instance = this;

        // Части игры, которых нет в сцене: создаём при запуске, чтобы не пересобирать сцену.
        Add<XrInput>();
        Add<UiPointer>();
        Add<Menus>();
        Add<Music>();
        Add<RoomVisualizer>();
    }

    private void Add<T>() where T : Component
    {
        if (FindAnyObjectByType<T>() == null)
            gameObject.AddComponent<T>();
    }

    private void Update()
    {
        if (XrInput.MenuDown && Phase != GamePhase.Menu)
        {
            if (Paused) Resume(); else Pause();
            return;
        }
        if (Paused)
            return;

        switch (Phase)
        {
            case GamePhase.Marking:
                if (XrInput.ADown) FinishMarking();
                break;
            case GamePhase.Cleaning:
                if (SlimeSpot.All.Count == 0) SetPhase(GamePhase.Shop); // всё стёрто — в магазин
                break;
            case GamePhase.Shop:
                if (XrInput.BDown) StartBattle();
                break;
            case GamePhase.Battle:
                if (PlayerHealth.Health <= 0) SetPhase(GamePhase.GameOver);
                else if (GhostsDefeated >= GhostsToWin) SetPhase(GamePhase.Victory);
                break;
            case GamePhase.Victory:
            case GamePhase.GameOver:
                if (XrInput.ADown) NextRound();
                break;
        }
    }

    // ---- Кнопки меню ----

    public void StartGame()
    {
        ResetProgress();
        SetPhase(GamePhase.Marking);
    }

    // Отметили хотя бы одно место — начинаем уборку.
    public bool CanFinishMarking => SlimeSpot.All.Count > 0;
    public void FinishMarking()
    {
        if (CanFinishMarking)
            SetPhase(GamePhase.Cleaning);
    }

    public void StartBattle()
    {
        defeatedBeforeBattle = Ghost.Defeated;
        SetPhase(GamePhase.Battle);
    }

    // После победы — следующий раунд. После поражения — ещё раз с полным здоровьем, монетки остаются.
    public void NextRound()
    {
        PlayerHealth.Heal(PlayerHealth.Max);
        SetPhase(GamePhase.Marking);
    }

    public void Pause()
    {
        if (Phase == GamePhase.Menu || Paused)
            return;
        Paused = true;
        Time.timeScale = 0f;
        Debug.Log("[Spectra] Пауза");
    }

    public void Resume()
    {
        Paused = false;
        Time.timeScale = 1f;
    }

    // Закончить сеанс и вернуться в главное меню.
    public void ToMainMenu()
    {
        Resume();
        ResetProgress();
        SetPhase(GamePhase.Menu);
    }

    public void Quit()
    {
        Debug.Log("[Spectra] Выход из игры");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // Снять шлем = пауза.
    private void OnApplicationFocus(bool focus)
    {
        if (!focus) Pause();
    }

    private static void ResetProgress()
    {
        for (int i = SlimeSpot.All.Count - 1; i >= 0; i--)
            Destroy(SlimeSpot.All[i].gameObject);
        SlimeSpot.Cleaned.Clear();
        Wallet.Clear();
        PlayerHealth.Heal(PlayerHealth.Max);
    }

    private void SetPhase(GamePhase phase)
    {
        Phase = phase;
        Debug.Log($"[Spectra] Фаза: {phase}");
    }
}
