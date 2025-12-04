using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HeartUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HealthSystemPlayer player; // optional, will try to find if null
    [SerializeField] private Image heartPrefab;        // a UI Image prefab (must have Image component)

    [Header("Sprites")]
    [SerializeField] private Sprite fullHeartSprite;
    [SerializeField] private Sprite emptyHeartSprite;

    [Header("Layout")]
    [SerializeField, Min(0f)] private float spacing = 4f;
    [SerializeField] private Vector2 heartSize = new Vector2(32f, 32f);

    [Header("Positioning")]
    [Tooltip("If true, the hearts container will be anchored to the top-left of the Canvas and placed using Margin.")]
    [SerializeField] private bool anchorTopLeft = true;
    [Tooltip("Margin from the chosen corner (x = horizontal, y = vertical)")]
    [SerializeField] private Vector2 margin = new Vector2(10f, 10f);

    [Header("Animation (sequence)")]
    [SerializeField] private bool animateOnChange = true;
    [SerializeField, Min(0f)] private float staggerDelay = 0.08f; // delay between heart updates

    [Header("New-heart appearance")]
    [Tooltip("Fade in newly created heart images to avoid the default white square flash.")]
    [SerializeField] private bool fadeInNewHearts = true;
    [SerializeField, Min(0f)] private float fadeDuration = 0.18f;
    [Tooltip("Optional scale pop when heart appears.")]
    [SerializeField] private bool popOnAdd = true;
    [SerializeField, Min(0f)] private float popScale = 1.15f;
    [SerializeField, Min(0f)] private float popDuration = 0.12f;

    private readonly List<Image> hearts = new List<Image>();
    private RectTransform rectTransform;
    private Coroutine animateCoroutine;
    private readonly List<Coroutine> runningHeartCoroutines = new List<Coroutine>();

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (player == null)
        {
            player = FindObjectOfType<HealthSystemPlayer>();
        }

        if (player != null)
            player.OnHealthChanged += UpdateHearts;
    }

    void OnDestroy()
    {
        if (player != null)
            player.OnHealthChanged -= UpdateHearts;
    }

    private void UpdateHearts(int current, int max)
    {
        // restart any global animation
        if (animateCoroutine != null)
        {
            StopCoroutine(animateCoroutine);
            animateCoroutine = null;
        }

        // stop per-heart coroutines so we don't overlap
        foreach (var c in runningHeartCoroutines) if (c != null) StopCoroutine(c);
        runningHeartCoroutines.Clear();

        if (animateOnChange)
        {
            animateCoroutine = StartCoroutine(AnimateHeartsRoutine(current, max));
            return;
        }

        // Immediate update (no animation)
        EnsureHeartCount(max);

        for (int i = 0; i < max; i++)
        {
            var img = hearts[i];
            img.sprite = (i < current) ? fullHeartSprite : emptyHeartSprite;
            img.SetNativeSize();
            img.rectTransform.sizeDelta = heartSize;
            // make sure visible immediately
            var c = img.color;
            c.a = 1f;
            img.color = c;
            img.transform.localScale = Vector3.one;
        }

        LayoutHearts(max);
    }

    private IEnumerator AnimateHeartsRoutine(int current, int max)
    {
        EnsureHeartCount(max);

        for (int i = 0; i < max; i++)
        {
            var img = hearts[i];
            img.sprite = (i < current) ? fullHeartSprite : emptyHeartSprite;
            img.SetNativeSize();
            img.rectTransform.sizeDelta = heartSize;

            // If fade/pop is enabled, animate per-heart appearance.
            if (fadeInNewHearts || popOnAdd)
            {
                // start a coroutine per heart (kept so they can run independently)
                var c = StartCoroutine(FadeAndPopIfNeeded(img));
                runningHeartCoroutines.Add(c);
            }
            else
            {
                var col = img.color;
                col.a = 1f;
                img.color = col;
                img.transform.localScale = Vector3.one;
            }

            // Wait a short time to create the "sequence" effect
            if (i < max - 1)
                yield return new WaitForSeconds(staggerDelay);
        }

        LayoutHearts(max);
        animateCoroutine = null;
        runningHeartCoroutines.Clear();
    }

    private IEnumerator FadeAndPopIfNeeded(Image img)
    {
        // Fade in
        if (fadeInNewHearts)
        {
            float t = 0f;
            var start = img.color;
            start.a = 0f;
            img.color = start;

            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                var c = img.color;
                c.a = Mathf.Clamp01(t / Mathf.Max(0.0001f, fadeDuration));
                img.color = c;
                yield return null;
            }

            var end = img.color;
            end.a = 1f;
            img.color = end;
        }

        // Pop scale
        if (popOnAdd)
        {
            float half = popDuration * 0.5f;
            // scale up
            float t = 0f;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(1f, popScale, t / half);
                img.transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            // scale back
            t = 0f;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(popScale, 1f, t / half);
                img.transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            img.transform.localScale = Vector3.one;
        }
    }

    private void EnsureHeartCount(int max)
    {
        // create missing
        while (hearts.Count < max)
        {
            Image newHeart = null;
            if (heartPrefab != null)
            {
                newHeart = Instantiate(heartPrefab, transform);
                newHeart.name = "Heart_" + hearts.Count;
            }
            else
            {
                // create simple Image if no prefab assigned
                GameObject go = new GameObject("Heart_" + hearts.Count, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(transform, false);
                newHeart = go.GetComponent<Image>();
            }

            // Immediately set known sprite and UI defaults to avoid white flash/incorrect placement
            if (emptyHeartSprite != null)
                newHeart.sprite = emptyHeartSprite;
            newHeart.rectTransform.sizeDelta = heartSize;
            newHeart.preserveAspect = true;
            newHeart.raycastTarget = false;
            newHeart.transform.localScale = Vector3.one;

            // If we plan to fade-in, start invisible
            if (fadeInNewHearts)
            {
                var c = newHeart.color;
                c.a = 0f;
                newHeart.color = c;
            }
            else
            {
                var c = newHeart.color;
                c.a = 1f;
                newHeart.color = c;
            }

            hearts.Add(newHeart);
        }

        // destroy extras
        while (hearts.Count > max)
        {
            var img = hearts[hearts.Count - 1];
            hearts.RemoveAt(hearts.Count - 1);
            if (img != null) Destroy(img.gameObject);
        }
    }

    private void LayoutHearts(int max)
    {
        // Simple horizontal layout. Supports an option to put the hearts at top-left with margin.
        float totalWidth = max * heartSize.x + Mathf.Max(0, max - 1) * spacing;

        if (anchorTopLeft)
        {
            // Anchor this container to top-left with the margin.
            rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(0f, 1f);
            rectTransform.pivot = new Vector2(0f, 1f);
            rectTransform.anchoredPosition = new Vector2(margin.x, -margin.y);

            // Place hearts left-to-right starting from the left margin.
            float startX = margin.x + heartSize.x / 2f;
            float yPos = -margin.y - heartSize.y / 2f; // negative because top-left pivot

            for (int i = 0; i < max; i++)
            {
                var rt = hearts[i].rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(startX + i * (heartSize.x + spacing), yPos);
            }
        }
        else
        {
            // Default center behavior (keeps previous center-based placement).
            float startX = -totalWidth / 2f + heartSize.x / 2f;
            for (int i = 0; i < max; i++)
            {
                var rt = hearts[i].rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(startX + i * (heartSize.x + spacing), 0f);
            }

            // keep container centered
            rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;
        }
    }
}
