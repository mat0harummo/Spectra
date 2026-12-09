using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;

// Показывает, что игра узнала о комнате: рамки плоских поверхностей (пол, стены, столы)
// и ограничивающие коробки мебели (bounding boxes), с подписями.
// Включается в меню «Комната → Показывать поверхности».
public class RoomVisualizer : MonoBehaviour
{
    private readonly List<GameObject> shapes = new List<GameObject>();
    private bool shown;

    private void Start()
    {
        RoomScanner.Instance.OnRoomReady += Rebuild;
    }

    private void Update()
    {
        bool want = Settings.ShowSurfaces && RoomScanner.Instance.IsReady;
        if (want != shown)
        {
            shown = want;
            Rebuild();
        }
    }

    private void Rebuild()
    {
        foreach (GameObject shape in shapes)
            Destroy(shape);
        shapes.Clear();

        MRUKRoom room = MRUK.Instance.GetCurrentRoom();
        if (!shown || room == null)
            return;

        foreach (MRUKAnchor anchor in room.Anchors)
        {
            Color color = ColorFor(anchor.Label);
            if (anchor.VolumeBounds.HasValue)
            {
                Bounds b = anchor.VolumeBounds.Value;
                DrawBox(anchor.transform, b, color);
                AddLabel(anchor.transform, anchor.Label, b.center + Vector3.forward * (b.extents.z + 0.03f), color);
            }
            else if (anchor.PlaneRect.HasValue)
            {
                Rect r = anchor.PlaneRect.Value;
                DrawLoop(anchor.transform, color, true, new Vector3(r.xMin, r.yMin), new Vector3(r.xMax, r.yMin),
                    new Vector3(r.xMax, r.yMax), new Vector3(r.xMin, r.yMax));
                if ((anchor.Label & (MRUKAnchor.SceneLabels.FLOOR | MRUKAnchor.SceneLabels.TABLE)) != 0)
                    AddLabel(anchor.transform, anchor.Label, new Vector3(r.center.x, r.center.y, 0.02f), color);
            }
        }
    }

    private static Color ColorFor(MRUKAnchor.SceneLabels label)
    {
        if ((label & MRUKAnchor.SceneLabels.FLOOR) != 0) return UiStyle.Accent;
        if ((label & MRUKAnchor.SceneLabels.TABLE) != 0) return new Color(0.3f, 0.85f, 1f);
        if ((label & (MRUKAnchor.SceneLabels.WALL_FACE | MRUKAnchor.SceneLabels.CEILING)) != 0)
            return new Color(0.6f, 0.6f, 0.75f);
        return UiStyle.Gold;
    }

    private void DrawBox(Transform parent, Bounds b, Color color)
    {
        Vector3 min = b.min, max = b.max;
        Vector3[] c =
        {
            new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z),
            new Vector3(max.x, max.y, min.z), new Vector3(min.x, max.y, min.z),
            new Vector3(min.x, min.y, max.z), new Vector3(max.x, min.y, max.z),
            new Vector3(max.x, max.y, max.z), new Vector3(min.x, max.y, max.z),
        };
        DrawLoop(parent, color, true, c[0], c[1], c[2], c[3]);
        DrawLoop(parent, color, true, c[4], c[5], c[6], c[7]);
        for (int i = 0; i < 4; i++)
            DrawLoop(parent, color, false, c[i], c[i + 4]);
    }

    private void DrawLoop(Transform parent, Color color, bool loop, params Vector3[] points)
    {
        var go = new GameObject("RoomOutline");
        go.transform.SetParent(parent, false);
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = loop;
        line.widthMultiplier = 0.008f;
        line.positionCount = points.Length;
        line.SetPositions(points);
        Look.Unlit(line, color);
        shapes.Add(go);
    }

    private void AddLabel(Transform parent, MRUKAnchor.SceneLabels label, Vector3 position, Color color)
    {
        TextMesh text = UiStyle.Text(parent, Name(label), 0.05f, color, position);
        text.gameObject.layer = 0; // подписи не должны ловить луч меню
        text.gameObject.AddComponent<FaceCamera>();
        shapes.Add(text.gameObject);
    }

    private static string Name(MRUKAnchor.SceneLabels label)
    {
        if ((label & MRUKAnchor.SceneLabels.FLOOR) != 0) return "Пол";
        if ((label & MRUKAnchor.SceneLabels.TABLE) != 0) return "Стол";
        if ((label & MRUKAnchor.SceneLabels.COUCH) != 0) return "Диван";
        if ((label & MRUKAnchor.SceneLabels.BED) != 0) return "Кровать";
        if ((label & MRUKAnchor.SceneLabels.STORAGE) != 0) return "Шкаф";
        if ((label & MRUKAnchor.SceneLabels.SCREEN) != 0) return "Экран";
        return "Объект";
    }

    // Подпись всегда повёрнута к игроку.
    private class FaceCamera : MonoBehaviour
    {
        private void LateUpdate()
        {
            Transform cam = Camera.main.transform;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.position);
        }
    }
}
