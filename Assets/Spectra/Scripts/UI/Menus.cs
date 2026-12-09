using System.Collections.Generic;
using UnityEngine;

// Все меню игры: главное, пауза, комната, настройки, справка, магазин, «Готово», победа и поражение.
// Показывает одну панель, которая подходит к текущей фазе игры, и обновляет надписи на ней.
public class Menus : MonoBehaviour
{
    private UiPanel main, pause, room, settings, help, marking, shop, victory, gameOver, manual;
    private UiPanel subPage;   // открытая вложенная страница (комната, настройки, справка)
    private UiPanel shown;

    private TextMesh roomStatus, shopCoins, victoryText, gameOverText, manualStatus;
    private UiButton doneButton, musicButton, soundButton, surfacesButton, difficultyButton;
    private UiButton reloadButton, rescanButton, manualButton, removeTableButton;
    private readonly List<(UiButton button, Shop.Item item)> shopButtons = new List<(UiButton, Shop.Item)>();

    private GameManager Game => GameManager.Instance;
    private Transform Head => XrInput.Instance.Head;

    private void Start()
    {
        main = UiPanel.Create("Main", "SPECTRA");
        main.AddText("Убери комнату по-настоящему\nи защити чистоту от призраков", 0.024f);
        main.AddSpace();
        main.AddButton("Играть", Game.StartGame);
        main.AddButton("Комната", () => Open(room));
        main.AddButton("Настройки", () => Open(settings));
        main.AddButton("Как играть", () => Open(help));
        main.AddButton("Выход", Game.Quit);

        pause = UiPanel.Create("Pause", "ПАУЗА");
        pause.AddButton("Продолжить", Game.Resume);
        pause.AddButton("Комната", () => Open(room));
        pause.AddButton("Настройки", () => Open(settings));
        pause.AddButton("Как играть", () => Open(help));
        pause.AddButton("Закончить и в главное меню", Game.ToMainMenu);
        pause.AddButton("Выйти из игры", Game.Quit);

        room = UiPanel.Create("Room", "КОМНАТА");
        roomStatus = room.AddText("\n\n", 0.022f); // место под 3 строки статуса
        reloadButton = room.AddButton("Обновить комнату", () => RoomScanner.Instance.Reload());
        rescanButton = room.AddButton("Пересканировать комнату", () => RoomScanner.Instance.Rescan());
        manualButton = room.AddButton("Разметить вручную", () => RoomScanner.Instance.BeginManual());
        surfacesButton = room.AddButton("", () => Settings.ShowSurfaces = !Settings.ShowSurfaces);
        room.AddButton("Назад", Back);

        settings = UiPanel.Create("Settings", "НАСТРОЙКИ");
        musicButton = settings.AddButton("", () => Settings.MusicOn = !Settings.MusicOn);
        soundButton = settings.AddButton("", () => Settings.SoundOn = !Settings.SoundOn);
        difficultyButton = settings.AddButton("", () => Settings.Difficulty = (Settings.Difficulty + 1) % 3);
        settings.AddButton("Назад", Back);

        help = UiPanel.Create("Help", "КАК ИГРАТЬ");
        help.AddText(
            "1. Отметь места, которые нужно убрать:\n    курок или щипок пальцами по поверхности\n" +
            "2. Убери их по-настоящему и сотри слизь:\n    grip или открытой ладонью по пятну\n" +
            "3. Купи улучшения в магазине\n" +
            "4. Стреляй по призракам: курок или щипок\n\n" +
            "Пауза: кнопка Меню на левом контроллере\nили жест меню левой рукой", 0.02f);
        help.AddButton("Назад", Back);

        marking = UiPanel.Create("Marking", "РАЗМЕТКА");
        marking.AddText("Наведи луч на грязное место\nи нажми курок или сведи пальцы", 0.022f);
        doneButton = marking.AddButton("Готово, начать уборку", Game.FinishMarking);

        manual = UiPanel.Create("ManualRoom", "РАЗМЕТКА КОМНАТЫ");
        manual.AddText(
            "Положи контроллер (или ладонь) на стол\nи нажми курок (или сведи пальцы):\nстол добавится. " +
            "Касанием пола можно\nуточнить его высоту.", 0.02f);
        manualStatus = manual.AddText("\n", 0.022f);
        removeTableButton = manual.AddButton("Убрать последний стол", () => ManualRoom.Instance.RemoveLastTable());
        manual.AddButton("Готово", () => ManualRoom.Instance.Finish());

        shop = UiPanel.Create("Shop", "МАГАЗИН");
        shopCoins = shop.AddText("", 0.026f);

        victory = UiPanel.Create("Victory", "ПОБЕДА!");
        victoryText = victory.AddText("", 0.024f);
        victory.AddButton("Новый раунд уборки", Game.NextRound);
        victory.AddButton("В главное меню", Game.ToMainMenu);

        gameOver = UiPanel.Create("GameOver", "ПРИЗРАКИ ПОБЕДИЛИ");
        gameOverText = gameOver.AddText("", 0.024f);
        gameOver.AddButton("Попробовать ещё раз", Game.NextRound);
        gameOver.AddButton("В главное меню", Game.ToMainMenu);
    }

    // Товары появляются в Shop.Start, поэтому кнопки магазина добавляем, когда они готовы.
    private void BuildShopButtons()
    {
        foreach (Shop.Item item in Shop.Instance.Items)
        {
            Shop.Item current = item;
            shopButtons.Add((shop.AddButton("", () => Shop.Instance.Buy(current)), current));
        }
        shop.AddSpace();
        shop.AddButton("В бой!", Game.StartBattle);
    }

    private void Open(UiPanel page) => subPage = page;
    private void Back() => subPage = null;

    private void Update()
    {
        if (shopButtons.Count == 0 && Shop.Instance.Items != null)
            BuildShopButtons();

        UiPanel wanted = Wanted();
        if (wanted != shown)
        {
            if (shown != null)
                shown.Hide();
            if (wanted != null)
                wanted.Show(Head, wanted == marking ? 0.7f : 0.75f, wanted == marking ? -0.28f : -0.12f);
            shown = wanted;
        }
        // Игрок отошёл от меню — переносим его к игроку.
        if (shown != null && Vector3.Distance(shown.transform.position, Head.position) > 1.8f)
            shown.Show(Head);

        Refresh();
    }

    private UiPanel Wanted()
    {
        if (ManualRoom.Instance != null && ManualRoom.Instance.Active)
            return manual;
        if (Game.Paused)
            return subPage != null ? subPage : pause;

        switch (Game.Phase)
        {
            case GamePhase.Menu:     return subPage != null ? subPage : main;
            case GamePhase.Marking:  subPage = null; return RoomScanner.Instance.IsReady ? marking : null;
            case GamePhase.Shop:     subPage = null; return shop;
            case GamePhase.Victory:  subPage = null; return victory;
            case GamePhase.GameOver: subPage = null; return gameOver;
            default:                 subPage = null; return null; // уборка и бой: только табло
        }
    }

    // Надписи, которые меняются: настройки, статус комнаты, цены, итоги боя.
    private void Refresh()
    {
        RoomScanner scanner = RoomScanner.Instance;
        roomStatus.text = Wrap(scanner.Status, 42);
        reloadButton.Interactable = rescanButton.Interactable = manualButton.Interactable = !scanner.Busy;
        ManualRoom manualRoom = ManualRoom.Instance;
        manualStatus.text = UiStyle.Paint(manualRoom.Hint, UiStyle.Accent) + "\n" +
                            $"Столов отмечено: {manualRoom.TableCount}";
        removeTableButton.Interactable = manualRoom.TableCount > 0;
        surfacesButton.Text = "Показывать поверхности: " + Settings.OnOff(Settings.ShowSurfaces);

        musicButton.Text = "Музыка: " + Settings.OnOff(Settings.MusicOn);
        soundButton.Text = "Звуки: " + Settings.OnOff(Settings.SoundOn);
        difficultyButton.Text = "Сложность: " + Settings.DifficultyNames[Settings.Difficulty];

        doneButton.Interactable = Game.CanFinishMarking;
        doneButton.Text = Game.CanFinishMarking
            ? $"Готово, убрать {SlimeSpot.All.Count} мест"
            : "Сначала отметь хотя бы одно место";

        shopCoins.text = UiStyle.Paint($"Монеты: {Wallet.Coins}", UiStyle.Gold) + "    " +
                         UiStyle.Paint($"Здоровье: {PlayerHealth.Health}", UiStyle.Danger);
        foreach (var (button, item) in shopButtons)
        {
            button.Text = Shop.Label(item);
            button.Interactable = Shop.Instance.CanBuy(item);
        }

        victoryText.text = $"Призраков изгнано: {Game.GhostsDefeated}\nМонеты: {Wallet.Coins}";
        gameOverText.text = $"Изгнано: {Game.GhostsDefeated} из {Game.GhostsToWin}\nМонетки сохранились";
    }

    // Перенос длинной строки по словам.
    private static string Wrap(string text, int width)
    {
        string result = "", line = "";
        foreach (string word in text.Split(' '))
        {
            if (line.Length + word.Length + 1 > width && line.Length > 0)
            {
                result += line + "\n";
                line = "";
            }
            line += (line.Length > 0 ? " " : "") + word;
        }
        return result + line;
    }
}
