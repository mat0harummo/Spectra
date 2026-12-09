using System.Reflection;
using UnityEngine;

// Единый ввод для всей игры: контроллеры Quest, руки без контроллеров и мышь в редакторе.
//   Выбрать / стрелять / отметить: курок, щипок большим и указательным пальцем, ЛКМ.
//   Стирать: grip на контроллере, открытая ладонь у пятна (руками), ПКМ.
//   Пауза: кнопка ≡ на левом контроллере, жест меню левой рукой, Esc.
[DefaultExecutionOrder(-900)]
public class XrInput : MonoBehaviour
{
    public static XrInput Instance { get; private set; }

    public static bool SelectDown { get; private set; }
    public static bool SelectHeld { get; private set; }
    public static bool MenuDown { get; private set; }

    // Шлем без контроллеров: играем руками.
    public static bool UsingHands => Instance != null && Instance.HandsActive;

    public Transform Head => rig.centerEyeAnchor;

    private OVRCameraRig rig;
    private Camera cam;
    private OVRHand rightHand;

    private bool ControllerActive => OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);
    private bool HandsActive => !ControllerActive && rightHand != null && rightHand.IsTracked;

    private void Awake()
    {
        Instance = this;
        rig = FindAnyObjectByType<OVRCameraRig>();
        cam = rig.centerEyeAnchor.GetComponent<Camera>();
        rightHand = CreateHand(rig.rightHandAnchor, OVRHand.Hand.HandRight);
    }

    // OVRHand знает, где рука и сведены ли пальцы. Тип руки задаётся только в инспекторе,
    // поэтому выставляем его до включения объекта.
    private static OVRHand CreateHand(Transform anchor, OVRHand.Hand type)
    {
        var go = new GameObject(type + " Tracking");
        go.SetActive(false);
        go.transform.SetParent(anchor, false);
        OVRHand hand = go.AddComponent<OVRHand>();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        typeof(OVRHand).GetField("HandType", flags)?.SetValue(hand, type);
        typeof(OVRHand).GetField("_pointerPoseRoot", flags)?.SetValue(hand, anchor.parent);
        go.SetActive(true);
        return hand;
    }

    private void Update()
    {
        bool trigger = ControllerActive && OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
        bool pinch = HandsActive && rightHand.GetFingerIsPinching(OVRHand.HandFinger.Index);
        bool mouse = Application.isEditor && PointerInput.LeftHeld;
        bool held = trigger || pinch || mouse;

        SelectDown = held && !SelectHeld;
        SelectHeld = held;
        MenuDown = OVRInput.GetDown(OVRInput.Button.Start, OVRInput.Controller.All)
                   || (Application.isEditor && PointerInput.EscapePressed);
    }

    // Луч, куда целится игрок.
    public static bool TryGetAim(out Ray ray)
    {
        XrInput input = Instance;
        if (input.ControllerActive)
        {
            Transform c = input.rig.rightControllerAnchor;
            ray = new Ray(c.position, c.forward);
            return true;
        }
        if (input.HandsActive && input.rightHand.IsPointerPoseValid)
        {
            Transform p = input.rightHand.PointerPose;
            ray = new Ray(p.position, p.forward);
            return true;
        }
        if (Application.isEditor)
        {
            ray = input.cam.ScreenPointToRay(PointerInput.Position);
            return true;
        }
        ray = default;
        return false;
    }

    // Точка, которой игрок сейчас трёт (null — не трёт).
    public static Vector3? WipePoint()
    {
        XrInput input = Instance;
        if (input.ControllerActive)
        {
            return OVRInput.Get(OVRInput.Button.PrimaryHandTrigger, OVRInput.Controller.RTouch)
                ? input.rig.rightControllerAnchor.position
                : (Vector3?)null;
        }
        if (input.HandsActive)
        {
            // Открытой ладонью: пока пальцы не сведены в щипок.
            return SelectHeld ? (Vector3?)null : input.rig.rightHandAnchor.position;
        }
        if (Application.isEditor && PointerInput.RightHeld && RoomScanner.Instance.IsReady)
        {
            Ray ray = input.cam.ScreenPointToRay(PointerInput.Position);
            if (RoomScanner.Instance.Raycast(ray, 10f, out RaycastHit hit))
                return hit.point;
        }
        return null;
    }

    // Точка, которой игрок касается поверхности при ручной разметке комнаты:
    // низ правого контроллера или ладонь. В редакторе — точка под мышью на высоте 0.
    public static Vector3 TouchPoint()
    {
        XrInput input = Instance;
        if (input.ControllerActive)
            return input.rig.rightControllerAnchor.position + Vector3.down * 0.04f;
        if (input.HandsActive)
            return input.rig.rightHandAnchor.position + Vector3.down * 0.03f;
        Ray ray = input.cam.ScreenPointToRay(PointerInput.Position);
        float t = ray.direction.y < -0.01f ? -ray.origin.y / ray.direction.y : 2f;
        return ray.GetPoint(Mathf.Clamp(t, 0f, 10f));
    }

    public Transform TrackingSpace => rig.trackingSpace;

    // Кнопки-сокращения на правом контроллере (A и B) и пробел в редакторе.
    public static bool ADown => OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch)
                                || (Application.isEditor && PointerInput.NextPressed);
    public static bool BDown => OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch);
}
