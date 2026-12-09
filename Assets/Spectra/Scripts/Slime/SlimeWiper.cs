using UnityEngine;

// Уборка: игрок трёт слизь, и она исчезает.
// В шлеме: зажать боковую кнопку (grip) правого контроллера и тереть им по пятну,
// или без контроллеров тереть открытой ладонью.
// В редакторе: зажать правую кнопку мыши и водить по пятну в окне Game.
public class SlimeWiper : MonoBehaviour
{
    [SerializeField] private float wipeRadius = 0.1f;   // насколько близко к пятну нужно тереть, м
    [SerializeField] private float rubDistance = 1.5f;  // сколько метров «натереть», чтобы стереть пятно

    private Vector3? lastPoint;

    private void Update()
    {
        // Стирать можно во время уборки и во время боя (за призраками).
        GamePhase phase = GameManager.Instance.Phase;
        if ((phase != GamePhase.Cleaning && phase != GamePhase.Battle) || GameManager.Instance.Paused)
        {
            lastPoint = null;
            return;
        }

        Vector3? point = XrInput.WipePoint();
        if (point.HasValue && lastPoint.HasValue)
            WipeAround(point.Value, Vector3.Distance(point.Value, lastPoint.Value));
        lastPoint = point;
    }

    private void WipeAround(Vector3 point, float moved)
    {
        // Идём с конца: пятно может удалиться из списка прямо во время стирания.
        for (int i = SlimeSpot.All.Count - 1; i >= 0; i--)
        {
            SlimeSpot spot = SlimeSpot.All[i];
            float reach = spot.Size * 0.5f + wipeRadius;
            if (Vector3.Distance(point, spot.transform.position) < reach)
                spot.Wipe(moved / rubDistance);
        }
    }
}
