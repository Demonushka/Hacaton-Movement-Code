using UnityEngine;

// Наставник выдаёт те же команды, что и человек. Правила боя для них общие.
public sealed partial class MagicArena
{
    private Controls ReadAi(float dt)
    {
        var f = fighters[1];
        var opponent = fighters[0];
        aiDecision -= dt / Tempo;
        aiDefenseDelay = Mathf.Max(0, aiDefenseDelay - dt);
        Vector2 to = opponent.Position - f.Position;
        float distance = to.magnitude;
        Vector2 toward = Direction(f.Position, opponent.Position, f.Aim);
        Vector2 tangent = new Vector2(-toward.y, toward.x);
        float orbit = Mathf.Sin(elapsed * 0.62f) > 0 ? 1 : -1;
        // На большой дистанции подходим, вблизи отступаем. В остальное время движемся вбок.
        float approach = 0f;
        if (distance > 490) approach = 0.68f;
        else if (distance < 235) approach = -0.55f;

        var c = new Controls
        {
            Aim = Rotate(Direction(f.Position, opponent.Position + opponent.Velocity * 0.13f, f.Aim), aiAimError),
            Move = toward * approach + tangent * orbit * (0.18f + 0.11f * Difficulty)
        };
        foreach (var pillar in pillars)
        {
            Vector2 away = f.Position - pillar.Position;
            float gap = away.magnitude;
            if (gap < pillar.Radius + BodyRadius + 100)
                c.Move += (away.normalized + tangent * orbit * 0.65f) * (1 - Mathf.Clamp01((gap - pillar.Radius - BodyRadius) / 100));
        }
        if (f.Position.x < Left + 80) c.Move.x += 1;
        if (f.Position.x > Right - 80) c.Move.x -= 1;
        if (f.Position.y < Bottom + 65) c.Move.y += 1;
        if (f.Position.y > Top - 65) c.Move.y -= 1;
        c.Move = Vector2.ClampMagnitude(c.Move, 1);
        Shot danger = FindIncomingShot(f, out float soonest);
        // Пока наставник готовит выстрел, игроку проще прицелиться.
        bool exposed = f.Pending != null || f.Recovery > 0 || f.Charging;
        if (exposed) c.Move *= 0.12f;
        if (!exposed && danger != null && soonest < 0.36f / Tempo &&
            (f.Guarding || aiDefenseDelay <= 0))
        {
            c.Aim = -danger.Direction;
            if (Difficulty > 0 && !f.Guarding && f.DashCooldown <= 0 && soonest < 0.18f / Tempo && aiDefenseDelay <= 0)
            {
                c.Dodge = true;
                c.Move = new Vector2(-danger.Direction.y, danger.Direction.x) * orbit;
                aiDefenseDelay = 3.4f * Tempo;
            }
            else
            {
                c.Guard = (f.Guarding || soonest < 0.21f / Tempo) && f.GuardEnergy > 8 && f.GuardLock <= 0;
                if (c.Guard && !f.Guarding) aiDefenseDelay = 3.4f * Tempo;
            }
            aiChargeGoal = 0;
            aiDecision = Mathf.Max(aiDecision, 0.3f);
            return c;
        }
        if (f.Charging)
        {
            c.SecondaryHeld = f.Charge < aiChargeGoal;
            c.SecondaryReleased = !c.SecondaryHeld;
            return c;
        }
        if (aiDecision <= 0 && f.Pending == null && f.Recovery <= 0 && f.DashTime <= 0 && f.Stun <= 0)
        {
            aiDecision = UnityEngine.Random.Range(0.82f, 1.25f);
            float spread = Mathf.Lerp(4f, 8f, Mathf.InverseLerp(250f, 700f, distance));
            aiAimError = UnityEngine.Random.Range(-spread, spread) * Tempo;
            c.Aim = Rotate(toward, aiAimError);
            float choice = UnityEngine.Random.value;
            if (choice < 0.34f && Ready(f, "ChargedFireball"))
            {
                c.SecondaryPressed = c.SecondaryHeld = true;
                aiChargeGoal = UnityEngine.Random.Range(0.55f, 0.95f) * Mathf.Max(0.1f, spells["ChargedFireball"].ChargeTime);
            }
            else c.Primary = true;
        }
        return c;
    }

    // Отбрасываем свои выстрелы, промахи и снаряды за укрытием.
    private Shot FindIncomingShot(Fighter f, out float soonest)
    {
        Shot danger = null;
        soonest = 0.5f;
        foreach (var shot in shots)
        {
            if (shot.Owner == f.Index) continue;
            Vector2 offset = f.Position - shot.Position;
            float t = Vector2.Dot(offset, shot.Direction) / Mathf.Max(1, shot.Speed);
            if (t < 0 || t > soonest) continue;
            float miss = (offset - shot.Direction * t * shot.Speed).magnitude;
            if (miss > BodyRadius + shot.Radius + 38) continue;
            bool covered = false;
            foreach (var pillar in pillars)
                if (SegmentCircle(shot.Position, f.Position, pillar.Position, pillar.Radius + shot.Radius, out _)) { covered = true; break; }
            if (covered) continue;
            danger = shot;
            soonest = t;
        }
        return danger;
    }
}
