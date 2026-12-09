using UnityEngine;

// Табло во время игры: монеты, здоровье, призраки и подсказка, что делать.
// Небольшая полупрозрачная плашка внизу поля зрения: плавно следует за взглядом,
// но не закрывает комнату. В меню и на паузе скрыта.
public class Hud : MonoBehaviour
{
    [SerializeField] private float distance = 1.0f;  // как далеко перед игроком, м
    [SerializeField] private float height = -0.38f;  // ниже уровня глаз
    [SerializeField] private float followSpeed = 3f;

    private Transform head;
    private Transform plate;
    private TextMesh stats, hint;
    private int lastHealth;
    private float hurtFlash;

    private void Start()
    {
        head = FindAnyObjectByType<OVRCameraRig>().centerEyeAnchor;

        plate = new GameObject("HudPlate").transform;
        plate.SetParent(transform, false);
        UiStyle.Quad(plate, new Vector2(0.56f, 0.12f), UiStyle.Panel, 0f, true);
        stats = UiStyle.Text(plate, "", 0.028f, UiStyle.TextColor, new Vector3(0f, 0.022f, -0.003f));
        hint = UiStyle.Text(plate, "", 0.018f, UiStyle.MutedText, new Vector3(0f, -0.028f, -0.003f));
        lastHealth = PlayerHealth.Health;
    }

    private void LateUpdate()
    {
        GameManager game = GameManager.Instance;
        bool visible = !game.Paused &&
                       (game.Phase == GamePhase.Marking || game.Phase == GamePhase.Cleaning || game.Phase == GamePhase.Battle);
        plate.gameObject.SetActive(visible);
        if (!visible)
            return;

        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        Vector3 target = head.position + forward * distance + Vector3.up * height;
        transform.position = Vector3.Lerp(transform.position, target, followSpeed * Time.deltaTime);
        transform.rotation = Quaternion.LookRotation(transform.position - head.position);

        // Призрак ударил — здоровье на секунду вспыхивает красным и крупнее.
        if (PlayerHealth.Health < lastHealth)
            hurtFlash = 1f;
        lastHealth = PlayerHealth.Health;
        hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, Time.deltaTime);
        plate.localScale = Vector3.one * (1f + hurtFlash * 0.08f);

        string coins = UiStyle.Paint($"Монеты {Wallet.Coins}", UiStyle.Gold);
        string health = UiStyle.Paint($"Здоровье {PlayerHealth.Health}",
            Color.Lerp(UiStyle.TextColor, UiStyle.Danger, 0.5f + hurtFlash * 0.5f));
        stats.text = game.Phase == GamePhase.Battle
            ? $"{coins}    {health}    Призраки {game.GhostsDefeated}/{game.GhostsToWin}"
            : $"{coins}    {health}";
        hint.text = Hint(game.Phase);
    }

    private static string Hint(GamePhase phase)
    {
        bool hands = XrInput.UsingHands;
        switch (phase)
        {
            case GamePhase.Marking:
                return hands ? "Наведи руку на грязное место и сведи пальцы" : "Наведи луч на грязное место и нажми курок";
            case GamePhase.Cleaning:
                return (hands ? "Убери место и проведи открытой ладонью по слизи" : "Убери место и потри слизь, зажав grip") +
                       $"   Осталось: {SlimeSpot.All.Count}";
            default:
                return hands ? "Стреляй щипком пальцев. Стирай слизь ладонью" : "Стреляй курком. Стирай слизь с grip";
        }
    }
}
