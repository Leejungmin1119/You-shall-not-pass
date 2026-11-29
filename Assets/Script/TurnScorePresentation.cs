using System.Collections.Generic;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>서버가 확정한 이번 차례의 증가 전·후 총점이다. 화면에서는 점수를 지급하지 않는다.</summary>
public struct TurnScoreRecord
{
    public MatchResultRecord Player;
    public int PreviousTotal;
}

/// <summary>골인·사망 뒤 점수판 상승, 색연필 채우기, 암전과 교대 직후 밝아짐을 표시한다.</summary>
[DefaultExecutionOrder(200)]
[RequireComponent(typeof(RaceManager), typeof(MatchResultsUI))]
public sealed class TurnScorePresentation : MonoBehaviour
{
    public const float SlideDuration = 0.65f;
    public const float PaintDuration = 1.2f;
    public const float HoldDuration = 1f;
    public const float BlackoutDuration = 0.45f;
    public const float FadeInDuration = 0.35f;
    public const double TotalDuration = SlideDuration + PaintDuration + HoldDuration + BlackoutDuration;

    private RaceManager race;
    private MatchResultsUI resultsUI;
    private RectTransform root;
    private RectTransform board;
    private CanvasGroup shade;
    private Image blackout;
    private readonly List<MatchResultRecord> records = new(4);
    private readonly List<MatchResultSketchGraphic> bars = new(4);
    private readonly List<TMP_Text> totals = new(4);
    private readonly List<int> displayedScores = new(4);
    private double shownAt = double.NegativeInfinity;
    private double fadeStartedAt = double.NegativeInfinity;
    private bool presenting;

    /// <summary>기존 결과 화면의 그래프 생성 기능과 레이스 시계를 연결한다.</summary>
    private void Awake()
    {
        race = GetComponent<RaceManager>();
        resultsUI = GetComponent<MatchResultsUI>();
    }

    /// <summary>서버 공통 시각으로 표시한다. 느려진 게임 시간과 클라이언트 프레임 수에 의존하지 않는다.</summary>
    private void LateUpdate()
    {
        if (!race.isClient)
            return;

        if (race.IsTurnScorePresentation)
        {
            if (shownAt != race.TurnScoreStartedAt && race.TurnScores.Count > 0)
                BeginPresentation();

            if (presenting)
                UpdatePresentation((float)race.TurnScoreElapsed);

            return;
        }

        if (presenting)
        {
            presenting = false;
            board.gameObject.SetActive(false);
            shade.alpha = 0f;
            fadeStartedAt = NetworkTime.time;
        }

        if (root == null || !root.gameObject.activeSelf)
            return;

        float progress = Mathf.Clamp01((float)(NetworkTime.time - fadeStartedAt) / FadeInDuration);
        blackout.color = new Color(0f, 0f, 0f, 1f - progress);

        if (progress >= 1f)
            root.gameObject.SetActive(false);
    }

    /// <summary>하나의 Canvas를 재사용하고 이번 참가자 기록으로 그래프 행만 다시 구성한다.</summary>
    private void BeginPresentation()
    {
        EnsureCanvas();

        if (board != null)
            Destroy(board.gameObject);

        records.Clear();
        bars.Clear();
        totals.Clear();
        displayedScores.Clear();

        foreach (TurnScoreRecord entry in race.TurnScores)
        {
            records.Add(entry.Player);
            displayedScores.Add(int.MinValue);
        }

        board = resultsUI.BuildTurnScoreBoard(root, records, bars, totals);
        blackout.transform.SetAsLastSibling();
        board.gameObject.SetActive(true);
        root.gameObject.SetActive(true);
        shownAt = race.TurnScoreStartedAt;
        presenting = true;
    }

    /// <summary>판이 올라온 뒤 이번 증가분만 색연필 질감으로 겹쳐 칠하고, 전부 확인한 뒤 검게 덮는다.</summary>
    private void UpdatePresentation(float elapsed)
    {
        float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / SlideDuration));
        board.anchoredPosition = new Vector2(0f, Mathf.Lerp(-1100f, 0f, slide));
        shade.alpha = slide;

        float paint = Mathf.Clamp01((elapsed - SlideDuration) / PaintDuration);

        for (int row = 0; row < bars.Count; row++)
        {
            TurnScoreRecord entry = race.TurnScores[row];
            int before = Mathf.Min(entry.PreviousTotal, entry.Player.Total);
            float visible = race.AnimateTurnScore
                ? Mathf.Lerp(before, entry.Player.Total, paint)
                : entry.Player.Total;

            bars[row].SetFilledPoints(visible);
            int displayed = Mathf.FloorToInt(visible + 0.0001f);

            if (displayedScores[row] != displayed)
            {
                displayedScores[row] = displayed;
                totals[row].SetText("{0}", displayed);
            }
        }

        float fade = Mathf.Clamp01((elapsed - SlideDuration - PaintDuration - HoldDuration) / BlackoutDuration);
        blackout.color = new Color(0f, 0f, 0f, fade);
    }

    /// <summary>기존 HUD와 분리한 최상위 Canvas를 만든다. 조작은 레이스 단계에서 차단한다.</summary>
    private void EnsureCanvas()
    {
        if (root != null)
            return;

        root = (RectTransform)new GameObject("TurnScoreCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler)).transform;
        root.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var background = FullScreenImage("ScoreShade", root, new Color(0.02f, 0.01f, 0.03f, 0.48f));
        shade = background.gameObject.AddComponent<CanvasGroup>();
        blackout = FullScreenImage("TurnBlackout", root, Color.clear);
    }

    /// <summary>해상도와 화면 비율에 관계없이 전체 화면을 덮는 단색 이미지를 만든다.</summary>
    private static Image FullScreenImage(string label, Transform parent, Color color)
    {
        var rect = (RectTransform)new GameObject(label, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>컴포넌트를 끄거나 씬을 떠날 때 화면을 검게 남기지 않는다.</summary>
    private void OnDisable()
    {
        if (root != null)
            root.gameObject.SetActive(false);

        presenting = false;
        shownAt = double.NegativeInfinity;
    }
}
