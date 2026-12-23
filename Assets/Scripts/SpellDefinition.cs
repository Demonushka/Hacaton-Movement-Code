using System;
using UnityEngine;

public enum ArenaSpellKind
{
    Projectile,
    Burst,
    Barrier
}

[CreateAssetMenu(fileName = "ArenaSpell", menuName = "Aetheria/Arena Spell")]
public sealed class SpellDefinition : ScriptableObject
{
    public string Key = "Fireball";
    public string DisplayName = "Огненный шар";
    public string RuneSequence = "";
    public ArenaSpellKind Kind = ArenaSpellKind.Projectile;
    [Min(0)] public float Damage = 12;
    [Min(1)] public float Speed = 560;
    [Min(0.05f)] public float Cooldown = 0.48f;
    [Min(0.05f)] public float Lifetime = 2.6f;
    [Min(2)] public float Radius = 13;
    public Color Color = new Color(1, 0.48f, 0.16f);
    public string FxPrefix = "fire";
    public string ImpactFxPrefix = "glitter";
    [Range(1, 16)] public int FrameCount = 4;
    [Min(0.08f)] public float Windup = 0.18f;
    [Min(0.05f)] public float Recovery = 0.22f;
    [Range(1, 9)] public int ProjectileCount = 1;
    [Range(0, 120)] public float SpreadDegrees = 0;
    [Min(0.1f)] public float ChargeTime = 1.25f;
    [Min(1)] public float ChargedDamageMultiplier = 2.4f;
    [Range(0.2f, 1)] public float SlowFactor = 1;
    [Min(0)] public float SlowDuration = 0;
    [Min(0.1f)] public float BarrierDuration = 3.2f;
    [Min(1)] public float BarrierCapacity = 48;

    public static readonly string[] DefaultKeys =
    {
        "Fireball", "ChargedFireball", "FireBurst", "IceShield", "ArcaneStrike"
    };

    public static SpellDefinition CreateDefault(string key)
    {
        if (Array.IndexOf(DefaultKeys, key) < 0)
            throw new ArgumentException("Unknown arena spell: " + key, nameof(key));
        var spell = CreateInstance<SpellDefinition>();
        spell.Key = key;
        spell.DisplayName = "Огненный шар";
        spell.name = key;
        switch (key)
        {
            case "ChargedFireball":
                spell.DisplayName = "Заряженный огненный шар";
                spell.Damage = 15;
                spell.Speed = 510;
                spell.Cooldown = 1.65f;
                spell.Radius = 19;
                spell.Windup = 0.24f;
                spell.Recovery = 0.3f;
                break;
            case "FireBurst":
                spell.DisplayName = "Огненный залп";
                spell.RuneSequence = "FFF";
                spell.Kind = ArenaSpellKind.Burst;
                spell.Damage = 18;
                spell.Speed = 600;
                spell.Cooldown = 2.5f;
                spell.Radius = 17;
                spell.ProjectileCount = 3;
                spell.SpreadDegrees = 24;
                spell.Windup = 0.26f;
                spell.Recovery = 0.3f;
                break;
            case "IceShield":
                spell.DisplayName = "Ледяной щит";
                spell.RuneSequence = "IIF";
                spell.Kind = ArenaSpellKind.Barrier;
                spell.Damage = 0;
                spell.Cooldown = 5.5f;
                spell.Color = new Color(0.32f, 0.86f, 1);
                spell.FxPrefix = "frost";
                spell.ImpactFxPrefix = "frost";
                spell.Windup = 0.16f;
                break;
            case "ArcaneStrike":
                spell.DisplayName = "Мистический удар";
                spell.RuneSequence = "FIA";
                spell.Damage = 29;
                spell.Speed = 850;
                spell.Cooldown = 3.1f;
                spell.Radius = 16;
                spell.Color = new Color(0.8f, 0.48f, 1);
                spell.FxPrefix = "violet";
                spell.ImpactFxPrefix = "shade";
                spell.Windup = 0.3f;
                spell.Recovery = 0.3f;
                spell.SlowFactor = 0.62f;
                spell.SlowDuration = 0.75f;
                break;
        }
        return spell;
    }

    private void OnValidate()
    {
        Damage = Mathf.Max(0, Damage);
        Speed = Mathf.Max(1, Speed);
        Cooldown = Mathf.Max(0.05f, Cooldown);
        Lifetime = Mathf.Max(0.05f, Lifetime);
        Radius = Mathf.Clamp(Radius, 2, 100);
        Windup = Mathf.Max(0.08f, Windup);
        Recovery = Mathf.Max(0.05f, Recovery);
        FrameCount = Mathf.Clamp(FrameCount, 1, 16);
        ProjectileCount = Mathf.Clamp(ProjectileCount, 1, 9);
        SpreadDegrees = Mathf.Clamp(SpreadDegrees, 0, 120);
        ChargeTime = Mathf.Max(0.1f, ChargeTime);
        ChargedDamageMultiplier = Mathf.Max(1, ChargedDamageMultiplier);
        SlowFactor = Mathf.Clamp(SlowFactor, 0.2f, 1);
        SlowDuration = Mathf.Max(0, SlowDuration);
        BarrierDuration = Mathf.Max(0.1f, BarrierDuration);
        BarrierCapacity = Mathf.Max(1, BarrierCapacity);
        Color.a = 1;
        Key = (Key ?? "").Trim();
        RuneSequence = (RuneSequence ?? "").Trim().ToUpperInvariant();
    }
}
