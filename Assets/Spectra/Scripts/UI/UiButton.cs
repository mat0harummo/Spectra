using System;
using UnityEngine;

// Кнопка в пространстве. На неё наводят луч (контроллер, рука или мышь) и нажимают:
// курок, щипок пальцами или ЛКМ. При наведении подсвечивается и тихо щёлкает,
// при нажатии вспыхивает зелёным и звучит «клик».
public class UiButton : MonoBehaviour
{
    public Action OnClick;
    public bool Interactable = true;

    private Renderer background;
    private TextMesh label;
    private bool hover;
    private float flash; // 1 сразу после нажатия, плавно гаснет

    public static UiButton Create(Transform parent, string text, Vector2 size, Vector3 position, Action onClick)
    {
        var go = new GameObject("Button");
        go.layer = UiStyle.Layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.AddComponent<BoxCollider>().size = new Vector3(size.x, size.y, 0.02f);

        UiButton button = go.AddComponent<UiButton>();
        button.OnClick = onClick;
        button.background = UiStyle.Quad(go.transform, size, UiStyle.Button);
        UiStyle.Quad(go.transform, size + new Vector2(0.006f, 0.006f), UiStyle.Frame * 0.6f, 0.001f); // тонкая рамка
        button.label = UiStyle.Text(go.transform, text, size.y * 0.42f, UiStyle.TextColor, new Vector3(0f, 0f, -0.003f));
        return button;
    }

    public string Text
    {
        get => label.text;
        set => label.text = value;
    }

    public void SetHover(bool on)
    {
        if (on && !hover && Interactable)
            Sfx.PlayUi(Sfx.Hover, transform.position, 0.3f);
        hover = on;
    }

    public void Click()
    {
        if (!Interactable)
        {
            Sfx.PlayUi(Sfx.Denied, transform.position);
            return;
        }
        flash = 1f;
        Sfx.PlayUi(Sfx.Click, transform.position);
        OnClick?.Invoke();
    }

    private void Update()
    {
        // Время в паузе стоит, поэтому анимируем по «настоящему» времени.
        flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 4f);

        Color color = !Interactable ? UiStyle.Disabled : hover ? UiStyle.Hover : UiStyle.Button;
        Look.SetColor(background, Color.Lerp(color, UiStyle.Pressed, flash));
        label.color = Interactable ? UiStyle.TextColor : UiStyle.MutedText;
        transform.localScale = Vector3.one * (1f + (hover && Interactable ? 0.04f : 0f) - flash * 0.05f);
    }
}
