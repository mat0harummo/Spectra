using UnityEngine;

// Материалы для объектов, которые игра создаёт прямо в коде (капли, призраки, кнопки).
// Берём их из готовых материалов в Resources: если оставить примитивам стандартный материал,
// в сборке под Quest (URP) они просто не видны.
public static class Look
{
    private static Material lit, unlit, glass;

    // Обычный объёмный материал со светом и бликами.
    public static void Lit(Renderer renderer, Color color) =>
        Apply(renderer, Get(ref lit, "SpectraLit", "Universal Render Pipeline/Lit"), color);

    // Ровный цвет без освещения: кнопки, лучи, линии.
    public static void Unlit(Renderer renderer, Color color) =>
        Apply(renderer, Get(ref unlit, "SpectraUnlit", "Universal Render Pipeline/Unlit"), color);

    // Полупрозрачный: фон меню, тело призрака. Прозрачность берётся из color.a.
    public static void Glass(Renderer renderer, Color color) =>
        Apply(renderer, Get(ref glass, "SpectraGlass", "Universal Render Pipeline/Unlit"), color);

    // Сменить цвет уже покрашенного объекта.
    public static void SetColor(Renderer renderer, Color color) => renderer.material.color = color;

    private static void Apply(Renderer renderer, Material material, Color color)
    {
        renderer.sharedMaterial = material;
        renderer.material.color = color; // своя копия материала у каждого объекта
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static Material Get(ref Material cache, string resource, string shader)
    {
        if (cache == null)
            cache = Resources.Load<Material>(resource);
        if (cache == null)
            cache = new Material(Shader.Find(shader)); // запасной вариант для редактора
        return cache;
    }
}
