using UnityEngine;

// Разметка: игрок указывает на место, которое хочет убрать, и там появляется слизь.
// В шлеме: луч из правого контроллера + курок или луч из руки + щипок. В редакторе: клик мышью.
public class SlimePlacer : MonoBehaviour
{
    [SerializeField] private float maxDistance = 10f;
    [SerializeField] private float slimeSize = 0.3f;

    private void Update()
    {
        GameManager game = GameManager.Instance;
        if (!RoomScanner.Instance.IsReady || game.Phase != GamePhase.Marking || game.Paused)
            return;

        // Нажали, когда луч на меню, — это клик по кнопке, а не слизь.
        if (XrInput.SelectDown && !UiPointer.PointingAtUi && XrInput.TryGetAim(out Ray ray))
            PlaceSlime(ray);
    }

    private void PlaceSlime(Ray ray)
    {
        if (RoomScanner.Instance.Raycast(ray, maxDistance, out RaycastHit hit))
        {
            SlimeSpot.Create(hit.point, hit.normal, slimeSize);
            Debug.Log($"[Spectra] Слизь на поверхности: {hit.collider?.name}");
        }
    }
}
