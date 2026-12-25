using UnityEngine;

[CreateAssetMenu(menuName = "Aetheria/Potion Theme")]
public sealed class PotionTheme : ScriptableObject
{
    public string TrackId;
    public string PotionId;
    public Color Primary = AcademyUi.Violet;
    public Color Secondary = AcademyUi.Cyan;
    public Color Glow = Color.white;
    public Color Veil = new Color(0.035f, 0.02f, 0.08f, 0.66f);
    [Range(0.25f, 1f)] public float NoteAlpha = 1f;
    [Range(0f, 1f)] public float Pulse = 0.5f;
    [Range(0, 14)] public int Sparkles = 8;

    public Color LaneColor(int lane) => lane == 0 ? Primary : Secondary;
}
