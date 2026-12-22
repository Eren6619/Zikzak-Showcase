using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class KiteDragonView : MonoBehaviour
{
    private static readonly Color SailLight = new Color(0.98f, 0.5f, 0.62f);
    private static readonly Color SailMid = new Color(0.9f, 0.36f, 0.5f);
    private static readonly Color SailDark = new Color(0.74f, 0.24f, 0.4f);
    private static readonly Color SailDeep = new Color(0.58f, 0.16f, 0.32f);
    private static readonly Color Gold = new Color(1f, 0.8f, 0.32f);
    private static readonly Color GoldDark = new Color(0.88f, 0.6f, 0.2f);
    private static readonly Color SparColor = new Color(0.62f, 0.46f, 0.3f);
    private static readonly Color InkColor = new Color(0.2f, 0.1f, 0.14f);
    private static readonly Color CreamColor = new Color(1f, 0.96f, 0.88f);

    private class TailSegment
    {
        public Transform Transform;
        public Vector2 Position;
        public Vector2 PreviousPosition;
    }

    [SerializeField] private float hoverHeight = 3.3f;

    public Effects Fx;
    public float GroundY { get; private set; }
    public float HoverHeight
    {
        get => hoverHeight;
        set => hoverHeight = value;
    }

    public bool Busy => isDiving || (isCrashed && !isCrashDone);
    public Vector3 Position => currentPosition;
    public Vector3 BellyWorld => belly != null ? belly.position : transform.position;

    private Transform body;
    private Transform head;
    private Transform leftWing;
    private Transform rightWing;
    private Transform leftWhisker;
    private Transform rightWhisker;
    private Transform belly;
    private Transform strikeMarker;

    private SpriteRenderer eyeGlowRenderer;
    private SpriteRenderer flashRenderer;
    private SpriteRenderer markerRingRenderer;
    private SpriteRenderer markerShadowRenderer;
    private LineRenderer kiteStringLine;

    private readonly List<TailSegment> tailSegments = new List<TailSegment>();

    private int sortingOrder;
    private float scale = 1f;
    private Vector3 homePosition;
    private Vector3 currentPosition;
    private float targetX;
    private float warningStartTime = -10f;
    private float lastHitTime = -10f;
    private float bodyTilt;
    private float flashIntensity;

    private bool isDiving;
    private bool isCrashed;
    private bool isCrashDone;
    private bool isStringCut;

    public static KiteDragonView Create(Transform parent, float scale, int sortingOrder)
    {
        var dragonObject = new GameObject("KiteDragon");
        dragonObject.transform.SetParent(parent, false);

        var view = dragonObject.AddComponent<KiteDragonView>();
        view.scale = scale;
        view.sortingOrder = sortingOrder;
        view.BuildVisuals();
        return view;
    }

    private void BuildVisuals()
    {
        body = new GameObject("Body").transform;
        body.SetParent(transform, false);
        body.localScale = Vector3.one * scale;

        var aura = SpriteFactory.Box(
            body,
            "Aura",
            SpriteFactory.SoftCircle,
            new Color(1f, 0.55f, 0.75f, 0.28f),
            new Vector2(0f, 0.1f),
            new Vector2(4.2f, 4.2f),
            sortingOrder - 4
        );
        aura.transform.localScale = new Vector3(4.2f, 4.2f, 1f);

        BuildWings();
        BuildSailAndSpars();
        BuildBelly();
        BuildHead();
        BuildFlashOverlay();
        BuildTail();
        BuildKiteString();
        BuildStrikeMarker();
    }

    private void BuildWings()
    {
        leftWing = CreatePart(body, "WingL", new Vector2(-0.55f, 0.35f));
        new PaperShape()
            .Poly(SailMid, new Vector2(0f, 0f), new Vector2(-1.5f, 0.55f), new Vector2(-1.25f, 0.05f))
            .Poly(SailDark, new Vector2(0f, 0f), new Vector2(-1.25f, 0.05f), new Vector2(-1.45f, -0.5f))
            .Poly(SailDeep, new Vector2(0f, 0f), new Vector2(-1.45f, -0.5f), new Vector2(-0.7f, -0.55f))
            .Poly(Gold, new Vector2(-1.5f, 0.55f), new Vector2(-1.62f, 0.62f), new Vector2(-1.42f, 0.4f))
            .Build(leftWing, "Mesh", sortingOrder - 3);

        rightWing = CreatePart(body, "WingR", new Vector2(0.55f, 0.35f));
        new PaperShape()
            .Poly(SailLight, new Vector2(0f, 0f), new Vector2(1.5f, 0.55f), new Vector2(1.25f, 0.05f))
            .Poly(SailMid, new Vector2(0f, 0f), new Vector2(1.25f, 0.05f), new Vector2(1.45f, -0.5f))
            .Poly(SailDark, new Vector2(0f, 0f), new Vector2(1.45f, -0.5f), new Vector2(0.7f, -0.55f))
            .Poly(Gold, new Vector2(1.5f, 0.55f), new Vector2(1.62f, 0.62f), new Vector2(1.42f, 0.4f))
            .Build(rightWing, "Mesh", sortingOrder - 3);
    }

    private void BuildSailAndSpars()
    {
        var sail = new PaperShape();
        Vector2 top = new Vector2(0f, 1.45f);
        Vector2 left = new Vector2(-0.95f, 0.3f);
        Vector2 right = new Vector2(0.95f, 0.3f);
        Vector2 bottom = new Vector2(0f, -1.55f);
        Vector2 center = new Vector2(0f, 0.25f);
        Vector2 shadowOffset = new Vector2(0.06f, -0.08f);

        sail.Poly(SailDeep, top + shadowOffset, right + shadowOffset, bottom + shadowOffset, left + shadowOffset);
        sail.Poly(SailLight, top, center, left);
        sail.Poly(SailMid, top, right, center);
        sail.Poly(SailDark, left, center, bottom);
        sail.Poly(SailDeep, center, right, bottom);
        sail.Poly(Gold, top, top + new Vector2(-0.12f, -0.16f), left + new Vector2(0.12f, 0.02f), left);
        sail.Poly(GoldDark, top, right, right + new Vector2(-0.12f, 0.02f), top + new Vector2(0.12f, -0.16f));
        sail.Poly(GoldDark, left, left + new Vector2(0.14f, -0.02f), bottom + new Vector2(0f, 0.2f), bottom);
        sail.Poly(new Color(0.78f, 0.52f, 0.18f), right, bottom, bottom + new Vector2(0f, 0.2f), right + new Vector2(-0.14f, -0.02f));

        for (int i = 0; i < 4; i++)
        {
            float y = -0.35f - i * 0.28f;
            float width = 0.55f - i * 0.12f;
            sail.Poly(
                PaperShape.Alpha(Gold, 0.85f),
                new Vector2(-width, y),
                new Vector2(0f, y - 0.12f),
                new Vector2(width, y),
                new Vector2(0f, y - 0.05f)
            );
        }
        sail.Build(body, "Sail", sortingOrder - 2);

        var spars = new PaperShape();
        spars.Poly(SparColor, new Vector2(-0.03f, 1.45f), new Vector2(0.03f, 1.45f), new Vector2(0.03f, -1.55f), new Vector2(-0.03f, -1.55f));
        spars.Poly(SparColor, new Vector2(-0.95f, 0.33f), new Vector2(0.95f, 0.33f), new Vector2(0.95f, 0.27f), new Vector2(-0.95f, 0.27f));
        spars.Build(body, "Spars", sortingOrder - 1);
    }

    private void BuildBelly()
    {
        belly = CreatePart(body, "Belly", new Vector2(0f, -0.45f));

        var glow = SpriteFactory.Box(
            belly,
            "Glow",
            SpriteFactory.SoftCircle,
            new Color(1f, 0.6f, 0.8f, 0.7f),
            Vector2.zero,
            new Vector2(1.1f, 1.1f),
            sortingOrder - 1
        );
        glow.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

        new PaperShape()
            .Poly(new Color(0.85f, 0.92f, 1f, 0.9f), new Vector2(-0.16f, -0.2f), new Vector2(0.16f, -0.2f), new Vector2(0.18f, 0.08f), new Vector2(0.07f, 0.16f), new Vector2(-0.07f, 0.16f), new Vector2(-0.18f, 0.08f))
            .Poly(new Color(0.98f, 0.38f, 0.6f), new Vector2(-0.14f, -0.18f), new Vector2(0.14f, -0.18f), new Vector2(0.16f, 0.03f), new Vector2(-0.16f, 0.03f))
            .Rect(new Color(0.62f, 0.42f, 0.3f), -0.06f, 0.16f, 0.06f, 0.26f)
            .Poly(new Color(1f, 1f, 1f, 0.7f), new Vector2(-0.12f, -0.12f), new Vector2(-0.07f, -0.12f), new Vector2(-0.08f, 0.02f), new Vector2(-0.12f, 0.02f))
            .Build(belly, "Bottle", sortingOrder);
    }

    private void BuildHead()
    {
        head = CreatePart(body, "Head", new Vector2(0f, 0.95f));

        var headShape = new PaperShape();
        headShape.Poly(Gold, new Vector2(-0.32f, 0.18f), new Vector2(-0.5f, 0.78f), new Vector2(-0.18f, 0.32f));
        headShape.Poly(GoldDark, new Vector2(0.32f, 0.18f), new Vector2(0.5f, 0.78f), new Vector2(0.18f, 0.32f));
        headShape.Poly(SailDeep, new Vector2(-0.56f, 0.02f), new Vector2(-0.38f, 0.38f), new Vector2(0.38f, 0.38f), new Vector2(0.56f, 0.02f), new Vector2(0.4f, -0.44f), new Vector2(-0.4f, -0.44f));
        headShape.Poly(SailLight, new Vector2(-0.5f, 0.04f), new Vector2(-0.34f, 0.34f), new Vector2(0f, 0.38f), new Vector2(0f, -0.4f), new Vector2(-0.36f, -0.4f));
        headShape.Poly(SailMid, new Vector2(0.5f, 0.04f), new Vector2(0.34f, 0.34f), new Vector2(0f, 0.38f), new Vector2(0f, -0.4f), new Vector2(0.36f, -0.4f));
        headShape.Poly(CreamColor, new Vector2(-0.3f, -0.18f), new Vector2(0.3f, -0.18f), new Vector2(0.24f, -0.5f), new Vector2(-0.24f, -0.5f));
        headShape.Poly(InkColor, new Vector2(-0.12f, -0.26f), new Vector2(-0.06f, -0.26f), new Vector2(-0.09f, -0.31f));
        headShape.Poly(InkColor, new Vector2(0.06f, -0.26f), new Vector2(0.12f, -0.26f), new Vector2(0.09f, -0.31f));

        for (int i = 0; i < 5; i++)
        {
            float x = -0.22f + i * 0.09f;
            headShape.Poly(Color.white, new Vector2(x, -0.44f), new Vector2(x + 0.09f, -0.44f), new Vector2(x + 0.045f, -0.36f));
        }

        headShape.Poly(Color.white, new Vector2(-0.36f, 0.08f), new Vector2(-0.12f, 0.12f), new Vector2(-0.12f, -0.06f), new Vector2(-0.32f, -0.08f));
        headShape.Poly(Color.white, new Vector2(0.36f, 0.08f), new Vector2(0.12f, 0.12f), new Vector2(0.12f, -0.06f), new Vector2(0.32f, -0.08f));
        headShape.Poly(InkColor, new Vector2(-0.24f, 0.08f), new Vector2(-0.15f, 0.09f), new Vector2(-0.15f, -0.04f), new Vector2(-0.23f, -0.05f));
        headShape.Poly(InkColor, new Vector2(0.24f, 0.08f), new Vector2(0.15f, 0.09f), new Vector2(0.15f, -0.04f), new Vector2(0.23f, -0.05f));
        headShape.Poly(InkColor, new Vector2(-0.42f, 0.2f), new Vector2(-0.1f, 0.13f), new Vector2(-0.1f, 0.19f), new Vector2(-0.4f, 0.26f));
        headShape.Poly(InkColor, new Vector2(0.42f, 0.2f), new Vector2(0.1f, 0.13f), new Vector2(0.1f, 0.19f), new Vector2(0.4f, 0.26f));
        headShape.Build(head, "Mesh", sortingOrder);

        eyeGlowRenderer = SpriteFactory.Box(
            head,
            "EyeGlow",
            SpriteFactory.SoftCircle,
            new Color(1f, 0.25f, 0.2f, 0f),
            new Vector2(0f, 0.03f),
            new Vector2(1.2f, 0.5f),
            sortingOrder + 1
        );
        eyeGlowRenderer.transform.localScale = new Vector3(1.2f, 0.5f, 1f);

        leftWhisker = CreatePart(head, "WhiskerL", new Vector2(-0.3f, -0.3f));
        new PaperShape()
            .Poly(Gold, new Vector2(0f, 0.03f), new Vector2(-0.9f, -0.2f), new Vector2(-1.05f, -0.42f), new Vector2(-0.88f, -0.26f), new Vector2(0f, -0.03f))
            .Build(leftWhisker, "Mesh", sortingOrder - 1);

        rightWhisker = CreatePart(head, "WhiskerR", new Vector2(0.3f, -0.3f));
        new PaperShape()
            .Poly(GoldDark, new Vector2(0f, 0.03f), new Vector2(0.9f, -0.2f), new Vector2(1.05f, -0.42f), new Vector2(0.88f, -0.26f), new Vector2(0f, -0.03f))
            .Build(rightWhisker, "Mesh", sortingOrder - 1);
    }

    private void BuildFlashOverlay()
    {
        flashRenderer = SpriteFactory.Box(
            body,
            "Flash",
            SpriteFactory.SoftCircle,
            new Color(1f, 1f, 1f, 0f),
            new Vector2(0f, 0.2f),
            new Vector2(3.4f, 3.8f),
            sortingOrder + 2
        );
        flashRenderer.transform.localScale = new Vector3(3.4f, 3.8f, 1f);
    }

    private void BuildTail()
    {
        for (int i = 0; i < 11; i++)
        {
            var segmentTransform = new GameObject("Tail" + i).transform;
            segmentTransform.SetParent(transform, false);
            segmentTransform.localScale = Vector3.one * (scale * Mathf.Lerp(1f, 0.55f, i / 10f));

            Color primaryColor = i % 2 == 0 ? SailLight : Gold;
            Color secondaryColor = i % 2 == 0 ? SailDark : GoldDark;

            var bowShape = new PaperShape()
                .Poly(primaryColor, new Vector2(0f, 0f), new Vector2(-0.24f, 0.13f), new Vector2(-0.24f, -0.13f))
                .Poly(secondaryColor, new Vector2(0f, 0f), new Vector2(0.24f, 0.13f), new Vector2(0.24f, -0.13f))
                .Disc(PaperShape.Shade(secondaryColor, 0.8f), PaperShape.Shade(secondaryColor, 0.65f), Vector2.zero, 0.05f, 8);

            if (i == 10)
            {
                bowShape.Poly(SailMid, new Vector2(0f, 0f), new Vector2(-0.12f, -0.5f), new Vector2(0.12f, -0.5f));
                bowShape.Poly(Gold, new Vector2(-0.12f, -0.5f), new Vector2(0f, -0.62f), new Vector2(0.12f, -0.5f));
            }

            bowShape.Build(segmentTransform, "Bow", sortingOrder - 5);
            tailSegments.Add(new TailSegment { Transform = segmentTransform });
        }
    }

    private void BuildKiteString()
    {
        var lineObject = new GameObject("String");
        lineObject.transform.SetParent(transform, false);

        kiteStringLine = lineObject.AddComponent<LineRenderer>();
        kiteStringLine.positionCount = 12;
        kiteStringLine.useWorldSpace = true;
        kiteStringLine.widthMultiplier = 0.035f * scale;
        kiteStringLine.material = new Material(Shader.Find("Sprites/Default"));
        kiteStringLine.startColor = kiteStringLine.endColor = new Color(0.95f, 0.92f, 0.86f, 0.9f);
        kiteStringLine.sortingOrder = sortingOrder - 6;
    }

    private void BuildStrikeMarker()
    {
        strikeMarker = new GameObject("Marker").transform;
        strikeMarker.SetParent(transform.parent, false);

        markerShadowRenderer = SpriteFactory.Box(
            strikeMarker,
            "Shadow",
            SpriteFactory.SoftCircle,
            new Color(0.15f, 0.05f, 0.1f, 0f),
            Vector2.zero,
            new Vector2(1.6f, 0.4f),
            6
        );
        markerShadowRenderer.transform.localScale = new Vector3(1.6f, 0.4f, 1f);

        markerRingRenderer = SpriteFactory.Box(
            strikeMarker,
            "Ring",
            SpriteFactory.SoftCircle,
            new Color(1f, 0.2f, 0.25f, 0f),
            Vector2.zero,
            new Vector2(1.2f, 0.32f),
            7
        );
        markerRingRenderer.transform.localScale = new Vector3(1.2f, 0.32f, 1f);

        strikeMarker.gameObject.SetActive(false);
    }

    private static Transform CreatePart(Transform parent, string partName, Vector2 localPosition)
    {
        var partTransform = new GameObject(partName).transform;
        partTransform.SetParent(parent, false);
        partTransform.localPosition = localPosition;
        return partTransform;
    }

    public void Place(float x, float groundY)
    {
        GroundY = groundY;
        targetX = x;
        homePosition = new Vector3(x, groundY + hoverHeight, 0f);
        currentPosition = homePosition;

        transform.position = Vector3.zero;
        body.position = currentPosition;

        foreach (var segment in tailSegments)
        {
            segment.Position = segment.PreviousPosition = currentPosition;
            segment.Transform.position = currentPosition;
        }
    }

    public void HoverAt(float x)
    {
        targetX = x;
    }

    public void Warn(float x)
    {
        warningStartTime = Time.time;
        strikeMarker.gameObject.SetActive(true);
        strikeMarker.position = new Vector3(x, GroundY + 0.02f, 0f);
    }

    public void Strike(float x, Action onImpact)
    {
        StartCoroutine(StrikeRoutine(x, onImpact));
    }

    private IEnumerator StrikeRoutine(float x, Action onImpact)
    {
        isDiving = true;
        warningStartTime = -10f;

        Vector3 startPos = currentPosition;
        Vector3 strikePos = new Vector3(x, GroundY + 0.55f * scale, 0f);
        float diveDuration = 0.26f;
        float elapsed = 0f;

        while (elapsed < diveDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / diveDuration);
            float eased = progress * progress;
            currentPosition = Vector3.Lerp(startPos, strikePos, eased) + new Vector3(0f, Mathf.Sin(progress * Mathf.PI) * 0.6f, 0f);
            bodyTilt = Mathf.Lerp(0f, (x - startPos.x) > 0f ? -35f : 35f, progress);
            yield return null;
        }

        strikeMarker.gameObject.SetActive(false);
        if (Fx != null)
        {
            Fx.Dust(new Vector3(x, GroundY, 0f), 16, 1.4f);
            Fx.Burst(new Vector3(x, GroundY + 0.3f, 0f), SailLight, 12);
        }

        onImpact?.Invoke();
        yield return new WaitForSeconds(0.08f);

        elapsed = 0f;
        float recoverDuration = 0.5f;
        Vector3 returnPos = new Vector3(targetX, GroundY + hoverHeight, 0f);

        while (elapsed < recoverDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / recoverDuration);
            float eased = 1f - (1f - progress) * (1f - progress);
            currentPosition = Vector3.Lerp(strikePos, returnPos, eased) + new Vector3(0f, Mathf.Sin(progress * Mathf.PI) * 0.5f, 0f);
            bodyTilt = Mathf.Lerp(bodyTilt, 0f, progress);
            yield return null;
        }

        isDiving = false;
    }

    public void Hit(float newTargetX)
    {
        lastHitTime = Time.time;
        flashIntensity = 1f;
        targetX = newTargetX;
        warningStartTime = -10f;
        strikeMarker.gameObject.SetActive(false);

        if (Fx != null)
        {
            Fx.Burst(currentPosition, Color.white, 18);
            Fx.Debris(currentPosition, SailLight, Gold, 14);
            Fx.Sparkle(currentPosition, new Color(1f, 0.85f, 0.95f), 16);
        }
    }

    public void Crash(Action onComplete)
    {
        StartCoroutine(CrashRoutine(onComplete));
    }

    private IEnumerator CrashRoutine(Action onComplete)
    {
        isCrashed = true;
        isCrashDone = false;
        warningStartTime = -10f;
        strikeMarker.gameObject.SetActive(false);
        flashIntensity = 1f;
        isStringCut = true;

        if (Fx != null)
        {
            Fx.Burst(currentPosition, Color.white, 26);
            Fx.Debris(currentPosition, SailLight, Gold, 22);
        }

        yield return new WaitForSeconds(0.25f);

        Vector3 startPos = currentPosition;
        float fallDuration = 1.5f;
        float elapsed = 0f;

        while (elapsed < fallDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / fallDuration);
            float offsetX = Mathf.Sin(progress * 9f) * 0.9f * (1f - progress) + progress * 1.2f;
            float posY = Mathf.Lerp(startPos.y, GroundY + 0.5f * scale, progress * progress);

            currentPosition = new Vector3(startPos.x + offsetX, posY, 0f);
            bodyTilt = progress * 540f;

            if (Fx != null && UnityEngine.Random.value < 0.25f)
                Fx.Debris(currentPosition, SailMid, Gold, 2);

            yield return null;
        }

        if (Fx != null)
        {
            Fx.Dust(new Vector3(currentPosition.x, GroundY, 0f), 22, 1.8f);
            Fx.Debris(currentPosition, SailLight, Gold, 20);
        }

        elapsed = 0f;
        float squashDuration = 0.35f;
        while (elapsed < squashDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / squashDuration);
            body.localScale = new Vector3(scale * (1f + 0.35f * progress), scale * (1f - 0.62f * progress), 1f);
            bodyTilt = Mathf.Lerp(bodyTilt % 360f, 8f, progress);
            yield return null;
        }

        isCrashDone = true;
        onComplete?.Invoke();
    }

    private void Update()
    {
        if (body == null) return;

        float dt = Time.deltaTime;
        float time = Time.time;
        bool isWarning = time - warningStartTime < 2f && strikeMarker.gameObject.activeSelf;

        UpdateHoverPosition(dt, time, isWarning);
        UpdateBodyAnimation(dt, time, isWarning);
        UpdateStrikeMarker(time);
        UpdateTailPhysics(dt, time);
        UpdateKiteString(dt, time);
    }

    private void UpdateHoverPosition(float dt, float time, bool isWarning)
    {
        if (isDiving || isCrashed) return;

        float followX = Mathf.Lerp(homePosition.x, targetX, 1f - Mathf.Exp(-2.2f * dt));
        homePosition = new Vector3(followX, GroundY + hoverHeight, 0f);

        float bob = Mathf.Sin(time * 1.8f) * 0.22f + Mathf.Sin(time * 3.1f) * 0.06f;
        float sway = Mathf.Sin(time * 1.1f) * 0.25f;
        Vector3 desiredPos = homePosition + new Vector3(sway, bob, 0f);

        if (isWarning)
            desiredPos += new Vector3(0f, 0.35f, 0f) + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.04f);

        float timeSinceHit = time - lastHitTime;
        if (timeSinceHit < 0.6f)
            desiredPos += new Vector3(Mathf.Sin(timeSinceHit * 30f) * 0.25f * (1f - timeSinceHit / 0.6f), 0.2f, 0f);

        currentPosition = Vector3.Lerp(currentPosition, desiredPos, 1f - Mathf.Exp(-6f * dt));

        float hitShakeTilt = timeSinceHit < 0.5f ? Mathf.Sin(timeSinceHit * 40f) * 25f * (1f - timeSinceHit / 0.5f) : 0f;
        float desiredTilt = Mathf.Sin(time * 1.3f) * 7f + (targetX - homePosition.x) * -6f + hitShakeTilt;
        bodyTilt = Mathf.Lerp(bodyTilt, desiredTilt, 1f - Mathf.Exp(-5f * dt));
    }

    private void UpdateBodyAnimation(float dt, float time, bool isWarning)
    {
        body.position = currentPosition;
        body.localRotation = Quaternion.Euler(0f, 0f, bodyTilt);

        float flap = Mathf.Sin(time * (isWarning ? 14f : 5f));
        leftWing.localRotation = Quaternion.Euler(0f, 0f, -flap * 14f);
        rightWing.localRotation = Quaternion.Euler(0f, 0f, flap * 14f);
        leftWing.localScale = new Vector3(1f, 1f + flap * 0.08f, 1f);
        rightWing.localScale = new Vector3(1f, 1f - flap * 0.08f, 1f);

        leftWhisker.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 4f) * 12f);
        rightWhisker.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(time * 4f + 1f) * 12f);
        head.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 2.2f) * 5f);

        float eyeAlpha = isWarning || isDiving ? 0.55f + 0.25f * Mathf.Sin(time * 20f) : 0f;
        eyeGlowRenderer.color = new Color(1f, 0.25f, 0.2f, eyeAlpha);

        belly.localScale = Vector3.one * (1f + Mathf.Sin(time * 3f) * 0.06f);

        flashIntensity = Mathf.MoveTowards(flashIntensity, 0f, dt * 3f);
        flashRenderer.color = new Color(1f, 1f, 1f, flashIntensity * 0.8f);
    }

    private void UpdateStrikeMarker(float time)
    {
        if (!strikeMarker.gameObject.activeSelf) return;

        float fadeIn = Mathf.Clamp01((time - warningStartTime) / 0.5f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 16f);

        markerShadowRenderer.color = new Color(0.15f, 0.05f, 0.1f, 0.4f * fadeIn);
        markerShadowRenderer.transform.localScale = new Vector3(1.6f * (0.6f + 0.4f * fadeIn), 0.4f, 1f);

        markerRingRenderer.color = new Color(1f, 0.2f, 0.25f, (0.35f + 0.45f * pulse) * fadeIn);
        markerRingRenderer.transform.localScale = new Vector3(1.2f + pulse * 0.25f, 0.32f + pulse * 0.06f, 1f);
    }

    private void UpdateTailPhysics(float dt, float time)
    {
        Vector2 anchor = body.TransformPoint(new Vector3(0f, -1.5f, 0f));
        Vector2 wind = new Vector2(-1.2f, -0.3f);
        float segmentLength = 0.34f * scale;

        for (int i = 0; i < tailSegments.Count; i++)
        {
            var segment = tailSegments[i];
            Vector2 targetLead = i == 0 ? anchor : tailSegments[i - 1].Position;

            Vector2 velocity = (segment.Position - segment.PreviousPosition) * 0.92f;
            segment.PreviousPosition = segment.Position;
            segment.Position += velocity + (wind + new Vector2(0f, Mathf.Sin(time * 3f + i * 0.7f) * 1.6f)) * (dt * dt * 60f);

            Vector2 offset = segment.Position - targetLead;
            if (offset.sqrMagnitude > 1e-6f)
                segment.Position = targetLead + offset.normalized * segmentLength;

            segment.Transform.position = segment.Position;
            float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg + 90f;
            segment.Transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void UpdateKiteString(float dt, float time)
    {
        Vector3 knotPos = body.TransformPoint(new Vector3(0f, 0.25f, 0f));
        Vector3 anchorPos = isStringCut
            ? knotPos + new Vector3(-1.5f, -2.5f, 0f)
            : new Vector3(knotPos.x - 9f, GroundY - 2f, 0f);

        for (int i = 0; i < kiteStringLine.positionCount; i++)
        {
            float t = i / (float)(kiteStringLine.positionCount - 1);
            Vector3 point = Vector3.Lerp(knotPos, anchorPos, t);
            point.y -= Mathf.Sin(t * Mathf.PI) * (isStringCut ? 0.6f : 1.1f);
            point.x += Mathf.Sin(time * 2f + t * 6f) * 0.08f * t;
            kiteStringLine.SetPosition(i, point);
        }

        if (isStringCut)
        {
            Color color = kiteStringLine.startColor;
            color.a = Mathf.MoveTowards(color.a, 0f, dt * 0.8f);
            kiteStringLine.startColor = kiteStringLine.endColor = color;
        }
    }

    private void OnDestroy()
    {
        if (strikeMarker != null)
            Destroy(strikeMarker.gameObject);
    }
}