using UnityEngine;

// Луч для меню: из контроллера, из руки или мышью в редакторе.
// Подсвечивает кнопку под лучом и нажимает её. Пока луч на меню, игра не реагирует на курок,
// чтобы нажатие кнопки не ставило слизь и не стреляло.
[DefaultExecutionOrder(-800)]
public class UiPointer : MonoBehaviour
{
    public static bool PointingAtUi { get; private set; }

    private const float MaxDistance = 4f;

    private LineRenderer line;
    private Transform dot;
    private UiButton hovered;

    private void Start()
    {
        line = new GameObject("UiPointerLine").AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.startWidth = 0.004f;
        line.endWidth = 0.001f;
        Look.Glass(line, new Color(0.6f, 0.9f, 1f, 0.7f));

        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(sphere.GetComponent<Collider>());
        sphere.transform.localScale = Vector3.one * 0.012f;
        Look.Unlit(sphere.GetComponent<Renderer>(), Color.white);
        dot = sphere.transform;
    }

    private void Update()
    {
        PointingAtUi = false;
        UiButton target = null;
        bool menuOpen = UiPanel.Open.Count > 0;
        bool aiming = XrInput.TryGetAim(out Ray ray);
        Vector3 end = ray.origin + ray.direction * 1.2f;

        if (menuOpen && aiming && Physics.Raycast(ray, out RaycastHit hit, MaxDistance, 1 << UiStyle.Layer))
        {
            PointingAtUi = true;
            end = hit.point;
            target = hit.collider.GetComponent<UiButton>();
        }

        if (target != hovered)
        {
            if (hovered != null)
                hovered.SetHover(false);
            if (target != null)
                target.SetHover(true);
            hovered = target;
        }

        if (hovered != null && XrInput.SelectDown)
            hovered.Click();

        // Луч видно, только когда открыто меню (в редакторе мышью он не нужен).
        bool showLine = menuOpen && aiming && !(Application.isEditor && !OVRManager.isHmdPresent);
        line.enabled = showLine;
        dot.gameObject.SetActive(showLine && PointingAtUi);
        if (showLine)
        {
            line.SetPosition(0, ray.origin);
            line.SetPosition(1, end);
            dot.position = end;
        }
    }
}
