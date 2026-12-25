using UnityEngine;
using UnityEngine.UIElements;

// Positions are pixels in courtyard.png. Fit the effects to the same crop as the painting.
internal sealed class AcademyCourtyard : VisualElement
{
    const float Width = 1672, Height = 941;
    readonly VisualElement[] lamps = new VisualElement[6];
    readonly VisualElement[] glints = new VisualElement[9];
    readonly VisualElement[] leaves = new VisualElement[18];

    public AcademyCourtyard(VisualElement background)
    {
        name = "autumn-light";
        pickingMode = PickingMode.Ignore;
        style.position = Position.Absolute;
        style.left = style.top = 0;
        style.width = Width;
        style.height = Height;
        style.transformOrigin = new TransformOrigin(0, 0);
        background.Add(this);
        background.RegisterCallback<GeometryChangedEvent>(e =>
        {
            float scale = Mathf.Max(e.newRect.width / Width, e.newRect.height / Height);
            style.scale = new Scale(new Vector3(scale, scale, 1));
            style.translate = new Translate((e.newRect.width - Width * scale) / 2,
                (e.newRect.height - Height * scale) / 2);
        });

        var halo = AcademyUi.Illustration("courtyard_fx", 0, 0, 256, 256);
        var star = AcademyUi.Illustration("courtyard_fx", 384, 0, 128, 128);
        var maple = AcademyUi.Illustration("courtyard_fx", 256, 0, 128, 128);
        var birch = AcademyUi.Illustration("courtyard_fx", 256, 128, 128, 128);
        var gold = new Color(1f, 0.76f, 0.26f);
        var ice = new Color(0.39f, 0.99f, 1f);
        lamps[0] = Part(halo, 122, 425, 220, gold);
        lamps[1] = Part(halo, 893, 526, 165, gold);
        lamps[2] = Part(halo, 1226, 365, 270, gold);
        lamps[3] = Part(halo, 1559, 517, 165, gold);
        lamps[4] = Part(halo, 1015, 602, 240, ice);
        lamps[5] = Part(halo, 1436, 602, 240, ice);
        for (int i = 0; i < glints.Length; i++)
            glints[i] = Part(star, i == 8 ? 1221 : i < 4 ? 1015 : 1436,
                i == 8 ? 138 : 602, i == 8 ? 64 : 14 + i % 3 * 5, Color.white);
        for (int i = 0; i < leaves.Length; i++)
            leaves[i] = Part(i % 3 == 0 ? birch : maple, 0, 0, 14 + (i * 13 % 27),
                i % 4 == 0 ? new Color(1f, 0.55f, 0.36f) : Color.white);
    }

    VisualElement Part(Sprite sprite, float x, float y, float side, Color tint)
    {
        var part = new VisualElement { pickingMode = PickingMode.Ignore };
        part.style.position = Position.Absolute;
        part.style.backgroundImage = new StyleBackground(sprite);
        part.style.unityBackgroundImageTintColor = tint;
        part.style.width = part.style.height = side;
        part.style.left = x - side / 2;
        part.style.top = y - side / 2;
        Add(part);
        return part;
    }

    public void Animate(float seconds)
    {
        float t = Mathf.Repeat(seconds, 12f) / 12f;
        float angle = t * 2f * Mathf.PI;
        for (int i = 0; i < lamps.Length; i++)
        {
            float pulse = Mathf.Sin(angle * (i < 4 ? 7 : 3) + i * 2.2f);
            lamps[i].style.opacity = 0.43f + 0.22f * pulse + 0.09f * Mathf.Sin(angle * 17 + i);
        }
        for (int i = 0; i < glints.Length; i++)
        {
            float life = Mathf.Repeat(t * (i == 8 ? 2 : 4) + i * 0.267f, 1f);
            float light = Mathf.Sin(life * Mathf.PI);
            glints[i].style.opacity = i == 8 ? Mathf.Pow(light, 12) : light * light;
            if (i < 8) glints[i].style.translate = new Translate(
                29 * Mathf.Sin(angle * 2 + i * 2.4f), 18 - 106 * life);
        }
        for (int i = 0; i < leaves.Length; i++)
        {
            float life = Mathf.Repeat(t * (i % 3 == 0 ? 2 : 1) + i * 0.618034f, 1f);
            float sway = life * Mathf.PI * 6 + i * 1.7f;
            float x = i * 421 % 1640 + 420 * life + 76 * Mathf.Sin(sway);
            float y = -42 + 894 * life + 17 * Mathf.Cos(sway * 2);
            var leaf = leaves[i];
            leaf.style.translate = new Translate(x, y);
            leaf.style.rotate = new Rotate(Angle.Degrees(i * 35 + 260 * life + 58 * Mathf.Sin(sway)));
            leaf.style.scale = new Scale(new Vector3(1, 0.24f + 0.76f * Mathf.Abs(Mathf.Cos(sway)), 1));
            leaf.style.opacity = Mathf.Clamp01(Mathf.Min(life, 1 - life) * 9) * 0.94f;
        }
    }
}
