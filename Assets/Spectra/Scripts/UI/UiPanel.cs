using System;
using System.Collections.Generic;
using UnityEngine;

// Панель меню в пространстве: полупрозрачный фон, заголовок, текст и кнопки столбиком.
// Открывается перед игроком и остаётся на месте (не прилипает к голове), чтобы не укачивало
// и чтобы не закрывать комнату. Если игрок ушёл далеко, панель переезжает к нему.
public class UiPanel : MonoBehaviour
{
    public static readonly List<UiPanel> Open = new List<UiPanel>();

    private const float Width = 0.46f;
    private const float RowHeight = 0.062f;
    private const float Gap = 0.014f;
    private const float Padding = 0.035f;

    private Transform content;
    private Transform background;
    private BoxCollider backCollider;
    private float cursor; // где по высоте ставить следующий элемент (вниз от верха)

    public static UiPanel Create(string name, string title)
    {
        var go = new GameObject("Panel: " + name);
        go.layer = UiStyle.Layer;
        go.SetActive(false);
        UiPanel panel = go.AddComponent<UiPanel>();

        // Фон с рамкой. Коллайдер фона нужен, чтобы клик мимо кнопки не попадал в игру.
        panel.backCollider = go.AddComponent<BoxCollider>();
        panel.background = new GameObject("Background").transform;
        panel.background.SetParent(go.transform, false);
        UiStyle.Quad(panel.background, Vector2.one, UiStyle.Frame, 0.002f, true);
        UiStyle.Quad(panel.background, Vector2.one, UiStyle.Panel, 0f, true).transform.localScale = new Vector3(0.985f, 0.975f, 1f);

        panel.content = new GameObject("Content").transform;
        panel.content.SetParent(go.transform, false);
        if (!string.IsNullOrEmpty(title))
            panel.AddText(UiStyle.Paint("<b>" + title + "</b>", UiStyle.Accent), 0.05f);
        return panel;
    }

    public TextMesh AddText(string text, float height = 0.026f)
    {
        int lines = text.Split('\n').Length;
        float blockHeight = height * 1.25f * lines;
        TextMesh mesh = UiStyle.Text(content, text, height, UiStyle.TextColor,
            new Vector3(0f, -cursor - blockHeight * 0.5f, -0.004f));
        cursor += blockHeight + Gap;
        Layout();
        return mesh;
    }

    public UiButton AddButton(string text, Action onClick)
    {
        UiButton button = UiButton.Create(content, text, new Vector2(Width, RowHeight),
            new Vector3(0f, -cursor - RowHeight * 0.5f, -0.008f), onClick);
        cursor += RowHeight + Gap;
        Layout();
        return button;
    }

    // Пустое место между группами кнопок.
    public void AddSpace(float height = 0.015f)
    {
        cursor += height;
        Layout();
    }

    private void Layout()
    {
        float height = cursor - Gap + Padding * 2f;
        float width = Width + Padding * 2f;
        content.localPosition = new Vector3(0f, height * 0.5f - Padding, 0f);
        background.localScale = new Vector3(width, height, 1f);
        backCollider.size = new Vector3(width, height, 0.01f);
    }

    // Поставить панель перед игроком: на расстоянии distance, чуть ниже глаз.
    public void Show(Transform head, float distance = 0.75f, float height = -0.12f)
    {
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.01f)
            forward = Vector3.ProjectOnPlane(head.up, Vector3.up);
        forward.Normalize();

        transform.position = head.position + forward * distance + Vector3.up * height;
        transform.rotation = Quaternion.LookRotation(transform.position - head.position);
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);

    private void OnEnable() => Open.Add(this);
    private void OnDisable() => Open.Remove(this);
}
