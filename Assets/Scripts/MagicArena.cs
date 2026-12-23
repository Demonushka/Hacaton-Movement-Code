using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class MagicArena : AcademyTrial
{
    [Min(1)] public float RoundSeconds = 90;
    [Min(1)] public float MaximumHealth = 120;
    [Min(50)] public float MoveSpeed = 255;
    private const float BodyRadius = 26;
    private const float Left = -680;
    private const float Right = 680;
    private const float Bottom = -250;
    private const float Top = 230;
    private const float DodgeCooldown = 1.65f;
    private const float GuardMaximum = 80;
    private static readonly string[] ControllerActions = { "Primary", "Secondary", "Guard", "Dodge", "RuneFire", "RuneIce", "RuneArcane" };
    private readonly Dictionary<string, SpellDefinition> spells = new Dictionary<string, SpellDefinition>(StringComparer.Ordinal);
    private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
    private readonly List<SpellDefinition> temporarySpells = new List<SpellDefinition>();
    private readonly List<Shot> shots = new List<Shot>();
    private readonly List<Effect> effects = new List<Effect>();
    private readonly List<Pillar> pillars = new List<Pillar>();
    private readonly Fighter[] fighters = new Fighter[2];
    private RectTransform owned;
    private RectTransform world;
    private RectTransform projectileLayer;
    private RectTransform effectLayer;
    private TMP_Text clock;
    private TMP_Text announcement;
    private bool local;
    private bool finished;
    private float elapsed;
    private float countdown;
    private float aiDecision;
    private float aiRuneDelay;
    private float aiChargeGoal;
    private float aiDefenseDelay;
    private float aiAimError;
    private string aiRunes = "";
    private int aiRuneIndex;

    private sealed class Fighter
    {
        public int Index;
        public Vector2 Position;
        public Vector2 Aim;
        public Vector2 Velocity;
        public Vector2 DashDirection;
        public bool ControllerAim;
        public Vector2 LastPointer;
        public bool PointerKnown;
        public float Health;
        public float GuardEnergy = GuardMaximum;
        public float GuardAge;
        public float GuardLock;
        public float GuardRest;
        public float ParryCooldown;
        public bool Guarding;
        public bool ParryReady;
        public float DashTime;
        public float DashCooldown;
        public float Invulnerable;
        public float HitTime;
        public float Stun;
        public float Recovery;
        public float SlowTime;
        public float SlowFactor = 1;
        public float BarrierTime;
        public float Barrier;
        public bool Charging;
        public float Charge;
        public float CastCharge;
        public SpellDefinition Pending;
        public float Windup;
        public float WindupTotal;
        public Vector2 CastAim;
        public string Runes = "";
        public float RuneTime;
        public string Notice = "";
        public float NoticeTime;
        public readonly Dictionary<string, float> Cooldowns = new Dictionary<string, float>(StringComparer.Ordinal);
        public RectTransform View;
        public Image Body;
        public Image Ground;
        public Image Wake;
        public Image Shield;
        public Image BarrierImage;
        public Image AimMarker;
        public Image Telegraph;
        public Image ChargeFill;
        public Image HealthFill;
        public Image GuardFill;
        public Image DashFill;
        public TMP_Text HealthLabel;
        public TMP_Text Status;
        public TMP_Text CooldownLabel;
        public TMP_Text RuneLabel;
        public int Casts;
        public int Projectiles;
        public int Hits;
        public int Blocks;
        public int Parries;
        public int Dodges;
        public int Combos;
        public float DamageDealt;
    }

    private struct Controls
    {
        public Vector2 Move;
        public Vector2 Aim;
        public bool Primary;
        public bool SecondaryPressed;
        public bool SecondaryHeld;
        public bool SecondaryReleased;
        public bool Guard;
        public bool Dodge;
        public bool Fire;
        public bool Ice;
        public bool Arcane;
    }

    private sealed class Shot
    {
        public int Owner;
        public SpellDefinition Spell;
        public Vector2 Position;
        public Vector2 Direction;
        public float Damage;
        public float Speed;
        public float Radius;
        public float Life;
        public float Age;
        public int Reflections;
        public RectTransform View;
        public Image Art;
        public Image Core;
    }

    private sealed class Effect
    {
        public Image Image;
        public TMP_Text Text;
        public Vector2 Position;
        public float Age;
        public float Duration;
        public string Prefix;
        public Color Color;
        public float Size;
    }

    private struct Pillar
    {
        public Vector2 Position;
        public float Radius;
    }

    public override void Initialize(RectTransform root, AetherInput input)
    {
        End();
        base.Initialize(root, input);
    }

    public override void Begin(int variant)
    {
        End();
        if (Root == null || Input == null)
            throw new InvalidOperationException("MagicArena.Initialize must precede Begin.");
        local = variant == 1;
        finished = false;
        elapsed = 0;
        countdown = 1.8f;
        aiDecision = 0.65f;
        aiDefenseDelay = 0;
        aiRuneDelay = 0;
        aiChargeGoal = 0;
        aiAimError = 0;
        aiRunes = "";
        aiRuneIndex = 0;
        base.SetPaused(false);
        LoadSpells();
        BuildArena();
        Running = true;
        Render();
    }

    public override void SetPaused(bool paused)
    {
        base.SetPaused(paused);
        if (announcement != null && Running)
            announcement.text = paused ? "ПАУЗА" : countdown > 0 ? "ПРИГОТОВЬТЕСЬ" : "";
    }

    public override void End()
    {
        base.End();
        if (owned != null)
        {
            owned.gameObject.SetActive(false);
            DestroyOwned(owned.gameObject);
        }
        owned = null;
        world = null;
        projectileLayer = null;
        effectLayer = null;
        clock = null;
        announcement = null;
        shots.Clear();
        effects.Clear();
        pillars.Clear();
        fighters[0] = fighters[1] = null;
        foreach (var spell in temporarySpells)
            if (spell != null) DestroyOwned(spell);
        temporarySpells.Clear();
        spells.Clear();
        sprites.Clear();
        aiRunes = "";
    }

    private void OnDestroy()
    {
        End();
    }

    private static void DestroyOwned(UnityEngine.Object value)
    {
        if (Application.isPlaying) Destroy(value);
        else DestroyImmediate(value);
    }

    private void LoadSpells()
    {
        var assets = Resources.LoadAll<SpellDefinition>("Spells");
        Array.Sort(assets, (a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
        foreach (var spell in assets)
        {
            if (spell == null || string.IsNullOrWhiteSpace(spell.Key)) continue;
            if (!spells.ContainsKey(spell.Key)) spells.Add(spell.Key, spell);
        }
        foreach (string key in SpellDefinition.DefaultKeys)
        {
            if (spells.ContainsKey(key)) continue;
            var spell = SpellDefinition.CreateDefault(key);
            spell.hideFlags = HideFlags.DontSave;
            spells.Add(key, spell);
            temporarySpells.Add(spell);
        }
        foreach (string prefix in new[] { "mage", "cast", "foe_atk", "guard", "foe_guard", "glitter", "shade", "frost" })
            for (int i = 1; i <= 8; i++) Sprite(prefix + "_" + i);
        foreach (var spell in spells.Values)
            for (int i = 1; i <= Mathf.Clamp(spell.FrameCount, 1, 16); i++) Sprite(spell.FxPrefix + "_" + i);
    }

    private Sprite Sprite(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (!sprites.TryGetValue(key, out var value))
        {
            value = AcademyUi.Sprite(key);
            sprites.Add(key, value);
        }
        return value;
    }

    private Image Image(Transform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
    {
        var image = AcademyUi.Image(parent, name, position, size, color, sprite);
        image.raycastTarget = false;
        return image;
    }

    private Image Circle(Transform parent, string name, Vector2 position, float diameter, Color color)
    {
        return Image(parent, name, position, Vector2.one * diameter, color, UiKit.Circle);
    }

    private void BuildArena()
    {
        owned = AcademyUi.Rect(Root, "Magic Arena", Vector2.zero, new Vector2(1600, 900));
        owned.SetSiblingIndex(1);
        Image(owned, "Backdrop", Vector2.zero, new Vector2(1600, 900), new Color(0.035f, 0.03f, 0.09f));
        var backdrop = AcademyUi.Background(owned, local ? "corridor" : "star_hall", 0.64f);
        backdrop.raycastTarget = false;
        world = AcademyUi.Rect(owned, "Arena world", Vector2.zero, new Vector2(1600, 900));
        var centre = new Vector2(0, -10);
        foreach (int side in new[] { -1, 1 })
        {
            Image(world, "Brass edge", centre + Vector2.right * 717 * side, new Vector2(4, 558), AcademyUi.Gold);
            Image(world, "Brass edge", centre + Vector2.up * 277 * side, new Vector2(1430, 4), AcademyUi.Gold);
        }
        Image(world, "Arena floor", centre, new Vector2(1430, 550), new Color(0.09f, 0.07f, 0.16f, 0.80f));
        var engraving = new Color(0.96f, 0.73f, 0.47f, 0.23f);
        AcademyUi.Ring(world, centre, 526, new Color(0.89f, 0.69f, 1, 0.31f));
        AcademyUi.Ring(world, centre, 310, new Color(1, 0.78f, 0.5f, 0.35f));
        for (int i = 0; i < 16; i++)
        {
            float angle = i * Mathf.PI / 8;
            var point = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 193;
            AcademyUi.Diamond(world, point, i % 4 == 0 ? 17 : 8, engraving);
        }
        foreach (int side in new[] { -1, 1 })
        {
            var crest = centre + Vector2.right * side * 475;
            AcademyUi.Ring(world, crest, 205, new Color(0.89f, 0.69f, 1, 0.34f));
            Image(world, "Inlaid line", crest, new Vector2(425, 2), engraving);
            AcademyUi.Diamond(world, crest, 23, engraving);
            Image(world, "Clock detail", new Vector2(side * 84, 351), new Vector2(28, 2), AcademyUi.Gold);
        }
        Circle(owned, "Clock well", new Vector2(0, 351), 89, AcademyUi.Ink);
        AcademyUi.Ring(owned, new Vector2(0, 351), 99, AcademyUi.Gold);
        AddPillar(new Vector2(0, 15), 42);
        AddPillar(new Vector2(-250, -135), 31);
        AddPillar(new Vector2(250, 135), 31);
        fighters[0] = CreateFighter(0, new Vector2(-470, -35), AcademyUi.Cyan);
        fighters[1] = CreateFighter(1, new Vector2(470, -35), new Color(1, 0.48f, 0.55f));
        projectileLayer = AcademyUi.Rect(world, "Projectiles", Vector2.zero, new Vector2(1600, 900));
        effectLayer = AcademyUi.Rect(world, "Impact effects", Vector2.zero, new Vector2(1600, 900));
        AcademyUi.Text(owned, local ? "МАГИЧЕСКАЯ АРЕНА — НА ДВОИХ" : "МАГИЧЕСКАЯ АРЕНА — ДУЭЛЬ С ИИ",
            AetherTouch.Active ? new Vector2(120, 420) : new Vector2(-440, 418), new Vector2(650, 42), 30, AcademyUi.Gold);
        clock = AcademyUi.Text(owned, "", new Vector2(0, 351), new Vector2(175, 65), 37, AcademyUi.Gold);
        announcement = AcademyUi.Text(owned, "ПРИГОТОВЬТЕСЬ", new Vector2(0, 228), new Vector2(590, 42), 26, AcademyUi.Gold);
        if (AetherTouch.Active) return;
        Image(owned, "Instruction band", new Vector2(0, -367), new Vector2(1600, 166), new Color(0.08f, 0.05f, 0.12f, 0.66f)).transform.SetSiblingIndex(world.GetSiblingIndex() + 1);
        AcademyUi.Text(owned, "FFF — Огненный залп · IIF — Ледяной щит · FIA — Мистический удар · Атака завершает комбо · Между рунами: 1 с", new Vector2(0, -438), new Vector2(1510, 24), 19, AcademyUi.Gold);
        AcademyUi.Text(owned, "Двигайтесь свободно · Укрытия гасят чары · Блокируйте лицом к атаке · Короткий блок отражает чары · Рывок спасает", new Vector2(0, -296), new Vector2(1480, 28), 19, AcademyUi.Cream);
    }

    private void AddPillar(Vector2 position, float radius)
    {
        pillars.Add(new Pillar { Position = position, Radius = radius });
        Circle(world, "Cover rim", position, radius * 2 + 8, new Color(0.53f, 0.43f, 0.72f));
        Circle(world, "Solid cover", position, radius * 2, new Color(0.18f, 0.13f, 0.29f));
        AcademyUi.Ring(world, position, radius * 1.8f, new Color(1, 0.83f, 0.53f, 0.65f));
        AcademyUi.Diamond(world, position, radius * 0.57f, AcademyUi.Gold);
    }

    private Fighter CreateFighter(int index, Vector2 position, Color color)
    {
        var f = new Fighter { Index = index, Position = position, Aim = index == 0 ? Vector2.right : Vector2.left, Health = Mathf.Max(1, MaximumHealth) };
        foreach (string key in spells.Keys) f.Cooldowns.Add(key, 0);
        f.View = AcademyUi.Rect(world, "Fighter " + (index + 1), position, new Vector2(140, 160));
        Image(f.View, "Foot shadow", new Vector2(0, -8), new Vector2(88, 27), new Color(0, 0, 0, 0.52f), UiKit.Circle);
        f.Wake = Image(f.View, "Dash trail", Vector2.zero, new Vector2(180, 62), Color.white, Sprite(index == 0 ? "frost" : "fire"));
        f.Ground = Circle(f.View, "Collision body", Vector2.zero, BodyRadius * 2, new Color(color.r, color.g, color.b, 0.48f));
        f.BarrierImage = Circle(f.View, "Ice barrier", Vector2.zero, 90, new Color(0.3f, 0.8f, 1, 0.25f));
        f.Shield = Circle(f.View, "Directional shield", Vector2.zero, 63, new Color(0.4f, 0.9f, 1, 0.5f));
        AcademyUi.Ring(f.Shield.transform, Vector2.zero, 75, new Color(0.72f, 1, 1, 0.95f));
        AcademyUi.Ring(f.BarrierImage.transform, Vector2.zero, 100, AcademyUi.Cyan);
        f.Body = Image(f.View, "Mage", new Vector2(0, 36), new Vector2(132, 145), Color.white, Sprite(index == 0 ? "mage_battle_1" : "foe_idle"));
        f.Body.preserveAspect = true;
        var edge = f.Body.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(0.055f, 0.03f, 0.1f, 0.83f);
        edge.effectDistance = new Vector2(2, -2);
        f.AimMarker = Circle(f.View, "Aim", f.Aim * 46, 11, color);
        f.Telegraph = Image(f.View, "Attack warning", Vector2.zero, new Vector2(330, 4), new Color(1, 0.56f, 0.24f, 0.7f));
        f.Telegraph.rectTransform.pivot = new Vector2(0, 0.5f);
        f.ChargeFill = AcademyUi.Bar(f.View, new Vector2(0, -40), new Vector2(74, 6), AcademyUi.Gold);
        AcademyUi.Text(f.View, index == 0 ? "Игрок 1" : local ? "Игрок 2" : "ИИ", new Vector2(0, 110), new Vector2(100, 25), 19, color);
        if (AetherTouch.Active)
        {
            float tx = index == 0 ? -400 : 400;
            Image(owned, "Health panel", new Vector2(tx, 334), new Vector2(536, 137), AcademyUi.Ink);
            f.HealthLabel = AcademyUi.Text(owned, "", new Vector2(tx, 384), new Vector2(500, 28), 20, color);
            f.HealthFill = AcademyUi.Bar(owned, new Vector2(tx, 362), new Vector2(480, 14), color);
            f.GuardFill = AcademyUi.Bar(owned, new Vector2(tx, 344), new Vector2(480, 7), AcademyUi.Cyan);
            f.CooldownLabel = AcademyUi.Text(owned, "", new Vector2(tx, 320), new Vector2(520, 24), 15, AcademyUi.Cream);
            f.RuneLabel = AcademyUi.Text(owned, "", new Vector2(tx, 292), new Vector2(520, 30), 20, color);
            f.DashFill = AcademyUi.Bar(owned, new Vector2(tx, 272), new Vector2(480, 6), AcademyUi.Gold);
            return f;
        }
        float x = index == 0 ? -430 : 430;
        Image(owned, "Health panel", new Vector2(x, 351), new Vector2(620, 89), AcademyUi.Ink);
        f.HealthLabel = AcademyUi.Text(owned, "", new Vector2(x, 369), new Vector2(570, 32), 24, color);
        f.HealthFill = AcademyUi.Bar(owned, new Vector2(x, 337), new Vector2(560, 17), color);
        f.GuardFill = AcademyUi.Bar(owned, new Vector2(x, 315), new Vector2(560, 7), AcademyUi.Cyan);
        Image(owned, "Spell panel", new Vector2(index == 0 ? -385 : 385, -366), new Vector2(745, 119), AcademyUi.Ink);
        float hx = index == 0 ? -385 : 385;
        f.CooldownLabel = AcademyUi.Text(owned, "", new Vector2(hx, -327), new Vector2(715, 28), 18, AcademyUi.Cream);
        f.RuneLabel = AcademyUi.Text(owned, "", new Vector2(hx, -357), new Vector2(715, 28), 22, color);
        string controls = index == 0
            ? "Ход: " + Input.Binding("Move") + " · Прицел: мышь · Атака: " + Input.Binding("Primary") + "/ЛКМ · Заряд: " + Input.Binding("Secondary") + "/ПКМ\n"
                + "F: " + Input.Binding("RuneFire") + " · I: " + Input.Binding("RuneIce") + " · A: " + Input.Binding("RuneArcane")
                + " · Блок: " + Input.Binding("Guard") + " · Рывок: " + Input.Binding("Dodge")
            : local ? "Ход: стрелки · Атака: Num0 · Заряд: Num. · Или геймпад\nF: Num1 · I: Num2 · A: Num3 · Блок: правый Ctrl · Рывок: правый Shift"
                : "ИИ: те же заклинания и здоровье\nБлок, отражение и рывок — как у игрока";
        f.Status = AcademyUi.Text(owned, controls, new Vector2(hx, -395), new Vector2(715, 46), 18, AcademyUi.Cream);
        f.DashFill = AcademyUi.Bar(owned, new Vector2(hx, -422), new Vector2(700, 4), AcademyUi.Gold);
        return f;
    }

    private void Update()
    {
        if (!Running || Paused || owned == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.15f);
        if (dt <= 0) return;
        if (countdown > 0)
        {
            countdown = Mathf.Max(0, countdown - dt);
            Render();
            return;
        }
        Controls first = ReadHuman(fighters[0]);
        Controls second = local ? ReadHuman(fighters[1]) : ReadAi(dt);
        ApplyControls(fighters[0], first);
        ApplyControls(fighters[1], second);
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.0125f));
        float step = dt / steps;
        for (int i = 0; i < steps && Running; i++)
        {
            elapsed += step;
            TickFighter(fighters[0], first, step);
            TickFighter(fighters[1], second, step);
            SeparateFighters();
            TickShots(step);
            TickEffects(step);
            CheckResult();
        }
        if (owned != null && fighters[0] != null) Render();
    }

    private Controls ReadHuman(Fighter f)
    {
        int player = f.Index;
        Vector2 move = Vector2.ClampMagnitude(Input.Vector("Move", player), 1);
        Vector2 stick = Input.Vector("Aim", player);
        Vector2 aim = f.Aim;
        if (AetherTouch.Active && (Input.Held("Primary", player) || Input.Pressed("Primary", player) || !Input.HasTouchAim(player)))
            aim = stick.sqrMagnitude > 0.06f ? stick.normalized : Direction(f.Position, fighters[1 - player].Position, aim);
        else if (player == 1)
            aim = stick.sqrMagnitude > 0.04f ? stick.normalized : Direction(f.Position, fighters[0].Position, aim);
        else
        {
            Vector2 pointer = Input.HasTouchAim(player) ? Input.TouchAim(player) : Input.PointerLocal(Root);
            bool pointerMoved = f.PointerKnown && (pointer - f.LastPointer).sqrMagnitude > 4;
            f.LastPointer = pointer;
            f.PointerKnown = true;
            if (local) f.ControllerAim = false;
            else
            {
                if (pointerMoved || Input.Pressed("Primary") && Input.Action("Primary").activeControl?.device is Mouse)
                    f.ControllerAim = false;
                if (stick.sqrMagnitude > 0.04f || move.sqrMagnitude > 0.01f && Input.Action("Move").activeControl?.device is Gamepad)
                    f.ControllerAim = true;
                foreach (string action in ControllerActions)
                    if (Input.Held(action) && Input.Action(action).activeControl?.device is Gamepad) f.ControllerAim = true;
            }
            if (!f.ControllerAim) aim = Direction(f.Position, pointer, aim);
            else if (stick.sqrMagnitude > 0.04f) aim = stick.normalized;
        }
        return new Controls
        {
            Move = move, Aim = aim,
            Primary = Input.Pressed("Primary", player),
            SecondaryPressed = Input.Pressed("Secondary", player),
            SecondaryHeld = Input.Held("Secondary", player),
            SecondaryReleased = Input.Released("Secondary", player),
            Guard = Input.Held("Guard", player), Dodge = Input.Pressed("Dodge", player),
            Fire = Input.Pressed("RuneFire", player), Ice = Input.Pressed("RuneIce", player), Arcane = Input.Pressed("RuneArcane", player)
        };
    }

    private Controls ReadAi(float dt)
    {
        var f = fighters[1];
        var opponent = fighters[0];
        aiDecision -= dt;
        aiDefenseDelay = Mathf.Max(0, aiDefenseDelay - dt);
        aiRuneDelay -= dt;
        Vector2 to = opponent.Position - f.Position;
        float distance = to.magnitude;
        Vector2 toward = Direction(f.Position, opponent.Position, f.Aim);
        Vector2 tangent = new Vector2(-toward.y, toward.x);
        float orbit = Mathf.Sin(elapsed * 0.62f) > 0 ? 1 : -1;
        var c = new Controls
        {
            Aim = Rotate(Direction(f.Position, opponent.Position + opponent.Velocity * 0.13f, f.Aim), aiAimError),
            Move = toward * (distance > 490 ? 0.9f : distance < 285 ? -1 : 0.05f) + tangent * orbit * 0.66f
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
        Shot danger = null;
        float soonest = 0.5f;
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
        if (danger != null && soonest < 0.36f)
        {
            c.Aim = -danger.Direction;
            if (f.DashCooldown <= 0 && soonest < 0.24f && aiDefenseDelay <= 0)
            {
                c.Dodge = true;
                c.Move = new Vector2(-danger.Direction.y, danger.Direction.x) * orbit;
                aiDefenseDelay = 0.75f;
            }
            else c.Guard = soonest < 0.25f && f.GuardEnergy > 8;
            aiRunes = "";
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
        if (aiRunes.Length > 0)
        {
            if (aiRuneDelay <= 0)
            {
                if (aiRuneIndex < aiRunes.Length)
                {
                    char rune = aiRunes[aiRuneIndex++];
                    c.Fire = rune == 'F'; c.Ice = rune == 'I'; c.Arcane = rune == 'A';
                    aiRuneDelay = 0.15f;
                }
                else { c.Primary = true; aiRunes = ""; aiDecision = UnityEngine.Random.Range(0.5f, 0.95f); }
            }
            return c;
        }
        if (aiDecision <= 0 && f.Pending == null && f.Recovery <= 0 && f.DashTime <= 0 && f.Stun <= 0)
        {
            aiDecision = UnityEngine.Random.Range(0.58f, 1.05f);
            float spread = Mathf.Lerp(4f, 8f, Mathf.InverseLerp(250f, 700f, distance));
            aiAimError = UnityEngine.Random.Range(-spread, spread);
            c.Aim = Rotate(toward, aiAimError);
            float choice = UnityEngine.Random.value;
            string combo = f.Health < MaximumHealth * 0.45f && f.Barrier <= 0 && Ready(f, "IceShield") ? "IIF"
                : Ready(f, "ArcaneStrike") && distance > 340 ? "FIA" : Ready(f, "FireBurst") ? "FFF" : "";
            if (choice < 0.38f && combo.Length > 0)
            {
                aiRunes = combo;
                aiRuneIndex = 0;
                aiRuneDelay = 0;
                f.Runes = "";
            }
            else if (choice < 0.68f && Ready(f, "ChargedFireball"))
            {
                c.SecondaryPressed = c.SecondaryHeld = true;
                aiChargeGoal = UnityEngine.Random.Range(0.55f, 0.95f) * Mathf.Max(0.1f, spells["ChargedFireball"].ChargeTime);
            }
            else c.Primary = true;
        }
        return c;
    }

    private void ApplyControls(Fighter f, Controls c)
    {
        if (c.Aim.sqrMagnitude > 0.01f) f.Aim = c.Aim.normalized;
        if (f.Runes.Length > 0 && elapsed - f.RuneTime > 1) f.Runes = "";
        if (c.Fire) AddRune(f, 'F');
        if (c.Ice) AddRune(f, 'I');
        if (c.Arcane) AddRune(f, 'A');
        bool canGuard = c.Guard && f.DashTime <= 0 && f.Stun <= 0 && f.GuardLock <= 0 && f.GuardEnergy > 0;
        if (canGuard && !f.Guarding)
        {
            f.GuardAge = 0;
            f.ParryReady = f.ParryCooldown <= 0;
            if (f.ParryReady) f.ParryCooldown = 0.6f;
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("shield", 0.85f, 0.55f);
            CancelCast(f);
        }
        f.Guarding = canGuard;
        if (c.Dodge && f.DashCooldown <= 0 && f.Stun <= 0)
        {
            f.DashDirection = c.Move.sqrMagnitude > 0.02f ? c.Move.normalized : f.Aim;
            f.DashTime = 0.2f;
            f.DashCooldown = DodgeCooldown;
            f.Invulnerable = Mathf.Max(f.Invulnerable, 0.26f);
            f.Guarding = false;
            f.Dodges++;
            CancelCast(f);
            Impact(f.Position, "shade", AcademyUi.Violet, 75, 0.25f);
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("dash", 0.95f + UnityEngine.Random.value * 0.15f, 0.8f);
        }
        if (f.Guarding || f.DashTime > 0 || f.Stun > 0) return;
        if (c.Primary)
        {
            if (f.Runes.Length > 0)
            {
                SpellDefinition combo = FindCombo(f.Runes);
                if (f.Runes.Length == 3 && combo != null)
                {
                    if (StartCast(f, combo, 0)) f.Runes = "";
                }
                else Notice(f, f.Runes.Length < 3 ? "Сначала введите три руны" : "Неизвестная комбинация рун", AcademyUi.Gold);
            }
            else if (!f.Charging) StartCast(f, spells["Fireball"], 0);
        }
        if (c.SecondaryPressed && !f.Charging && f.Runes.Length == 0 && f.Pending == null && f.Recovery <= 0 && Ready(f, "ChargedFireball"))
        {
            f.Charging = true;
            f.Charge = 0;
        }
        if (f.Charging && (c.SecondaryReleased || !c.SecondaryHeld))
        {
            float charge = Mathf.Clamp01(f.Charge / Mathf.Max(0.1f, spells["ChargedFireball"].ChargeTime));
            f.Charging = false;
            StartCast(f, spells["ChargedFireball"], charge);
        }
    }

    private void AddRune(Fighter f, char rune)
    {
        if (f.Runes.Length == 3) f.Runes = f.Runes.Substring(1);
        f.Runes += rune;
        f.RuneTime = elapsed;
        f.Charging = false;
        f.NoticeTime = 0;
    }

    private SpellDefinition FindCombo(string sequence)
    {
        foreach (string key in SpellDefinition.DefaultKeys)
            if (spells[key].RuneSequence == sequence) return spells[key];
        return null;
    }

    private static bool Ready(Fighter f, string key)
    {
        return f.Cooldowns.TryGetValue(key, out float value) && value <= 0;
    }

    private bool StartCast(Fighter f, SpellDefinition spell, float charge)
    {
        if (f.Pending != null || f.Recovery > 0 || f.Charging || !Ready(f, spell.Key)) return false;
        f.Pending = spell;
        f.WindupTotal = Mathf.Max(local || f.Index == 0 ? 0.12f : 0.34f, spell.Windup);
        f.Windup = f.WindupTotal;
        f.CastAim = f.Aim;
        f.CastCharge = charge;
        f.Cooldowns[spell.Key] = Mathf.Max(0.05f, spell.Cooldown);
        f.Notice = spell.DisplayName;
        f.NoticeTime = f.WindupTotal + 0.4f;
        return true;
    }

    private static void CancelCast(Fighter f)
    {
        if (f.Pending != null) f.Recovery = Mathf.Max(f.Recovery, 0.12f);
        f.Pending = null;
        f.Charging = false;
        f.Charge = 0;
    }

    private void TickFighter(Fighter f, Controls c, float dt)
    {
        f.DashCooldown = Down(f.DashCooldown, dt);
        f.Invulnerable = Down(f.Invulnerable, dt);
        f.HitTime = Down(f.HitTime, dt);
        f.Stun = Down(f.Stun, dt);
        f.Recovery = Down(f.Recovery, dt);
        f.GuardLock = Down(f.GuardLock, dt);
        f.GuardRest = Down(f.GuardRest, dt);
        f.ParryCooldown = Down(f.ParryCooldown, dt);
        f.SlowTime = Down(f.SlowTime, dt);
        f.NoticeTime = Down(f.NoticeTime, dt);
        f.BarrierTime = Down(f.BarrierTime, dt);
        if (f.BarrierTime <= 0) f.Barrier = 0;
        foreach (string key in spells.Keys) f.Cooldowns[key] = Down(f.Cooldowns[key], dt);
        if (f.Runes.Length > 0 && elapsed - f.RuneTime > 1) f.Runes = "";
        if (f.Guarding)
        {
            f.GuardAge += dt;
            f.GuardEnergy = Mathf.Max(0, f.GuardEnergy - dt * 12);
            f.GuardRest = 0.65f;
            if (f.GuardEnergy <= 0) BreakGuard(f);
        }
        else if (f.GuardRest <= 0) f.GuardEnergy = Mathf.Min(GuardMaximum, f.GuardEnergy + dt * 23);
        if (f.Charging) f.Charge = Mathf.Min(f.Charge + dt, Mathf.Max(0.1f, spells["ChargedFireball"].ChargeTime));
        Vector2 previous = f.Position;
        if (f.DashTime > 0)
        {
            f.Position += f.DashDirection * (dt * 1030);
            f.DashTime = Down(f.DashTime, dt);
        }
        else if (f.Stun <= 0)
        {
            float speed = Mathf.Max(50, MoveSpeed);
            if (f.Guarding) speed *= 0.42f;
            if (f.Charging) speed *= 0.64f;
            if (f.Pending != null) speed *= 0.58f;
            if (f.SlowTime > 0) speed *= Mathf.Clamp(f.SlowFactor, 0.2f, 1);
            f.Position += Vector2.ClampMagnitude(c.Move, 1) * (dt * speed);
        }
        f.Position = Constrain(f.Position);
        f.Velocity = (f.Position - previous) / dt;
        if (f.Pending != null)
        {
            f.Windup -= dt;
            if (f.Windup <= 0) ReleaseSpell(f);
        }
    }

    private void ReleaseSpell(Fighter f)
    {
        var spell = f.Pending;
        f.Pending = null;
        f.Recovery = Mathf.Max(0.05f, spell.Recovery);
        f.Casts++;
        if (!string.IsNullOrEmpty(spell.RuneSequence)) f.Combos++;
        if (spell.Kind == ArenaSpellKind.Barrier)
        {
            f.Barrier = Mathf.Max(1, spell.BarrierCapacity);
            f.BarrierTime = Mathf.Max(0.1f, spell.BarrierDuration);
            Impact(f.Position, spell.FxPrefix, spell.Color, 125, 0.45f);
            return;
        }
        AetheriaAudio.Instance?.PlaySfx("dash", 1.35f, 0.32f);
        int count = Mathf.Clamp(spell.ProjectileCount, 1, 9);
        float spread = Mathf.Clamp(spell.SpreadDegrees, 0, 120);
        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0 : Mathf.Lerp(-spread * 0.5f, spread * 0.5f, (float)i / (count - 1));
            Launch(f, spell, Rotate(f.CastAim, angle), f.CastCharge);
        }
    }

    private void Launch(Fighter f, SpellDefinition spell, Vector2 direction, float charge)
    {
        if (shots.Count >= 96) return;
        float radius = Mathf.Clamp(spell.Radius, 2, 100) * Mathf.Lerp(1, 1.25f, charge);
        Vector2 position = f.Position + direction * (BodyRadius + radius + 5);
        var view = AcademyUi.Rect(projectileLayer, spell.Key + " projectile", position, Vector2.one * radius * 2);
        AcademyUi.Ring(view, Vector2.zero, radius * 3, new Color(1, 0.93f, 0.75f, 0.75f));
        var core = Circle(view, "Visible hit radius", Vector2.zero, radius * 2, spell.Color);
        var art = Image(view, "Animated spell", Vector2.zero, Vector2.one * radius * 6, Color.white, Sprite(spell.FxPrefix + "_1"));
        art.preserveAspect = true;
        shots.Add(new Shot
        {
            Owner = f.Index, Spell = spell, Position = position, Direction = direction.normalized,
            Damage = Mathf.Max(0, spell.Damage) * Mathf.Lerp(1, Mathf.Max(1, spell.ChargedDamageMultiplier), charge),
            Speed = Mathf.Max(1, spell.Speed) * Mathf.Lerp(1, 1.15f, charge), Radius = radius,
            Life = Mathf.Max(0.05f, spell.Lifetime), View = view, Art = art, Core = core
        });
        f.Projectiles++;
    }

    private Vector2 Constrain(Vector2 position)
    {
        position.x = Mathf.Clamp(position.x, Left, Right);
        position.y = Mathf.Clamp(position.y, Bottom, Top);
        foreach (var pillar in pillars)
        {
            Vector2 delta = position - pillar.Position;
            float radius = pillar.Radius + BodyRadius;
            if (delta.sqrMagnitude < radius * radius)
                position = pillar.Position + (delta.sqrMagnitude > 0.001f ? delta.normalized : Vector2.up) * radius;
        }
        position.x = Mathf.Clamp(position.x, Left, Right);
        position.y = Mathf.Clamp(position.y, Bottom, Top);
        return position;
    }

    private void SeparateFighters()
    {
        Vector2 delta = fighters[1].Position - fighters[0].Position;
        float distance = delta.magnitude;
        if (distance >= BodyRadius * 2) return;
        Vector2 push = (distance > 0.001f ? delta / distance : Vector2.right) * ((BodyRadius * 2 - distance) * 0.5f);
        fighters[0].Position = Constrain(fighters[0].Position - push);
        fighters[1].Position = Constrain(fighters[1].Position + push);
    }

    private void TickShots(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot shot = shots[i];
            shot.Age += dt;
            shot.Life -= dt;
            Vector2 next = shot.Position + shot.Direction * (shot.Speed * dt);
            if (shot.Life <= 0)
            {
                shot.View.gameObject.SetActive(false);
                DestroyOwned(shot.View.gameObject);
                shots.RemoveAt(i);
                continue;
            }
            bool remove = false;
            float nearest = 1;
            bool coverHit = false;
            foreach (var pillar in pillars)
            {
                if (!SegmentCircle(shot.Position, next, pillar.Position, pillar.Radius + shot.Radius, out float t) || t > nearest) continue;
                nearest = t;
                coverHit = true;
            }
            var target = fighters[1 - shot.Owner];
            float hitTime = 0;
            bool targetHit = target.Health > 0 && target.Invulnerable <= 0 && SegmentCircle(shot.Position, next, target.Position, BodyRadius + shot.Radius, out hitTime);
            if (targetHit)
            {
                if (!coverHit || hitTime < nearest)
                {
                    shot.Position = Vector2.Lerp(shot.Position, next, hitTime);
                    remove = ResolveHit(shot, target);
                    coverHit = false;
                    next = shot.Position;
                }
            }
            if (coverHit)
            {
                next = Vector2.Lerp(shot.Position, next, nearest);
                Impact(next, shot.Spell.ImpactFxPrefix, shot.Spell.Color, 60, 0.24f);
                remove = true;
            }
            shot.Position = next;
            if (next.x < Left - 22 || next.x > Right + 22 || next.y < Bottom - 22 || next.y > Top + 22) remove = true;
            if (remove)
            {
                shot.View.gameObject.SetActive(false);
                DestroyOwned(shot.View.gameObject);
                shots.RemoveAt(i);
                continue;
            }
            shot.View.anchoredPosition = shot.Position;
            shot.Art.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(shot.Direction.y, shot.Direction.x) * Mathf.Rad2Deg + 180);
            shot.Art.sprite = Sprite(shot.Spell.FxPrefix + "_" + (1 + (int)(shot.Age * 14) % Mathf.Clamp(shot.Spell.FrameCount, 1, 16))) ?? UiKit.Circle;
            shot.Core.color = Color.Lerp(shot.Spell.Color, Color.white, 0.2f + 0.12f * Mathf.Sin(shot.Age * 24));
        }
    }

    private bool ResolveHit(Shot shot, Fighter target)
    {
        bool front = Vector2.Dot(target.Aim, -shot.Direction) > 0.1f;
        if (target.Guarding && front && target.ParryReady && target.GuardAge <= 0.16f && shot.Reflections < 4)
        {
            target.ParryReady = false;
            target.Parries++;
            target.GuardEnergy = Mathf.Min(GuardMaximum, target.GuardEnergy + 8);
            int originalOwner = shot.Owner;
            shot.Owner = target.Index;
            shot.Direction = Direction(target.Position, fighters[originalOwner].Position, -shot.Direction);
            shot.Position = target.Position + shot.Direction * (BodyRadius + shot.Radius + 6);
            shot.Damage *= 1.15f;
            shot.Speed *= 1.08f;
            shot.Life = Mathf.Max(shot.Life, 0.7f);
            shot.Reflections++;
            Impact(target.Position, "glitter", AcademyUi.Gold, 105, 0.3f);
            Notice(target, "ПАРИРОВАНИЕ — атака отражена", AcademyUi.Gold);
            return false;
        }
        if (target.Barrier > 0)
        {
            target.Barrier = Mathf.Max(0, target.Barrier - shot.Damage);
            target.Blocks++;
            Impact(target.Position, "frost", AcademyUi.Cyan, 95, 0.3f);
            Notice(target, "Ледяной щит поглотил удар", AcademyUi.Cyan);
            return true;
        }
        if (target.Guarding && front)
        {
            target.GuardEnergy = Mathf.Max(0, target.GuardEnergy - shot.Damage * 1.4f);
            target.GuardRest = 0.9f;
            target.Blocks++;
            Impact(target.Position, "glitter", AcademyUi.Cyan, 80, 0.25f);
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("shield", 1.1f, 0.8f);
            if (target.GuardEnergy <= 0) BreakGuard(target);
            else Notice(target, "БЛОК", AcademyUi.Cyan);
            return true;
        }
        float damage = Mathf.Min(target.Health, Mathf.Max(0, shot.Damage));
        target.Health = Mathf.Max(0, target.Health - damage);
        target.Invulnerable = 0.22f;
        target.HitTime = 0.3f;
        target.Stun = 0.13f;
        target.Guarding = false;
        target.GuardRest = 0.9f;
        CancelCast(target);
        if (shot.Spell.SlowDuration > 0)
        {
            target.SlowTime = Mathf.Max(0, shot.Spell.SlowDuration);
            target.SlowFactor = Mathf.Clamp(shot.Spell.SlowFactor, 0.2f, 1);
        }
        var attacker = fighters[shot.Owner];
        attacker.Hits++;
        attacker.DamageDealt += damage;
        Impact(target.Position, shot.Spell.ImpactFxPrefix, shot.Spell.Color, 105, 0.34f);
        if (AetheriaAudio.Instance != null)
            AetheriaAudio.Instance.PlaySfx(damage >= MaximumHealth * 0.14f ? "hit" : "bump",
                0.9f + UnityEngine.Random.value * 0.2f, Mathf.Clamp01(0.55f + damage / 90f));
        FloatingText(target.Position + new Vector2(0, 72), "-" + Mathf.CeilToInt(damage), shot.Spell.Color);
        Notice(target, "ПОПАДАНИЕ", shot.Spell.Color);
        return true;
    }

    private void BreakGuard(Fighter f)
    {
        f.Guarding = false;
        f.ParryReady = false;
        f.GuardLock = 0.85f;
        f.Stun = Mathf.Max(f.Stun, 0.28f);
        f.GuardRest = 0.9f;
        Notice(f, "БЛОК ПРОБИТ", new Color(1, 0.45f, 0.4f));
    }

    private void Notice(Fighter f, string text, Color color)
    {
        f.Notice = text;
        f.NoticeTime = 0.9f;
        if (f.RuneLabel != null) f.RuneLabel.color = color;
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
            f.AimMarker.rectTransform.anchoredPosition = f.Aim * (f.Pending != null ? 62f : 46f);
            f.Ground.color = f.Index == 0 ? new Color(0.32f, 0.88f, 1, 0.5f) : new Color(1, 0.48f, 0.55f, 0.5f);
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
            f.Telegraph.gameObject.SetActive(f.Pending != null);
            if (f.Pending != null)
            {
                f.Telegraph.rectTransform.anchoredPosition = f.CastAim * 37;
                f.Telegraph.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(f.CastAim.y, f.CastAim.x) * Mathf.Rad2Deg);
                Color warning = f.Pending.Color;
                warning.a = Mathf.Lerp(0.3f, 0.9f, 1 - f.Windup / f.WindupTotal);
                f.Telegraph.color = warning;
            }
            f.ChargeFill.transform.parent.gameObject.SetActive(f.Charging);
            AcademyUi.Fill(f.ChargeFill, f.Charge / Mathf.Max(0.1f, spells["ChargedFireball"].ChargeTime));
            AcademyUi.Fill(f.HealthFill, f.Health / Mathf.Max(1, MaximumHealth));
            AcademyUi.Fill(f.GuardFill, f.GuardEnergy / GuardMaximum);
            AcademyUi.Fill(f.DashFill, 1 - f.DashCooldown / DodgeCooldown);
            string name = f.Index == 0 ? "Игрок 1" : local ? "Игрок 2" : "ИИ";
            f.HealthLabel.text = name + "   Здоровье " + Mathf.CeilToInt(f.Health) + " / " + Mathf.CeilToInt(MaximumHealth) + "   Блок " + Mathf.CeilToInt(f.GuardEnergy);
            f.CooldownLabel.text = "Атака: " + Cooldown(f, "Fireball") + "   Заряд: " + Cooldown(f, "ChargedFireball") + "   FFF: " + Cooldown(f, "FireBurst") + "   IIF: " + Cooldown(f, "IceShield") + "   FIA: " + Cooldown(f, "ArcaneStrike");
            if (f.Runes.Length > 0)
            {
                f.RuneLabel.text = "Руны  " + f.Runes + new string('·', 3 - f.Runes.Length) + "   " + Mathf.Max(0, 1 - elapsed + f.RuneTime).ToString("0.0") + " с — " + (f.NoticeTime > 0 ? f.Notice : "нажмите атаку");
                f.RuneLabel.color = AcademyUi.Gold;
            }
            else if (f.NoticeTime > 0) f.RuneLabel.text = f.Notice;
            else if (f.Charging) f.RuneLabel.text = "Заряд " + Mathf.RoundToInt(100 * f.Charge / Mathf.Max(0.1f, spells["ChargedFireball"].ChargeTime)) + "% — отпустите кнопку заряда";
            else f.RuneLabel.text = "Рывок " + (f.DashCooldown <= 0 ? "готов" : f.DashCooldown.ToString("0.0") + " с") + (f.Barrier > 0 ? "   Ледяной щит " + Mathf.CeilToInt(f.Barrier) : "   Блок на 0,16 с: отражение");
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

    private static string Cooldown(Fighter f, string key)
    {
        float value = f.Cooldowns[key];
        return value <= 0 ? "готово" : value.ToString("0.0");
    }

    private void CheckResult()
    {
        if (finished || !Running) return;
        if (fighters[0].Health > 0 && fighters[1].Health > 0 && elapsed < Mathf.Max(1, RoundSeconds)) return;
        finished = true;
        float difference = fighters[0].Health - fighters[1].Health;
        bool draw = Mathf.Abs(difference) < 0.5f;
        bool success = !draw && difference > 0;
        string title = draw ? "Ничья" : local ? success ? "Победа игрока 1" : "Победа игрока 2" : success ? "Победа" : "Поражение";
        string reason = elapsed >= Mathf.Max(1, RoundSeconds) ? "Время вышло — решает запас здоровья" : "Нокаут";
        var stats = new StringBuilder();
        stats.Append(reason).Append(" · ").Append(elapsed.ToString("0.0")).Append(" с\n");
        foreach (var f in fighters)
        {
            stats.Append(f.Index == 0 ? "Игрок 1" : local ? "Игрок 2" : "ИИ").Append(": ОЗ ").Append(Mathf.CeilToInt(f.Health))
                .Append(" · урон ").Append(f.DamageDealt.ToString("0.0")).Append(" · чары ").Append(f.Casts)
                .Append(" · снаряды ").Append(f.Projectiles).Append(" · попадания ").Append(f.Hits)
                .Append(" · комбо ").Append(f.Combos).Append(" · блоки ").Append(f.Blocks)
                .Append(" · парирования ").Append(f.Parries).Append(" · рывки ").Append(f.Dodges).Append('\n');
        }
        announcement.text = title.ToUpperInvariant();
        Finish(success, title, stats.ToString().TrimEnd());
    }

    private static float Down(float value, float dt)
    {
        return Mathf.Max(0, value - dt);
    }

    private static Vector2 Direction(Vector2 from, Vector2 to, Vector2 fallback)
    {
        Vector2 delta = to - from;
        return delta.sqrMagnitude > 4 ? delta.normalized : fallback;
    }

    private static Vector2 Rotate(Vector2 direction, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);
        return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
    }

    private static bool SegmentCircle(Vector2 from, Vector2 to, Vector2 center, float radius, out float time)
    {
        Vector2 offset = from - center;
        Vector2 delta = to - from;
        float c = Vector2.Dot(offset, offset) - radius * radius;
        time = 0;
        if (c <= 0) return true;
        float a = Vector2.Dot(delta, delta);
        if (a <= 0.00001f) return false;
        float b = Vector2.Dot(offset, delta);
        float discriminant = b * b - a * c;
        if (discriminant < 0) return false;
        time = (-b - Mathf.Sqrt(discriminant)) / a;
        return time >= 0 && time <= 1;
    }
}
