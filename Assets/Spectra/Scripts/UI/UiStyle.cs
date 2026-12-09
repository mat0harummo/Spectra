using UnityEngine;

// Оформление интерфейса: цвета, шрифт, фон и надписи. Всё меню собирается из этих деталей.
public static class UiStyle
{
    public const int Layer = 5; // слой «UI»: по нему луч ищет кнопки

    public static readonly Color Panel = new Color(0.05f, 0.07f, 0.13f, 0.88f);
    public static readonly Color Frame = new Color(0.35f, 0.95f, 0.45f, 0.9f);
    public static readonly Color Button = new Color(0.14f, 0.2f, 0.34f, 1f);
    public static readonly Color Hover = new Color(0.22f, 0.5f, 0.9f, 1f);
    public static readonly Color Pressed = new Color(0.55f, 1f, 0.6f, 1f);
    public static readonly Color Disabled = new Color(0.15f, 0.15f, 0.18f, 1f);
    public static readonly Color Accent = new Color(0.45f, 1f, 0.45f);  // цвет слизи
    public static readonly Color Gold = new Color(1f, 0.83f, 0.3f);
    public static readonly Color Danger = new Color(1f, 0.42f, 0.42f);
    public static readonly Color TextColor = new Color(0.93f, 0.96f, 1f);
    public static readonly Color MutedText = new Color(0.65f, 0.72f, 0.85f);

    private static Font font;

    // Плоский прямоугольник (лицом к игроку). glass — полупрозрачный.
    public static Renderer Quad(Transform parent, Vector2 size, Color color, float z = 0f, bool glass = false)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(quad.GetComponent<Collider>());
        quad.layer = Layer;
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = new Vector3(0f, 0f, z);
        quad.transform.localScale = new Vector3(size.x, size.y, 1f);
        Renderer renderer = quad.GetComponent<Renderer>();
        if (glass)
            Look.Glass(renderer, color);
        else
            Look.Unlit(renderer, color);
        return renderer;
    }

    // Надпись. height — высота строки в метрах. Понимает <b> и <color=#...>.
    public static TextMesh Text(Transform parent, string text, float height, Color color, Vector3 position,
                                TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var go = new GameObject("Text");
        go.layer = Layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;

        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.material = font.material;
        renderer.material.renderQueue = 3100; // поверх полупрозрачного фона

        TextMesh mesh = go.AddComponent<TextMesh>();
        mesh.font = font;
        mesh.fontSize = 96;                         // крупный шрифт — чёткие буквы
        mesh.characterSize = height * 10f / mesh.fontSize;
        mesh.anchor = anchor;
        mesh.alignment = anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.UpperLeft
            ? TextAlignment.Left
            : TextAlignment.Center;
        mesh.color = color;
        mesh.richText = true;
        mesh.text = text;
        return mesh;
    }

    public static string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);
    public static string Paint(string text, Color color) => $"<color={Hex(color)}>{text}</color>";
}
