using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로컬 러너의 시간 감속 스킬을 원형 충전 표시로 보여준다.</summary>
public sealed class TimeSkillHud : MonoBehaviour
{
    private const int ShapeSize = 96;
    private static readonly Color32 Border = new(112, 90, 111, 255);
    private static readonly Color32 Background = new(34, 28, 49, 248);
    private static readonly Color32 RingTrack = new(76, 63, 85, 255);
    private static readonly Color32 ChargingRing = new(167, 123, 93, 255);
    private static readonly Color32 ReadyRing = new(248, 188, 107, 255);
    private static readonly Color32 ReadyIcon = new(255, 226, 178, 255);
    private static readonly Color32 DimIcon = new(158, 136, 157, 255);
    private static readonly Color32 MouseOutline = new(170, 154, 166, 255);
    private static readonly Color32 MouseBody = new(54, 45, 68, 255);
    private static readonly Color32 MouseLeftButton = new(83, 71, 99, 255);
    private static readonly Color32 MouseSeam = new(30, 24, 42, 255);

    private Image rim;
    private Image progress;
    private Image icon;
    private TMP_Text countdown;
    private Texture2D shapes;
    private Sprite disk;
    private Sprite hourglass;
    private Sprite mouse;
    private int shownSeconds = -1;
    private bool ready;

    internal static TimeSkillHud Create(Transform parent, TMP_FontAsset font)
    {
        var root = new GameObject(nameof(TimeSkillHud), typeof(RectTransform), typeof(TimeSkillHud));
        root.SetActive(false);
        root.transform.SetParent(parent, false);
        var rect = (RectTransform)root.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-64f, 128f);
        rect.sizeDelta = new Vector2(64f, 64f);

        var hud = root.GetComponent<TimeSkillHud>();
        hud.Build(rect, font);
        return hud;
    }

    private void Build(RectTransform rect, TMP_FontAsset font)
    {
        CreateShapes();
        rim = MakeImage(rect, "Rim", disk, 64f, Border);
        MakeImage(rect, "Back", disk, 60f, Background);
        MakeImage(rect, "RingTrack", disk, 56f, RingTrack);
        progress = MakeImage(rect, "CooldownFill", disk, 56f, ChargingRing);
        progress.type = Image.Type.Filled;
        progress.fillMethod = Image.FillMethod.Radial360;
        progress.fillOrigin = (int)Image.Origin360.Top;
        progress.fillClockwise = true;
        progress.fillAmount = 0f;
        MakeImage(rect, "Center", disk, 47f, Background);
        icon = MakeImage(rect, "Hourglass", hourglass, 34f, DimIcon);

        countdown = MakeCountdown(rect, font);
        countdown.enabled = false;
        var hint = MakeImage(rect, "RightClick", mouse, 28f, Color.white);
        hint.rectTransform.anchoredPosition = new Vector2(0f, -46.5f);
    }

    private static Image MakeImage(RectTransform parent, string name, Sprite sprite, float size, Color tint)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.rectTransform.sizeDelta = new Vector2(size, size);
        image.sprite = sprite;
        image.color = tint;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text MakeCountdown(RectTransform parent, TMP_FontAsset font)
    {
        var label = new GameObject("Cooldown", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        label.transform.SetParent(parent, false);
        label.rectTransform.sizeDelta = new Vector2(76f, 28f);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        if (font != null)
            label.font = font;

        label.fontSize = 24f;
        label.color = ReadyIcon;
        return label;
    }

    internal void Refresh(bool visible, float remaining, bool canUse)
    {
        if (gameObject.activeSelf != visible)
            gameObject.SetActive(visible);

        if (!visible)
            return;

        progress.fillAmount = Mathf.Clamp01(1f - remaining / PlayerTimeSkill.CooldownDuration);
        if (ready != canUse)
        {
            ready = canUse;
            rim.color = ready ? ReadyRing : Border;
            progress.color = ready ? ReadyRing : ChargingRing;
            icon.color = ready ? ReadyIcon : DimIcon;
        }

        int seconds = Mathf.CeilToInt(remaining);
        if (shownSeconds != seconds)
        {
            shownSeconds = seconds;
            countdown.enabled = seconds > 0;
            icon.enabled = !countdown.enabled;
            if (countdown.enabled)
                countdown.SetText("{0}", seconds);
        }
    }

    /// <summary>부드러운 원판, 모래시계, 마우스 아이콘을 한 텍스처에 만든다.</summary>
    private void CreateShapes()
    {
        int width = ShapeSize * 3;
        var pixels = new Color32[width * ShapeSize];
        float half = ShapeSize * 0.5f;
        for (int y = 0; y < ShapeSize; y++)
        {
            float vertical = y + 0.5f - half;
            float height = Mathf.Abs(vertical);
            float glassWidth = height >= 29f ? 28f : Mathf.Lerp(4f, 22f, height / 29f);
            for (int x = 0; x < ShapeSize; x++)
            {
                float signedX = x + 0.5f - half;
                float horizontal = Mathf.Abs(signedX);
                float circle = half - 1f - Mathf.Sqrt(horizontal * horizontal + height * height);
                float glass = Mathf.Min(glassWidth - horizontal, 35f - height);
                int index = y * width + x;
                pixels[index] = WhiteMask(circle);
                pixels[index + ShapeSize] = WhiteMask(glass);
                pixels[index + ShapeSize * 2] = MousePixel(signedX, vertical);
            }
        }

        shapes = new Texture2D(width, ShapeSize, TextureFormat.RGBA32, false)
        {
            name = "Time Skill HUD Masks",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        shapes.SetPixels32(pixels);
        shapes.Apply(false, true);
        var center = new Vector2(0.5f, 0.5f);
        disk = Sprite.Create(shapes, new Rect(0f, 0f, ShapeSize, ShapeSize), center, 100f, 0, SpriteMeshType.FullRect);
        hourglass = Sprite.Create(shapes, new Rect(ShapeSize, 0f, ShapeSize, ShapeSize), center, 100f, 0,
            SpriteMeshType.FullRect);
        mouse = Sprite.Create(shapes, new Rect(ShapeSize * 2, 0f, ShapeSize, ShapeSize), center, 100f, 0,
            SpriteMeshType.FullRect);
    }

    private static Color32 MousePixel(float x, float y)
    {
        var corner = new Vector2(Mathf.Abs(x) - 12f, Mathf.Abs(y) - 23f);
        float distance = 16f - Vector2.Max(corner, Vector2.zero).magnitude - Mathf.Min(Mathf.Max(corner.x, corner.y), 0f);
        Color inside = MouseBody;
        if (y > 8f)
            inside = x > 2f ? Color.white : (Color)MouseLeftButton;

        if (Mathf.Abs(y - 8f) < 1.5f || (y > 8f && Mathf.Abs(x) <= 2f))
            inside = MouseSeam;

        Color pixel = Color.Lerp(MouseOutline, inside, Mathf.Clamp01(distance - 4f));
        pixel.a = Mathf.Clamp01(distance + 0.5f);
        return pixel;
    }

    private static Color32 WhiteMask(float distance) =>
        new(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(distance + 0.5f) * 255f));

    private void OnDestroy()
    {
        Destroy(disk);
        Destroy(hourglass);
        Destroy(mouse);
        Destroy(shapes);
    }
}
