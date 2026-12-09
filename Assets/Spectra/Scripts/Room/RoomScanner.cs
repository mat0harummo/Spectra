using System;
using System.Collections;
using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;

// Загружает скан комнаты (MRUK) и собирает поверхности, на которых появляется грязь (пол и столы).
// На шлеме комнату берём из «Настройки пространства» Quest. Кнопки меню умеют:
//   Reload — перечитать комнату (если её пересканировали или игрок переместился),
//   Rescan — открыть настройку пространства Quest, а потом перечитать.
// Запускается раньше MRUK, чтобы успеть выбрать источник комнаты.
[DefaultExecutionOrder(-1000)]
public class RoomScanner : MonoBehaviour
{
    public static RoomScanner Instance { get; private set; }

    // Вызывается каждый раз, когда комната загружена или перезагружена.
    public event Action OnRoomReady;

    public List<MRUKAnchor> Surfaces { get; } = new List<MRUKAnchor>();
    public bool IsReady { get; private set; }
    public bool Busy { get; private set; }
    public bool IsRealRoom { get; private set; } // false — тестовая комната Meta
    public bool ManualMode { get; private set; } // комната размечена вручную (ManualRoom)
    public string Status { get; private set; } = "Загрузка комнаты...";

    [SerializeField] private MRUKAnchor.SceneLabels surfaceLabels =
        MRUKAnchor.SceneLabels.FLOOR | MRUKAnchor.SceneLabels.TABLE;

    private bool OnDevice => !Application.isEditor || OVRManager.isHmdPresent;
    private int testRoom;

    private void Awake()
    {
        Instance = this;

        // MRUK сам грузит комнату в Awake, когда XR-сессия ещё не запущена, и запрос падает.
        // Поэтому выключаем автозагрузку и грузим сами, когда шлем готов.
        MRUK mruk = FindAnyObjectByType<MRUK>();
        if (mruk != null)
            mruk.SceneSettings.LoadSceneOnStartup = false;

        if (GetComponent<ManualRoom>() == null)
            gameObject.AddComponent<ManualRoom>();
    }

    // Луч по поверхностям комнаты: по ручной разметке или по скану MRUK.
    public bool Raycast(Ray ray, float maxDistance, out RaycastHit hit)
    {
        if (ManualMode)
            return Physics.Raycast(ray, out hit, maxDistance, ManualRoom.LayerMask, QueryTriggerInteraction.Ignore);
        MRUKRoom room = MRUK.Instance.GetCurrentRoom();
        if (room != null)
            return room.Raycast(ray, maxDistance, out hit);
        hit = default;
        return false;
    }

    // Ручная разметка готова: убираем тестовую комнату и играем на своей.
    public void UseManualRoom()
    {
        MRUK.Instance.ClearScene();
        ManualMode = true;
        IsRealRoom = false;
        Surfaces.Clear();
        ManualRoom.Instance.Rebuild();
        Status = $"Ручная разметка: пол и столов: {ManualRoom.Instance.TableCount}. " +
                 "Чтобы поправить, нажмите «Разметить вручную»";
        IsReady = true;
        OnRoomReady?.Invoke();
    }

    public void BeginManual()
    {
        if (Busy)
            return;
        IsReady = false;
        ManualRoom.Instance.Begin();
    }

    private void Start()
    {
        MRUK.Instance.RegisterSceneLoadedCallback(HandleSceneLoaded);
        Reload();
    }

    public void Reload()
    {
        if (!Busy)
            StartCoroutine(LoadRoom(false));
    }

    public void Rescan()
    {
        if (!Busy)
            StartCoroutine(LoadRoom(true));
    }

    private IEnumerator LoadRoom(bool rescan)
    {
        Busy = true;
        IsReady = false;
        ManualMode = false;
        ManualRoom.Instance.Hide();

        if (!OnDevice)
        {
            // Без шлема: по очереди тестовые гостиные Meta.
            Status = "Тестовая комната (шлем не подключён)";
            yield return Wait(MRUK.Instance.LoadSceneFromPrefab(NextTestRoom()));
            Busy = false;
            yield break;
        }

        // Ждём, пока приложение получит фокус (не дольше 10 секунд), и ещё полсекунды для трекинга.
        float deadline = Time.realtimeSinceStartup + 10f;
        while (!OVRManager.hasInputFocus && Time.realtimeSinceStartup < deadline)
            yield return null;
        yield return new WaitForSecondsRealtime(0.5f);

        if (rescan)
        {
            Status = "Настройка пространства Quest...";
            var setup = OVRScene.RequestSpaceSetup();
            while (!setup.IsCompleted)
                yield return null;
        }

        Status = "Загрузка комнаты из шлема...";
        var task = MRUK.Instance.LoadSceneFromDevice(requestSceneCaptureIfNoDataFound: true);
        while (!task.IsCompleted)
            yield return null;

        MRUK.LoadDeviceResult result = task.IsFaulted ? MRUK.LoadDeviceResult.Failure : task.Result;
        Debug.Log($"[Spectra] Загрузка комнаты из шлема: {result}");
        IsRealRoom = result == MRUK.LoadDeviceResult.Success;

        if (!IsRealRoom)
        {
            Debug.LogWarning($"[Spectra] Скан комнаты недоступен ({result}), переходим на ручную разметку");
            Busy = false;
            // Тестовую комнату Meta на шлеме не показываем: она не совпадает с настоящей.
            MRUK.Instance.ClearScene();
            if (ManualRoom.Instance.HasData)
            {
                UseManualRoom();
            }
            else
            {
                Status = result == MRUK.LoadDeviceResult.NoScenePermission
                    ? "Нет разрешения на данные комнаты. Разметьте комнату вручную"
                    : "Шлем не дал скан комнаты. Разметьте комнату вручную";
                ManualRoom.Instance.Begin();
            }
            yield break;
        }
        Busy = false;
    }

    private static IEnumerator Wait(System.Threading.Tasks.Task task)
    {
        while (!task.IsCompleted)
            yield return null;
    }

    private GameObject NextTestRoom()
    {
        GameObject[] rooms = MRUK.Instance.SceneSettings.RoomPrefabs;
        return rooms[testRoom++ % rooms.Length];
    }

    private void HandleSceneLoaded()
    {
        if (ManualMode)
            return;
        MRUKRoom room = MRUK.Instance.GetCurrentRoom();
        if (room == null)
        {
            Status = "Комната не найдена. Нажмите «Пересканировать»";
            Debug.LogWarning("[Spectra] " + Status);
            return;
        }

        Surfaces.Clear();
        foreach (MRUKAnchor anchor in room.Anchors)
        {
            if ((anchor.Label & surfaceLabels) != 0 && anchor.PlaneRect.HasValue)
                Surfaces.Add(anchor);
        }

        if (IsRealRoom || !OnDevice)
            Status = (IsRealRoom ? "Ваша комната" : "Тестовая комната") +
                     $": {room.Anchors.Count} объектов, поверхностей для грязи: {Surfaces.Count}";

        Debug.Log($"[Spectra] Комната загружена, поверхностей: {Surfaces.Count}");
        IsReady = true;
        OnRoomReady?.Invoke();
    }
}
