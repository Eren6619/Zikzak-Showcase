using System;
using UnityEngine;
using UnityEngine.UI;

public class PaperTransition : MonoBehaviour
{
    private const int StripCount = 9;

    private static readonly Vector2[] TitleLayerOffsets =
    {
        new Vector2(0f, -18f),
        new Vector2(0f, -12f),
        new Vector2(0f, -6f),
        Vector2.zero
    };

    [Header("Timing Settings")]
    [SerializeField] private float baseEnterDuration = 0.5f;
    [SerializeField] private float baseExitDuration = 0.55f;
    [SerializeField] private float baseStagger = 0.04f;

    public bool Running => isRunning;

    private RectTransform stripsRoot;
    private RectTransform[] strips;
    private Image[] stripFaces;
    private Image[] stripFolds;
    private Image emblemImage;
    private RectTransform titleCard;
    private CanvasGroup titleCardGroup;
    private Text[] titleLayers;
    private Text subtitleText;
    private Shadow subtitleShadow;
    private PaperGraphic dividerRule;

    private bool hasTitle;
    private bool hasFiredCovered;
    private bool isRunning;

    private float startTime = -10f;
    private float enterDuration = 0.5f;
    private float holdDuration = 0.12f;
    private float exitDuration = 0.55f;
    private float stripStagger = 0.04f;

    private Action onCovered;
    private Action onComplete;

    public static PaperTransition Create(string transitionName, int sortingOrder)
    {
        var canvas = UIKit.MakeCanvas(transitionName, sortingOrder);
        var transition = canvas.gameObject.AddComponent<PaperTransition>();
        transition.BuildStrips(canvas.transform);
        transition.BuildEmblem(canvas.transform);
        transition.BuildTitleCard(canvas.transform);
        transition.stripsRoot.gameObject.SetActive(false);
        return transition;
    }

    private void BuildStrips(Transform parent)
    {
        stripsRoot = UIKit.Stretch(UIKit.Node(parent, "Strips"));
        strips = new RectTransform[StripCount];
        stripFaces = new Image[StripCount];
        stripFolds = new Image[StripCount];

        for (int i = 0; i < StripCount; i++)
        {
            var strip = UIKit.Node(stripsRoot, "Strip" + i);
            strip.anchorMin = new Vector2(i / (float)StripCount, -0.02f);
            strip.anchorMax = new Vector2((i + 1) / (float)StripCount, 1.02f);
            strip.offsetMin = new Vector2(-1f, 0f);
            strip.offsetMax = new Vector2(1f, 0f);
            strip.pivot = new Vector2(0f, 0.5f);
            strip.localScale = new Vector3(0f, 1f, 1f);

            var face = strip.gameObject.AddComponent<Image>();
            face.raycastTarget = true;

            var fold = UIKit.Img(strip, "Fold", null, Color.white);
            UIKit.Stretch(fold.rectTransform);
            fold.rectTransform.anchorMin = new Vector2(i % 2 == 0 ? 0.82f : 0f, 0f);
            fold.rectTransform.anchorMax = new Vector2(i % 2 == 0 ? 1f : 0.18f, 1f);

            strips[i] = strip;
            stripFaces[i] = face;
            stripFolds[i] = fold;
        }
    }

    private void BuildEmblem(Transform parent)
    {
        emblemImage = UIKit.Img(parent, "Emblem", null, Color.white);
        UIKit.Place(
            emblemImage.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(220f, 220f)
        );
        emblemImage.gameObject.SetActive(false);
    }

    private void BuildTitleCard(Transform parent)
    {
        titleCard = UIKit.Node(parent, "TitleCard");
        UIKit.Place(
            titleCard,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 40f),
            new Vector2(1040f, 420f)
        );

        titleCardGroup = titleCard.gameObject.AddComponent<CanvasGroup>();
        titleCardGroup.blocksRaycasts = false;

        titleLayers = new Text[TitleLayerOffsets.Length];
        for (int i = 0; i < titleLayers.Length; i++)
        {
            var layer = UIKit.Label(titleCard, "", 120, Color.white);
            UIKit.Place(
                layer.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 60f),
                new Vector2(1040f, 170f)
            );

            if (i == 0)
                UIKit.TextShadow(layer, new Color(0f, 0f, 0f, 0.28f), new Vector2(0f, -10f));

            titleLayers[i] = layer;
        }

        dividerRule = UIKit.Draw(titleCard, "Rule", painter =>
        {
            Vector2 center = painter.R.center;
            float halfWidth = painter.R.width * 0.5f;
            var lineColor = new Color(1f, 1f, 1f, 0.85f);

            painter.Poly(lineColor, center + new Vector2(-halfWidth, -2f), center + new Vector2(-26f, -2f), center + new Vector2(-26f, 2f), center + new Vector2(-halfWidth, 2f));
            painter.Poly(lineColor, center + new Vector2(26f, -2f), center + new Vector2(halfWidth, -2f), center + new Vector2(halfWidth, 2f), center + new Vector2(26f, 2f));
            painter.Poly(lineColor, center + new Vector2(-14f, 0f), center + new Vector2(0f, -14f), center + new Vector2(14f, 0f), center + new Vector2(0f, 14f));
        });
        UIKit.Place(
            dividerRule.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -54f),
            new Vector2(420f, 30f)
        );

        subtitleText = UIKit.Label(titleCard, "", 46, Color.white, false);
        UIKit.Place(
            subtitleText.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -122f),
            new Vector2(1000f, 70f)
        );
        subtitleShadow = subtitleText.gameObject.AddComponent<Shadow>();
        subtitleShadow.effectDistance = new Vector2(0f, -4f);

        titleCard.gameObject.SetActive(false);
    }

    public void PlayTitled(Color color, string title, string subtitle, Action coveredCallback, Action completeCallback, float speed = 1f)
    {
        float safeSpeed = Mathf.Max(0.01f, speed);
        Play(color, null, coveredCallback, completeCallback, safeSpeed);

        hasTitle = true;
        holdDuration = 0.95f / safeSpeed;

        int fontSize = title.Length > 12 ? 100 : 128;
        Color[] layerColors =
        {
            PaperPainter.Shade(color, 0.42f),
            PaperPainter.Shade(color, 0.66f),
            PaperPainter.Shade(color, 1.18f),
            Color.white
        };

        for (int i = 0; i < titleLayers.Length; i++)
        {
            titleLayers[i].text = title;
            titleLayers[i].fontSize = fontSize;
            titleLayers[i].color = layerColors[i];
        }

        subtitleText.text = subtitle ?? "";
        subtitleShadow.effectColor = PaperPainter.Shade(color, 0.5f);
        dividerRule.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
        titleCardGroup.alpha = 0f;
    }

    public void Play(Color color, Sprite icon, Action coveredCallback, Action completeCallback, float speed = 1f)
    {
        float safeSpeed = Mathf.Max(0.01f, speed);
        hasTitle = false;

        if (titleCard != null)
            titleCard.gameObject.SetActive(false);

        for (int i = 0; i < StripCount; i++)
        {
            float brightness = i % 2 == 0 ? 1f : 0.9f;
            stripFaces[i].color = new Color(color.r * brightness, color.g * brightness, color.b * brightness, 1f);
            stripFolds[i].color = new Color(color.r * brightness * 0.82f, color.g * brightness * 0.82f, color.b * brightness * 0.82f, 1f);
        }

        emblemImage.sprite = icon;
        emblemImage.gameObject.SetActive(false);

        enterDuration = baseEnterDuration / safeSpeed;
        exitDuration = baseExitDuration / safeSpeed;
        holdDuration = (icon != null ? 0.25f : 0.1f) / safeSpeed;
        stripStagger = baseStagger / safeSpeed;

        onCovered = coveredCallback;
        onComplete = completeCallback;
        hasFiredCovered = false;
        isRunning = true;
        startTime = Time.unscaledTime;

        stripsRoot.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!isRunning) return;

        float elapsed = Time.unscaledTime - startTime;
        float enterTotal = enterDuration + stripStagger * (StripCount - 1);

        if (elapsed < enterTotal + holdDuration)
        {
            UpdateEnterAndHold(elapsed, enterTotal);
            return;
        }

        UpdateExit(elapsed - enterTotal - holdDuration);
    }

    private void UpdateEnterAndHold(float elapsed, float enterTotal)
    {
        for (int i = 0; i < StripCount; i++)
        {
            float progress = EaseInOut((elapsed - i * stripStagger) / enterDuration);
            strips[i].pivot = new Vector2(0f, 0.5f);
            strips[i].localScale = new Vector3(progress, 1f, 1f);
            strips[i].localRotation = Quaternion.Euler(0f, 0f, (1f - progress) * (i % 2 == 0 ? -4f : 4f));
        }

        if (elapsed >= enterTotal && !hasFiredCovered)
        {
            hasFiredCovered = true;

            if (hasTitle)
                titleCard.gameObject.SetActive(true);

            if (emblemImage.sprite != null)
            {
                emblemImage.gameObject.SetActive(true);
                emblemImage.transform.localScale = Vector3.one * 0.6f;
            }

            onCovered?.Invoke();
        }

        if (hasTitle && titleCard.gameObject.activeSelf)
        {
            float cardElapsed = elapsed - enterTotal;
            float alpha = Mathf.Clamp01(cardElapsed / 0.22f);
            float easeOut = 1f - Mathf.Pow(1f - Mathf.Clamp01(cardElapsed / 0.45f), 3f);

            titleCardGroup.alpha = alpha;
            titleCard.localScale = Vector3.one * (0.9f + 0.1f * easeOut);

            for (int i = 0; i < titleLayers.Length; i++)
                titleLayers[i].rectTransform.anchoredPosition = new Vector2(0f, 60f) + TitleLayerOffsets[i] * easeOut;

            dividerRule.rectTransform.localScale = new Vector3(easeOut, 1f, 1f);
        }

        if (emblemImage.gameObject.activeSelf)
        {
            float emblemProgress = Mathf.Clamp01((elapsed - enterTotal) / Mathf.Max(0.01f, holdDuration));
            float popScale = 1f + Mathf.Sin(emblemProgress * Mathf.PI) * 0.12f;
            emblemImage.transform.localScale = Vector3.one * popScale;
            emblemImage.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(emblemProgress * Mathf.PI * 2f) * 6f);
        }
    }

    private void UpdateExit(float exitElapsed)
    {
        bool allFinished = true;

        for (int i = 0; i < StripCount; i++)
        {
            float progress = EaseInOut((exitElapsed - i * stripStagger) / exitDuration);
            if (progress < 1f)
                allFinished = false;

            strips[i].pivot = new Vector2(1f, 0.5f);
            strips[i].localScale = new Vector3(1f - progress, 1f, 1f);
            strips[i].localRotation = Quaternion.Euler(0f, 0f, progress * (i % 2 == 0 ? 4f : -4f));
        }

        if (hasTitle && titleCard.gameObject.activeSelf)
        {
            float fadeAlpha = 1f - Mathf.Clamp01(exitElapsed / 0.2f);
            titleCardGroup.alpha = fadeAlpha;
            titleCard.localScale = Vector3.one * (1f + 0.05f * (1f - fadeAlpha));

            if (fadeAlpha <= 0f)
                titleCard.gameObject.SetActive(false);
        }

        if (emblemImage.gameObject.activeSelf)
        {
            float shrinkProgress = Mathf.Clamp01(exitElapsed / 0.25f);
            emblemImage.transform.localScale = Vector3.one * (1f - shrinkProgress);

            if (shrinkProgress >= 1f)
                emblemImage.gameObject.SetActive(false);
        }

        if (allFinished)
        {
            isRunning = false;
            stripsRoot.gameObject.SetActive(false);
            emblemImage.gameObject.SetActive(false);
            titleCard.gameObject.SetActive(false);
            hasTitle = false;
            onComplete?.Invoke();
        }
    }

    private static float EaseInOut(float t)
    {
        t = Mathf.Clamp01(t);
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }
}