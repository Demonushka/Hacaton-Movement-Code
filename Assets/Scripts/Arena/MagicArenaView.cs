using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Внешний вид бойцов, эффекты, подписи и шкалы арены.
public sealed partial class MagicArena
{
    private void Notice(Fighter f, string text, Color color)
    {
        f.Notice = text;
        f.NoticeTime = 0.9f;
        if (f.StatusLabel != null) f.StatusLabel.color = color;
    }

    private void Impact(Vector2 position, string prefix, Color color, float size, float duration)
    {
        if (effects.Count >= 80 || effectLayer == null) return;
        var image = Image(effectLayer, "Spell impact", position, Vector2.one * size, color, Sprite(prefix + "_1") ?? UiKit.Circle);
        effects.Add(new Effect { Image = image, Position = position, Duration = duration, Prefix = prefix, Color = color, Size = size });
    }

    private void FloatingText(Vector2 position, string value, Color color)
    {
        if (effects.Count >= 80) return;
        var text = AcademyUi.Text(effectLayer, value, position, new Vector2(140, 40), 29, color);
        effects.Add(new Effect { Text = text, Position = position, Duration = 0.65f, Color = color });
    }

    private void TickEffects(float dt)
    {
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            var fx = effects[i];
            fx.Age += dt;
            float progress = Mathf.Clamp01(fx.Age / fx.Duration);
            if (progress >= 1)
            {
                var obj = fx.Image != null ? fx.Image.gameObject : fx.Text.gameObject;
                obj.SetActive(false);
                DestroyOwned(obj);
                effects.RemoveAt(i);
                continue;
            }
            Color color = fx.Color;
            color.a *= 1 - progress * progress;
            if (fx.Image != null)
            {
                fx.Image.sprite = Sprite(fx.Prefix + "_" + (1 + Mathf.Min(3, (int)(progress * 4)))) ?? UiKit.Circle;
                fx.Image.color = color;
                fx.Image.rectTransform.sizeDelta = Vector2.one * fx.Size * Mathf.Lerp(0.42f, 1.48f, Mathf.Sqrt(progress));
            }
            else
            {
                fx.Text.color = color;
                fx.Text.rectTransform.anchoredPosition = fx.Position + Vector2.up * (progress * 48);
            }
        }
    }

    private void Render()
    {
        if (owned == null) return;
        clock.text = Mathf.CeilToInt(Mathf.Max(0, RoundSeconds - elapsed)).ToString();
        clock.color = RoundSeconds - elapsed < 15 ? new Color(1, 0.5f, 0.4f) : AcademyUi.Gold;
        if (!finished) announcement.text = Paused ? "ПАУЗА" : countdown > 0 ? "ПРИГОТОВЬТЕСЬ — " + Mathf.CeilToInt(countdown) : "";
        foreach (var f in fighters)
        {
            f.View.anchoredPosition = f.Position;
            f.Wake.enabled = f.DashTime > 0;
            if (f.Wake.enabled)
            {
                f.Wake.rectTransform.anchoredPosition = Vector2.up * 31 - f.DashDirection * 66;
                f.Wake.rectTransform.localRotation = Quaternion.FromToRotation(Vector3.left, f.DashDirection);
                f.Wake.color = new Color(1, 1, 1, Mathf.Clamp01(f.DashTime * 9));
            }
            f.Body.sprite = BodySprite(f);
            f.Body.rectTransform.localScale = new Vector3((f.Index == 0 ? f.Aim.x < 0 : f.Aim.x > 0) ? -1 : 1, 1, 1);
            f.Body.rectTransform.anchoredPosition = new Vector2(f.HitTime > 0 ? Mathf.Sin(f.HitTime * 100) * 5 : 0, 36 + (f.Velocity.sqrMagnitude > 100 && f.DashTime <= 0 ? Mathf.Sin(elapsed * 18) * 3 : 0));
            f.Body.color = f.HitTime > 0 ? new Color(1, 0.48f, 0.48f) : f.Invulnerable > 0 ? new Color(0.65f, 0.8f, 1, 0.65f) : Color.white;
            f.Shield.gameObject.SetActive(f.Guarding);
            f.Shield.rectTransform.anchoredPosition = f.Aim * 24;
            f.Shield.rectTransform.localScale = Vector3.one * (1f + 0.16f * Mathf.Clamp01(1f - f.GuardAge / 0.2f));
            f.Shield.color = f.ParryReady && f.GuardAge <= 0.16f ? new Color(1, 0.85f, 0.35f, 0.78f) : new Color(0.35f, 0.85f, 1, 0.45f);
            f.BarrierImage.gameObject.SetActive(f.Barrier > 0);
            f.BarrierImage.color = new Color(0.3f, 0.85f, 1, 0.15f + 0.08f * Mathf.Sin(elapsed * 8));
            f.ChargeFill.transform.parent.gameObject.SetActive(f.Charging);
            AcademyUi.Fill(f.ChargeFill, f.Charge / Mathf.Max(0.1f, spells["ChargedFireball"].ChargeTime));
            AcademyUi.Fill(f.HealthFill, f.Health / Mathf.Max(1, MaximumHealth));
            AcademyUi.Fill(f.GuardFill, f.GuardEnergy / GuardMaximum);
            AcademyUi.Fill(f.DashFill, 1 - f.DashCooldown / DodgeCooldown);
            string name = f.Index == 0 ? "Игрок" : Rank(Difficulty);
            f.HealthLabel.text = name + "     " + Mathf.CeilToInt(f.Health) + " / " + Mathf.CeilToInt(MaximumHealth);
            if (f.NoticeTime > 0) f.StatusLabel.text = f.Notice;
            else if (f.Charging) f.StatusLabel.text = "Заряд " + Mathf.RoundToInt(100 * f.Charge / Mathf.Max(0.1f, spells["ChargedFireball"].ChargeTime)) + "%";
            else
            {
                f.StatusLabel.color = AcademyUi.Cream;
                string shield = f.GuardLock > 0 ? "Щит " + Mathf.CeilToInt(f.GuardLock) + " с" : "";
                string dash = f.DashCooldown > 0 ? "Рывок " + Mathf.CeilToInt(f.DashCooldown) + " с" : "";
                f.StatusLabel.text = shield + (shield.Length > 0 && dash.Length > 0 ? "   ·   " : "") + dash;
            }
        }
    }

    private Sprite BodySprite(Fighter f)
    {
        string prefix = f.Index == 0 ? "cast" : "foe_atk";
        if (f.HitTime > 0)
            return Sprite(prefix + "_" + (1 + (int)((0.3f - f.HitTime) * 16) % 8)) ?? Sprite(f.Index == 0 ? "mage_battle_1" : "foe_idle");
        if (f.Guarding)
            return Sprite((f.Index == 0 ? "guard" : "foe_guard") + "_" + (1 + (int)(f.GuardAge * 14) % (f.Index == 0 ? 8 : 7))) ?? Sprite(f.Index == 0 ? "mage_battle_1" : "foe_idle");
        if (f.Pending != null)
            return Sprite(prefix + "_" + (1 + Mathf.Clamp((int)((1 - f.Windup / f.WindupTotal) * 5), 0, 4)));
        if (f.Charging) return Sprite(prefix + "_" + (1 + (int)(f.Charge * 8) % 3));
        if (f.Recovery > 0) return Sprite(prefix + "_" + (6 + Mathf.Clamp((int)((0.3f - f.Recovery) * 10), 0, 2)));
        if (f.Index == 0 && f.Velocity.sqrMagnitude > 100) return Sprite("mage_" + (1 + (int)(elapsed * 9) % 4)) ?? Sprite("mage_right");
        return Sprite(f.Index == 0 ? "mage_battle_1" : "foe_idle") ?? UiKit.Circle;
    }
}
