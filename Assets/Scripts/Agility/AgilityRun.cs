using UnityEngine;
using UnityEngine.UI;

public sealed class AgilityRun
{
    private struct Pad
    {
        public float X;
        public float Y;
        public float W;
        public bool Goal;
        public bool Decor;
        public float Drift;
    }

    public const float MaxSpeed = 8.4f;
    public const float JumpSpeed = 10.5f;
    public const float Gravity = 18f;
    private const float CoyoteDuration = 0.12f;
    private const float BufferDuration = 0.16f;
    public float FieldWidth { get; private set; } = 16f;
    private float GroundLine => AetherTouch.Active ? 0.32f : 0.21f;
    private const float BodyHalfWidth = 0.2f;
    private const float BodyHeight = 1.35f;
    private const float HazardHalfWidth = 0.18f;
    private const float HazardHeight = 0.56f;

    public bool Active;
    public float ScreenX;
    public float ScreenY;
    public bool Rising;
    public bool Falling;
    public float AirTime;
    public int Pose;
    public float PoseU;
    public string Hint = "";
    public int Level;
    public string Title = "Первые шаги";
    public bool Cleared;
    public bool JumpReady => Active && !finished && (grounded || coyote > 0f || doubleAvailable);
    public bool Grounded => grounded;
    public float WorldX => x;
    public float WorldY => y;
    public float VelocityX => vx;
    public float VelocityY => vy;
    public float CameraX => camX;
    public float CameraY => camY;
    public int Facing { get; private set; } = 1;
    public float Elapsed { get; private set; }
    public float Progress { get; private set; }
    public int Restarts { get; private set; }
    public int Collected { get; private set; }
    public int Total => pads.Length - 1;
    public int Jumps { get; private set; }
    public int DoubleJumps { get; private set; }
    public int Falls { get; private set; }
    public int HazardHits { get; private set; }
    public int PlatformsReached { get; private set; }
    public int Platform => pad;
    public int PlatformCount => pads.Length;
    public int CheckpointPlatform { get; private set; }
    public int CheckpointsReached { get; private set; }
    public int CheckpointTotal { get; private set; }
    public Vector2 CheckpointPosition => new Vector2(pads[CheckpointPlatform].X + pads[CheckpointPlatform].W * 0.5f, pads[CheckpointPlatform].Y);
    public string Stats => Elapsed.ToString("0.0") + " с    ·    Кристаллы " + Collected + "/" + Total;

    private Pad[] pads = Course(0);
    private readonly Pad[] far =
    {
        new Pad { X = 1.2f, Y = 3.6f, W = 2.2f, Decor = true, Drift = 0.14f },
        new Pad { X = 12f, Y = 4f, W = 2.4f, Decor = true, Drift = 0.14f },
        new Pad { X = 24f, Y = 3.7f, W = 2.2f, Decor = true, Drift = 0.14f },
        new Pad { X = 8f, Y = 2.6f, W = 1.7f, Decor = true, Drift = 0.36f },
        new Pad { X = 19f, Y = 2.8f, W = 1.8f, Decor = true, Drift = 0.36f },
        new Pad { X = 31f, Y = 2.5f, W = 1.7f, Decor = true, Drift = 0.36f }
    };

    private RectTransform root;
    private Image[] stones;
    private Image[] haze;
    private Image[] items;
    private Image[] traps, dangerMarks;
    private readonly Sprite[] flames = new Sprite[4];
    private Image[] checkpointPosts;
    private Image[] checkpointLights;
    private Image goal;
    private bool[] taken;
    private bool[] visited;
    private bool[] checkpoints;
    private bool[] lit;
    private bool[] hazards;
    private float x;
    private float y;
    private float vx;
    private float vy;
    private float camX;
    private float camY;
    private float viewHeight = 6.5f;
    private float coyote;
    private float jumpBuffer;
    private float fallClock;
    private float runClock;
    private float messageTime;
    private bool grounded;
    private bool doubleAvailable;
    private bool jumpCut;
    private bool finished;
    private bool snap;
    private int pad;
    private float GoalX => pads[pads.Length - 1].X + pads[pads.Length - 1].W * 0.5f;

    public bool ConsumeSnap()
    {
        bool result = snap;
        snap = false;
        return result;
    }

    public void Begin(Transform picture, int level, string intro = "")
    {
        if (picture == null) return;
        Level = Mathf.Clamp(level, 0, 9);
        pads = Course(Level);
        // Keep the checkpoint order and the full landing area at the finish.
        float extra = 0f;
        for (int i = 1; i < pads.Length; i++)
        {
            float gap = pads[i].X - pads[i - 1].X + extra;
            extra += Mathf.Min(Mathf.Max(0f, 10.1f - gap), 0.72f + Level * 0.14f + (i % 3 == 0 ? 0.65f : 0f));
            pads[i].X += extra;
            if (pads[i].Goal) continue;
            float trim = Mathf.Min(pads[i].W - 1.94f, 0.36f + Level * 0.06f);
            pads[i].X += trim * 0.5f;
            pads[i].W -= trim;
            if (Level >= 3 && i % 2 == 1) pads[i].Y += 0.18f + Level * 0.035f;
        }
        // The last stretch alternates high steps with long downhill jumps.
        int last = pads.Length - 1;
        int extension = 2 + Level / 2;
        System.Array.Resize(ref pads, pads.Length + extension);
        pads[last].Goal = false;
        for (int step = 1; step <= extension; step++)
        {
            bool climb = (step + Level) % 2 == 1;
            float dx = climb ? 4.8f + Level * 0.23f : 6.1f + Level * 0.43f;
            float dy = climb ? 1.25f + Level * 0.18f : -1.1f - Level * 0.16f;
            Pad previous = pads[last + step - 1];
            float width = step == extension ? 2.8f : 2.4f - Level * 0.045f;
            pads[last + step] = P(previous.X + previous.W * 0.5f + dx - width * 0.5f,
                Mathf.Max(0.1f, previous.Y + dy), width, step == extension);
        }
        Title = CourseName(Level);
        if (root != null && stones.Length != pads.Length)
        {
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
            root = null;
        }
        if (root == null) Build(picture);
        else if (root.parent != picture) root.SetParent(picture, false);
        root.gameObject.SetActive(true);
        root.SetAsFirstSibling();
        taken = new bool[pads.Length];
        visited = new bool[pads.Length];
        checkpoints = new bool[pads.Length];
        lit = new bool[pads.Length];
        hazards = new bool[pads.Length];
        int stride = Level < 5 ? 2 : 3;
        CheckpointTotal = 1;
        for (int i = 1; i < pads.Length - 1; i++)
        {
            checkpoints[i] = i % stride == 0;
            if (checkpoints[i]) CheckpointTotal++;
            hazards[i] = !checkpoints[i] && (Level >= 4 || i == 1 || i % 3 == (Level % 2 == 0 ? 1 : 2));
        }
        checkpoints[0] = true;
        lit[0] = true;
        visited[0] = true;
        CheckpointPlatform = 0;
        CheckpointsReached = 1;
        PlatformsReached = 1;
        Restarts = Collected = Jumps = DoubleJumps = Falls = HazardHits = 0;
        Elapsed = Progress = runClock = messageTime = 0f;
        Active = true;
        Cleared = finished = false;
        Facing = 1;
        ResetBody(pads[0].X + 1.55f, pads[0].Y);
        if (picture is RectTransform rect) Layout(rect);
        Hint = intro;
        messageTime = string.IsNullOrEmpty(intro) ? 0f : 6f;
    }

    public void Hide()
    {
        Active = false;
        if (root != null) root.gameObject.SetActive(false);
    }

    public void Tick(float dt, float horizontal, bool jumpPressed, bool jumpHeld)
    {
        if (!Active || finished) return;
        dt = Mathf.Clamp(dt, 0f, 0.05f);
        if (dt <= 0f) return;
        horizontal = Mathf.Clamp(horizontal, -1f, 1f);
        if (Mathf.Abs(horizontal) < 0.08f) horizontal = 0f;
        if (jumpPressed) jumpBuffer = BufferDuration;
        Elapsed += dt;
        messageTime = Mathf.Max(0f, messageTime - dt);
        int steps = Mathf.CeilToInt(dt / (1f / 120f));
        float step = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            if (!Step(step, horizontal, jumpHeld)) break;
        }
        UpdatePose(dt);
        UpdateCamera(dt);
        if (finished) Hint = "Уровень пройден";
        else if (messageTime <= 0f) Hint = "";
    }

    // Разворот, торможение и разгон отличаются на земле и в воздухе.
    private float Acceleration(float horizontal)
    {
        if (horizontal * vx < 0f) return grounded ? 62f : 34f;
        if (horizontal == 0f) return grounded ? 54f : 18f;
        return grounded ? 42f : 26f;
    }

    private bool Step(float dt, float horizontal, bool jumpHeld)
    {
        if (grounded && !Supports(pads[pad], x)) grounded = false;
        if (grounded)
        {
            coyote = CoyoteDuration;
            doubleAvailable = true;
        }
        else coyote = Mathf.Max(0f, coyote - dt);
        TryJump(jumpHeld);
        float acceleration = Acceleration(horizontal);
        vx = Mathf.MoveTowards(vx, horizontal * MaxSpeed, acceleration * dt);
        if (horizontal != 0f) Facing = horizontal > 0f ? 1 : -1;
        float previousX = x;
        float previousY = y;
        x += vx * dt;
        if (grounded && !Supports(pads[pad], x))
        {
            grounded = false;
            AirTime = 0f;
        }
        if (!grounded)
        {
            if (!jumpHeld && !jumpCut && vy > 0f)
            {
                vy *= 0.48f;
                jumpCut = true;
            }
            vy -= Gravity * dt;
            y += vy * dt;
            AirTime += dt;
            if (vy <= 0f && TryLand(previousX, previousY)) TryJump(jumpHeld);
        }
        else vy = 0f;
        jumpBuffer = Mathf.Max(0f, jumpBuffer - dt);
        if (grounded) TouchPlatform();
        Progress = Mathf.Max(Progress, Mathf.Clamp01((x - (pads[0].X + 1.55f)) / (GoalX - (pads[0].X + 1.55f))));
        if (HitHazardOrCollectCrystals()) return false;
        float floor = pads[0].Y;
        for (int i = 1; i < pads.Length; i++) floor = Mathf.Min(floor, pads[i].Y);
        if (y < floor - 4.2f)
        {
            Falls++;
            Restart("Возврат к маяку. Кристаллы сохранены.");
            return false;
        }
        if (grounded && pads[pad].Goal && Mathf.Abs(x - GoalX) < 0.45f)
        {
            Cleared = finished = true;
            Progress = 1f;
            vx = vy = jumpBuffer = 0f;
            return false;
        }
        return true;
    }

    // Возвращаем true только при столкновении с огнём. Кристаллы не прерывают движение.
    private bool HitHazardOrCollectCrystals()
    {
        for (int i = 1; i < pads.Length; i++)
        {
            Pad platform = pads[i];
            float itemX = platform.X + platform.W * 0.5f;
            float itemY = ItemY(i);
            float nearestX = Mathf.Clamp(itemX, x - BodyHalfWidth, x + BodyHalfWidth);
            float nearestY = Mathf.Clamp(itemY, y, y + BodyHeight);
            if (!taken[i] && (new Vector2(itemX - nearestX, itemY - nearestY)).sqrMagnitude <= 0.24f * 0.24f)
            {
                taken[i] = true;
                Collected++;
            }
            if (hazards[i] && Mathf.Abs(x - HazardX(i)) < BodyHalfWidth + HazardHalfWidth
                && y < platform.Y + HazardHeight && y + BodyHeight > platform.Y)
            {
                HazardHits++;
                Restart("Ловушка! Возврат к маяку.");
                return true;
            }
        }
        return false;
    }

    private void TryJump(bool held)
    {
        if (jumpBuffer <= 0f) return;
        // Короткое время после края прыжок всё ещё считается первым.
        bool first = grounded || coyote > 0f;
        if (!first && !doubleAvailable) return;
        if (!first)
        {
            doubleAvailable = false;
            DoubleJumps++;
        }
        grounded = false;
        coyote = jumpBuffer = 0f;
        vy = JumpSpeed;
        jumpCut = false;
        AirTime = fallClock = 0f;
        Jumps++;
        if (!held)
        {
            vy *= 0.48f;
            jumpCut = true;
        }
    }

    private static bool Supports(Pad platform, float footX)
    {
        return footX >= platform.X + 0.04f && footX <= platform.X + platform.W - 0.04f;
    }

    private bool TryLand(float previousX, float previousY)
    {
        int found = -1;
        float highest = float.NegativeInfinity;
        for (int i = 0; i < pads.Length; i++)
        {
            Pad platform = pads[i];
            if (previousY < platform.Y || y > platform.Y) continue;
            float fraction = previousY == y ? 1f : (previousY - platform.Y) / (previousY - y);
            float hitX = Mathf.Lerp(previousX, x, fraction);
            if (!Supports(platform, hitX) || !Supports(platform, x) || platform.Y <= highest) continue;
            found = i;
            highest = platform.Y;
        }
        if (found < 0) return false;
        pad = found;
        y = pads[found].Y;
        vy = 0f;
        grounded = doubleAvailable = true;
        coyote = CoyoteDuration;
        AirTime = fallClock = 0f;
        TouchPlatform();
        return true;
    }

    private void TouchPlatform()
    {
        if (!visited[pad])
        {
            visited[pad] = true;
            PlatformsReached++;
        }
        if (!checkpoints[pad] || pad <= CheckpointPlatform) return;
        CheckpointPlatform = pad;
        if (!lit[pad])
        {
            lit[pad] = true;
            CheckpointsReached++;
        }
        Hint = "Маяк сохранён · остров " + (pad + 1);
        messageTime = 2.5f;
    }

    public void RestartAtCheckpoint()
    {
        if (Active && !finished) Restart("Возврат к сохранённому маяку. Кристаллы и время сохранены.");
    }

    private void Restart(string reason)
    {
        Restarts++;
        Vector2 point = CheckpointPosition;
        ResetBody(point.x, point.y);
        Hint = reason;
        messageTime = 3f;
    }

    private void ResetBody(float px, float py)
    {
        x = px;
        y = py;
        vx = vy = jumpBuffer = AirTime = fallClock = 0f;
        grounded = doubleAvailable = true;
        jumpCut = Rising = Falling = false;
        coyote = CoyoteDuration;
        pad = CheckpointPlatform;
        Pose = 0;
        PoseU = 0f;
        camX = CameraTargetX();
        camY = Mathf.Max(0f, y - 1.7f);
        snap = true;
    }

    private void UpdatePose(float dt)
    {
        Rising = !grounded && vy > 0f;
        Falling = !grounded && vy <= 0f;
        if (grounded)
        {
            fallClock = 0f;
            Pose = Mathf.Abs(vx) > 0.12f ? 3 : 0;
            if (Pose == 3)
            {
                runClock += dt * Mathf.Lerp(6f, 13f, Mathf.Abs(vx) / MaxSpeed);
                PoseU = (Mathf.FloorToInt(runClock) % 8 + 0.5f) / 8f;
            }
            else PoseU = (Mathf.FloorToInt(Elapsed * 3f) % 4 + 0.5f) / 4f;
        }
        else if (Rising)
        {
            fallClock = 0f;
            Pose = 1;
            PoseU = Mathf.Min(0.99f, 1f - vy / JumpSpeed);
        }
        else
        {
            fallClock += dt;
            Pose = 2;
            PoseU = Mathf.Clamp01(fallClock * 1.85f);
        }
    }

    private float CameraTargetX()
    {
        float start = pads[0].X - 0.35f;
        float end = pads[pads.Length - 1].X + pads[pads.Length - 1].W + 0.6f;
        float lead = Facing > 0 ? 0.28f : 0.65f;
        return Mathf.Clamp(x - lead * FieldWidth, start, Mathf.Max(start, end - FieldWidth));
    }

    private void UpdateCamera(float dt)
    {
        camX = Mathf.Lerp(camX, CameraTargetX(), 1f - Mathf.Exp(-dt * 5f));
        float targetY = Mathf.Max(0f, y - viewHeight * (0.54f - GroundLine));
        camY = Mathf.Lerp(camY, targetY, 1f - Mathf.Exp(-dt * 7f));
    }

    public void Layout(RectTransform picture)
    {
        if (!Active || picture == null || root == null || picture.rect.width < 8f || picture.rect.height < 8f) return;
        FieldWidth = Mathf.Max(16f, 8f * picture.rect.width / picture.rect.height);
        viewHeight = FieldWidth * picture.rect.height / picture.rect.width;
        ScreenX = (x - camX) / FieldWidth;
        ScreenY = GroundLine + (y - camY) / viewHeight;
        PlaceRow(haze, far, 0.9f);
        PlaceRow(stones, pads, 1.15f);
        for (int i = 0; i < items.Length; i++)
        {
            bool exists = i < pads.Length;
            items[i].enabled = exists && i > 0 && !taken[i];
            if (items[i].gameObject.activeSelf != items[i].enabled)
                items[i].gameObject.SetActive(items[i].enabled);
            dangerMarks[i].enabled = traps[i].enabled = exists && hazards[i];
            checkpointPosts[i].enabled = checkpointLights[i].enabled = exists && checkpoints[i];
            if (!exists) continue;
            Pad platform = pads[i];
            float center = platform.X + platform.W * 0.5f;
            if (items[i].enabled) PlaceObject(items[i], center, ItemY(i), 0.48f, 0.48f);
            if (traps[i].enabled)
            {
                traps[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                traps[i].sprite = flames[(Mathf.FloorToInt(Elapsed * 10f) + i) % flames.Length];
                traps[i].color = new Color(1f, 0.78f, 0.48f);
                PlaceObject(dangerMarks[i], HazardX(i), platform.Y + 0.035f, HazardHalfWidth * 2f, 0.07f);
                PlaceObject(traps[i], HazardX(i), platform.Y + HazardHeight * 0.76f, HazardHeight * 1.6f, HazardHalfWidth * 3.6f);
            }
            if (checkpoints[i])
            {
                Color color = lit[i] ? AcademyUi.Gold : AcademyUi.Cyan;
                checkpointPosts[i].color = color;
                checkpointLights[i].color = color;
                PlaceObject(checkpointPosts[i], center - 0.55f, platform.Y + 0.48f, 0.07f, 0.96f);
                PlaceObject(checkpointLights[i], center - 0.55f, platform.Y + 1.05f, 0.42f, 0.42f);
            }
        }
        goal.color = Cleared ? AcademyUi.Cyan : AcademyUi.Gold;
        PlaceObject(goal, GoalX, pads[pads.Length - 1].Y + 0.8f, 0.85f, 1.6f);
    }

    private float ItemY(int index)
    {
        return pads[index].Y + 0.88f + Mathf.Sin(Elapsed * 3f + index) * 0.08f;
    }

    private float HazardX(int index)
    {
        return pads[index].X + pads[index].W - 0.42f;
    }

    private void PlaceObject(Image image, float worldX, float worldY, float width, float height)
    {
        float sx = (worldX - camX) / FieldWidth;
        float sy = GroundLine + (worldY - camY) / viewHeight;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(sx - width * 0.5f / FieldWidth, sy - height * 0.5f / viewHeight);
        rect.anchorMax = new Vector2(sx + width * 0.5f / FieldWidth, sy + height * 0.5f / viewHeight);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void PlaceRow(Image[] images, Pad[] row, float depth)
    {
        for (int i = 0; i < images.Length; i++)
        {
            images[i].enabled = i < row.Length;
            if (i >= row.Length) continue;
            Pad platform = row[i];
            float drift = platform.Decor ? platform.Drift : 1f;
            float left = (platform.X - camX * drift) / FieldWidth;
            float right = (platform.X + platform.W - camX * drift) / FieldWidth;
            float top = GroundLine + (platform.Y - camY * drift + 0.325f * depth) / viewHeight;
            RectTransform rect = images[i].rectTransform;
            rect.anchorMin = new Vector2(left, top - depth / viewHeight);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }
    }

    private void Build(Transform picture)
    {
        GameObject host = new GameObject("Agility World", typeof(RectTransform));
        host.transform.SetParent(picture, false);
        root = host.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        Sprite platform = AcademyUi.Sprite("platform");
        haze = Make(root, far.Length, platform, "Far island", new Color(0.65f, 0.63f, 0.86f, 0.34f));
        stones = Make(root, pads.Length, platform, "Island", Color.white);
        foreach (var island in stones)
        {
            var shadow = island.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.19f, 0.06f, 0.19f, 0.38f);
            shadow.effectDistance = new Vector2(0, -8);
        }
        checkpointPosts = Make(root, pads.Length, UiKit.Panel, "Checkpoint post", AcademyUi.Cyan);
        checkpointLights = Make(root, pads.Length, AetherTouch.Glyph("ring"), "Checkpoint beacon", AcademyUi.Cyan);
        for (int i = 0; i < flames.Length; i++) flames[i] = AcademyUi.Sprite("fire_" + (i + 1)) ?? UiKit.Circle;
        dangerMarks = Make(root, pads.Length, null, "Hot edge", new Color(1f, 0.18f, 0.04f));
        traps = Make(root, pads.Length, flames[0], "Red edge trap", new Color(1f, 0.22f, 0.12f));
        items = Make(root, pads.Length, AcademyUi.Sprite("orn_crystal"), "Magic mote", AcademyUi.Gold);
        foreach (var mote in items)
        {
            var edge = mote.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.42f, 0.21f, 0.08f, 1f);
            edge.effectDistance = new Vector2(2, -2);
            AcademyUi.Diamond(mote.transform, Vector2.zero, 18, new Color(0.92f, 0.48f, 0.11f));
        }
        foreach (var trap in traps)
        {
            var rim = trap.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(0.59f, 0.04f, 0.03f, 0.98f);
            rim.effectDistance = new Vector2(3, -3);
        }
        goal = Make(root, 1, AcademyUi.Sprite("glint_1") ?? UiKit.Circle, "Goal", AcademyUi.Gold)[0];
    }

    private static Image[] Make(RectTransform parent, int count, Sprite sprite, string name, Color color)
    {
        Image[] result = new Image[count];
        for (int i = 0; i < count; i++)
        {
            GameObject obj = new GameObject(name + " " + (i + 1), typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            Image image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = false;
            image.sprite = sprite;
            image.color = color;
            result[i] = image;
        }
        return result;
    }

    public static string CourseName(int level)
    {
        switch (Mathf.Clamp(level, 0, 9))
        {
            case 0: return "Первые шаги";
            case 1: return "Уверенное приземление";
            case 2: return "Контроль силы";
            case 3: return "Точность";
            case 4: return "Дальние дистанции";
            case 5: return "Смена высоты";
            case 6: return "Сложный маршрут";
            case 7: return "Выносливость";
            case 8: return "Мастерство";
            default: return "Экзамен на ловкость";
        }
    }

    public static string CourseNote(int level)
    {
        switch (Mathf.Clamp(level, 0, 9))
        {
            case 0: return "Широкие острова, короткие прыжки и первые ступени высоты.";
            case 1: return "Острова разной высоты: отпускайте прыжок для точной посадки.";
            case 2: return "Чередуйте короткие и высокие прыжки; кристаллы можно собрать на земле.";
            case 3: return "Узкие площадки: тормозите и меняйте направление в воздухе.";
            case 4: return "Чередование дальних и коротких прыжков. Берегитесь красных краёв.";
            case 5: return "Высокие ступени: удерживайте прыжок и используйте второй в воздухе.";
            case 6: return "Узкие острова, разные дистанции и высота; маяки через три острова.";
            case 7: return "Длинный маршрут: двойной прыжок помогает над дальними пропастями.";
            case 8: return "Мало широких площадок. Важны высота прыжка и воздушное торможение.";
            default: return "Дальние пропасти, высокие острова и ловушки. Дойдите до золотого огня.";
        }
    }

    private static Pad P(float x, float y, float w, bool goal)
    {
        return new Pad { X = x, Y = y, W = w, Goal = goal };
    }

    private static Pad[] Course(int level)
    {
        switch (Mathf.Clamp(level, 0, 9))
        {
            case 0:
                return new Pad[5] { P(0f, 0f, 3.2f, false), P(3.75f, 0.35f, 3.1f, false), P(7.4f, 0.75f, 3.1f, false), P(11.05f, 0.25f, 3.1f, false), P(14.7f, 0.5f, 3.1f, true) };
            case 1:
                return new Pad[6] { P(0f, 0f, 3.2f, false), P(3.84f, 0.5f, 3.1f, false), P(7.49f, 0.95f, 3.1f, false), P(11.14f, 0.4f, 3.1f, false), P(14.79f, 0.85f, 3.1f, false), P(18.44f, 0.3f, 3.1f, true) };
            case 2:
                return new Pad[7] { P(0f, 0f, 3.2f, false), P(3.84f, 0.55f, 2.6f, false), P(8.26f, 0.15f, 2.6f, false), P(11.41f, 0.85f, 2.6f, false), P(15.71f, 0.3f, 2.6f, false), P(18.86f, 0.95f, 2.6f, false), P(23.17f, 0.45f, 2.6f, true) };
            case 3:
                return new Pad[7] { P(0f, 0f, 2.6f, false), P(4.08f, 0.65f, 2.6f, false), P(8.5f, 0.2f, 2.6f, false), P(11.78f, 1.05f, 2.6f, false), P(16.19f, 0.4f, 2.6f, false), P(19.47f, 0.85f, 2.6f, false), P(23.89f, 0.25f, 2.6f, true) };
            case 4:
                return new Pad[8] { P(0f, 0f, 2.6f, false), P(4.08f, 0.6f, 2.6f, false), P(8.5f, 0.15f, 2.6f, false), P(14.26f, 1.05f, 2.6f, false), P(18.67f, 0.4f, 2.6f, false), P(21.95f, 0.85f, 2.6f, false), P(27.72f, 0.2f, 2.6f, false), P(31f, 0.65f, 2.6f, true) };
            case 5:
                return new Pad[8] { P(0f, 0f, 2.6f, false), P(4f, 0.85f, 2.25f, false), P(8.75f, 0.25f, 2.25f, false), P(14.4f, 1.4f, 2.25f, false), P(19.14f, 0.45f, 2.25f, false), P(22.34f, 1.05f, 2.25f, false), P(27.09f, 0.15f, 2.25f, false), P(30.29f, 0.8f, 2.25f, true) };
            case 6:
                return new Pad[9] { P(0f, 0f, 2.6f, false), P(4f, 1f, 2.25f, false), P(9.1f, 0.25f, 2.25f, false), P(14.75f, 1.6f, 2.25f, false), P(19.84f, 0.5f, 2.25f, false), P(23.04f, 1.15f, 2.25f, false), P(28.14f, 0.15f, 2.25f, false), P(31.34f, 1.35f, 2.25f, false), P(36.43f, 0.35f, 2.25f, true) };
            case 7:
                return new Pad[10] { P(0f, 0f, 2.6f, false), P(3.92f, 1.1f, 2.25f, false), P(9.27f, 0.3f, 2.25f, false), P(16.42f, 1.75f, 2.25f, false), P(21.77f, 0.5f, 2.25f, false), P(24.89f, 1.25f, 2.25f, false), P(32.3f, 0.2f, 2.25f, false), P(35.42f, 1.6f, 2.25f, false), P(40.77f, 0.45f, 2.25f, false), P(47.92f, 1.2f, 2.25f, true) };
            case 8:
                return new Pad[11] { P(0f, 0f, 2.6f, false), P(3.92f, 1.25f, 2.05f, false), P(9.53f, 0.4f, 2.05f, false), P(16.68f, 1.95f, 2.05f, false), P(22.29f, 0.65f, 2.05f, false), P(25.41f, 1.4f, 2.05f, false), P(32.82f, 0.25f, 2.05f, false), P(35.94f, 1.7f, 2.05f, false), P(41.55f, 0.5f, 2.05f, false), P(48.7f, 1.55f, 2.05f, false), P(54.31f, 0.3f, 2.05f, true) };
            default:
                return new Pad[12] { P(0f, 0f, 2.6f, false), P(3.92f, 1.35f, 2.05f, false), P(9.8f, 0.45f, 2.05f, false), P(16.82f, 2.1f, 2.05f, false), P(25.22f, 0.7f, 2.05f, false), P(28.34f, 1.5f, 2.05f, false), P(35.75f, 0.3f, 2.05f, false), P(38.87f, 1.85f, 2.05f, false), P(47.27f, 0.6f, 2.05f, false), P(54.29f, 1.7f, 2.05f, false), P(60.16f, 0.4f, 2.05f, false), P(63.28f, 1.25f, 2.05f, true) };
        }
    }
}
