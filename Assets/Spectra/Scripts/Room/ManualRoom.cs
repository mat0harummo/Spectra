using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Ручная разметка комнаты, когда шлем не отдаёт свой скан (например, приложение не опубликовано в Meta).
// Пол берётся по границе Quest, игрок может уточнить его касанием. Столы добавляются касанием
// их поверхности контроллером или ладонью. Разметка сохраняется и подхватывается при следующем запуске.
// Поверхности — тонкие невидимые коробки на слое Ignore Raycast: в них попадает луч разметки грязи.
public class ManualRoom : MonoBehaviour
{
    public static ManualRoom Instance { get; private set; }

    public const int Layer = 2; // Ignore Raycast: оружие и меню их не замечают
    public const int LayerMask = 1 << Layer;

    public bool Active { get; private set; }       // идёт разметка
    public bool HasData => floorSet;
    public int TableCount => tables.Count;
    public string Hint { get; private set; } = "";

    private struct Table { public Vector3 Position; public float Yaw; }

    private readonly List<Table> tables = new List<Table>();
    private readonly List<GameObject> built = new List<GameObject>();
    private float floorY;  // в координатах трекинга
    private bool floorSet;
    private Transform root;
    private bool shownSurfaces;

    private static readonly Vector3 TableSize = new Vector3(1.0f, 0.04f, 0.6f);
    private static readonly Color FloorColor = new Color(0.45f, 1f, 0.45f, 0.18f);
    private static readonly Color TableColor = new Color(0.3f, 0.85f, 1f, 0.35f);

    private Transform Space => XrInput.Instance.TrackingSpace;

    private void Awake()
    {
        Instance = this;
        Load();
    }

    private void Start()
    {
        // Разметка живёт в пространстве трекинга: если игрок сбросит центр, она сдвинется вместе с комнатой.
        root = new GameObject("ManualRoom").transform;
        root.SetParent(Space, false);
    }

    // Начать (или переделать) разметку.
    public void Begin()
    {
        Active = true;
        if (!floorSet)
        {
            // Пол по границе Quest: начало координат трекинга. Если трекинг «от глаз» — примерно 1.6 м ниже головы.
            Vector3 head = Space.InverseTransformPoint(XrInput.Instance.Head.position);
            floorY = head.y > 0.8f ? 0f : head.y - 1.6f;
            floorSet = true;
        }
        Hint = "Пол найден по границе Quest.";
        Rebuild();
    }

    public void Finish()
    {
        Active = false;
        Save();
        Rebuild();
        RoomScanner.Instance.UseManualRoom();
    }

    public void RemoveLastTable()
    {
        if (tables.Count == 0)
            return;
        tables.RemoveAt(tables.Count - 1);
        Hint = "Последний стол убран.";
        Rebuild();
    }

    private void Update()
    {
        // Галочку «Показывать поверхности» переключили — перерисовать подсветку.
        if (Settings.ShowSurfaces != shownSurfaces && floorSet && built.Count > 0)
            Rebuild();

        if (!Active || !XrInput.SelectDown || UiPointer.PointingAtUi)
            return;

        Vector3 point = Space.InverseTransformPoint(XrInput.TouchPoint());
        if (point.y < floorY + 0.35f)
        {
            floorY = point.y;
            Hint = "Высота пола уточнена.";
        }
        else
        {
            Vector3 f = Space.InverseTransformDirection(XrInput.Instance.Head.forward);
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            tables.Add(new Table { Position = point, Yaw = yaw });
            Hint = $"Стол №{tables.Count} добавлен.";
        }
        Sfx.PlayUi(Sfx.Click, XrInput.TouchPoint());
        Rebuild();
    }

    // Пересобрать коробки и подсветку. Подсветка видна во время разметки и при включённых «поверхностях».
    public void Rebuild()
    {
        foreach (GameObject go in built)
            Destroy(go);
        built.Clear();
        shownSurfaces = Settings.ShowSurfaces;
        if (root == null || !floorSet)
            return;

        bool visible = Active || Settings.ShowSurfaces;

        Vector3 head = Space.InverseTransformPoint(XrInput.Instance.Head.position);
        GameObject floor = Surface("Пол", new Vector3(head.x, floorY - 0.01f, head.z), 0f, new Vector3(30f, 0.02f, 30f));
        if (visible)
            Plate(floor.transform, new Vector2(2.5f, 2.5f), FloorColor, "Пол");

        foreach (Table t in tables)
        {
            Vector3 center = t.Position + Vector3.down * (TableSize.y / 2f);
            GameObject table = Surface("Стол", center, t.Yaw, TableSize);
            if (visible)
                Plate(table.transform, new Vector2(TableSize.x, TableSize.z), TableColor, "Стол");
        }
    }

    // Убрать коробки (когда снова загружена настоящая комната).
    public void Hide()
    {
        Active = false;
        foreach (GameObject go in built)
            Destroy(go);
        built.Clear();
    }

    private GameObject Surface(string name, Vector3 localCenter, float yaw, Vector3 size)
    {
        var go = new GameObject("Manual_" + name) { layer = Layer };
        go.transform.SetParent(root, false);
        go.transform.localPosition = localCenter;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.AddComponent<BoxCollider>().size = size;
        built.Add(go);
        return go;
    }

    // Полупрозрачная пластинка на верхней грани и подпись.
    private static void Plate(Transform surface, Vector2 size, Color color, string label)
    {
        float top = surface.GetComponent<BoxCollider>().size.y / 2f + 0.003f;
        Renderer quad = UiStyle.Quad(surface, size, color, 0f, glass: true);
        quad.gameObject.layer = 0;
        quad.transform.localPosition = new Vector3(0f, top, 0f);
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        Color textColor = color;
        textColor.a = 1f;
        TextMesh text = UiStyle.Text(surface, label, 0.05f, textColor, new Vector3(0f, top + 0.08f, 0f));
        text.gameObject.layer = 0;
        text.gameObject.AddComponent<FaceHead>();
    }

    private class FaceHead : MonoBehaviour
    {
        private void LateUpdate()
        {
            Transform head = XrInput.Instance.Head;
            transform.rotation = Quaternion.LookRotation(transform.position - head.position);
        }
    }

    // Сохранение: "высота_пола|x,y,z,yaw;x,y,z,yaw;..." в координатах трекинга.
    private void Save()
    {
        var c = CultureInfo.InvariantCulture;
        var parts = new List<string>();
        foreach (Table t in tables)
            parts.Add(string.Format(c, "{0},{1},{2},{3}", t.Position.x, t.Position.y, t.Position.z, t.Yaw));
        PlayerPrefs.SetString("manualRoom", floorY.ToString(c) + "|" + string.Join(";", parts));
        PlayerPrefs.Save();
    }

    private void Load()
    {
        string data = PlayerPrefs.GetString("manualRoom", "");
        if (data.Length == 0)
            return;
        var c = CultureInfo.InvariantCulture;
        try
        {
            string[] halves = data.Split('|');
            floorY = float.Parse(halves[0], c);
            tables.Clear();
            if (halves.Length > 1 && halves[1].Length > 0)
            {
                foreach (string item in halves[1].Split(';'))
                {
                    string[] v = item.Split(',');
                    tables.Add(new Table
                    {
                        Position = new Vector3(float.Parse(v[0], c), float.Parse(v[1], c), float.Parse(v[2], c)),
                        Yaw = float.Parse(v[3], c),
                    });
                }
            }
            floorSet = true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Spectra] Не удалось прочитать ручную разметку: " + e.Message);
            floorSet = false;
            tables.Clear();
        }
    }
}
