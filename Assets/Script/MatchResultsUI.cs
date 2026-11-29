using System.Collections.Generic;
using System.Linq;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>경기 종료 순간 서버가 확정한 기록. 서로 다른 플레이어의 전송 순서에 영향을 받지 않는다.</summary>
public struct MatchResultRecord
{
    public uint PlayerId;
    public string Name;
    public Color Color;
    public PlayerIdleBoil.CharacterStyle Character;
    public int Total, GoalCount, GoalPoints, HitCount, HitPoints, TotalSpent;

    /// <summary>점수와 구매 누적값을 같은 종료 시점에 복사한다.</summary>
    public static MatchResultRecord Capture(PlayerState player)
    {
        var profile = player.GetComponent<NetworkPlayerProfile>();
        var score = player.GetComponent<PlayerScore>();
        var cost = player.GetComponent<PlayerCost>();
        var appearance = player.GetComponent<PlayerIdleBoil>();
        return new MatchResultRecord
        {
            PlayerId = player.netId,
            Name = profile.PlayerName,
            Color = profile.PlayerColor,
            Character = appearance != null ? appearance.Character : PlayerIdleBoil.CharacterStyle.Doll,
            Total = score.Score,
            GoalCount = score.GoalCount,
            GoalPoints = score.GoalPoints,
            HitCount = score.HitCount,
            HitPoints = score.HitPoints,
            TotalSpent = cost != null ? cost.TotalSpent : 0
        };
    }
}

/// <summary>경기 종료 화면과 개인 통계 창을 구성한다. 경기 결과는 서버의 기록만 읽는다.</summary>
[DefaultExecutionOrder(100)]
public sealed class MatchResultsUI : MonoBehaviour
{
    private RaceManager race;
    private RectTransform root;
    private RectTransform testButtonCanvas;
    private RectTransform modal;
    private RectTransform scorePage;
    private RectTransform statsPage;
    private TMP_Text heading;
    private TMP_Text winnerNames;
    private RectTransform winnerBanner;
    private Image revealImage;
    private Material revealMaterial;
    private static readonly int RevealProgress = Shader.PropertyToID("_Progress");
    private static readonly int RevealAspect = Shader.PropertyToID("_Aspect");
    private TMP_FontAsset font;
    private Image scoreTab;
    private Image statisticsTab;
    private Sprite woodBoard;
    private Material pencilMaterial;
    private Texture2D doodleCharacters;
    private bool artworkLoaded;
    private bool showing;
    private bool statisticsOpen;
    private readonly List<MatchResultRecord> records = new(4);
    private readonly List<(int start, int length, Color color)> winnerNameColors = new(4);
    private readonly List<(CanvasGroup group, float alpha, bool interactable, bool raycasts)> hud = new();
    private readonly List<GameObject> crowns = new();
    private static MatchResultsUI instance;
    private static int closedFrame = -1;

    public static bool BlocksMovement => instance != null && instance.showing &&
        (instance.statisticsOpen || closedFrame == Time.frameCount);

    private static readonly Color Ink = new(0.19f, 0.13f, 0.23f);
    private static readonly Color Paper = new(1f, 0.97f, 0.88f);

    /// <summary>도메인 재로드를 끈 시험에서도 이전 창의 입력 잠금을 남기지 않는다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        closedFrame = -1;
    }

    /// <summary>씬의 레이스에 연결한다. UI는 클라이언트에서 결과가 도착한 뒤 한 번 만든다.</summary>
    private void Awake()
    {
        race = GetComponent<RaceManager>();
        instance = this;
    }

    /// <summary>사망 연출의 복구가 끝난 뒤 결과 HUD를 표시하고 기존 HUD만 숨긴다.</summary>
    private void LateUpdate()
    {
        UpdateTestButton();

        if (!race.isClient || !race.IsResults || DeathSequence.IsUIHidden)
            return;

        if (!showing)
            ShowResults();

        if (showing)
            UpdateWinnerPresentation();

        foreach (var saved in hud)
        {
            if (saved.group == null)
                continue;

            saved.group.alpha = 0f;
            saved.group.interactable = false;
            saved.group.blocksRaycasts = false;
        }

    }

    /// <summary>에디터·개발 빌드의 경기 화면 오른쪽 아래에만 임시 결과 확인 버튼을 표시한다.</summary>
    private void UpdateTestButton()
    {
        if (!race.isClient || (!Application.isEditor && !Debug.isDebugBuild))
            return;

        bool visible = !race.IsResults && !DeathSequence.IsUIHidden &&
            !GameMenuUI.BlocksGameplayInput && NetworkClient.localPlayer != null;

        if (visible && testButtonCanvas == null)
        {
            var sourceText = FindFirstObjectByType<TMP_Text>();
            font = sourceText != null ? sourceText.font : TMP_Settings.defaultFontAsset;
            testButtonCanvas = Rect("MatchResultTestCanvas", transform, Vector2.zero, Vector2.zero);
            var canvas = testButtonCanvas.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 490;
            var scaler = testButtonCanvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            testButtonCanvas.gameObject.AddComponent<GraphicRaycaster>();

            var button = Button(testButtonCanvas, "우승 화면 보기", Vector2.zero, new Vector2(290, 70), PreviewResults);
            AnchorCorner(button, new Vector2(1, 0), new Vector2(-175, 65));
        }

        if (testButtonCanvas != null && testButtonCanvas.gameObject.activeSelf != visible)
            testButtonCanvas.gameObject.SetActive(visible);
    }

    /// <summary>점수는 변경하지 않고 서버에 현재 경기의 결과 화면 표시를 요청한다.</summary>
    private void PreviewResults()
    {
        if (NetworkClient.localPlayer != null)
            NetworkClient.localPlayer.GetComponent<PlayerState>()?.CmdPreviewMatchResults();
    }

    /// <summary>최종 참가자를 점수순으로 고정하고 실제 인원수만큼 결과를 만든다.</summary>
    private void ShowResults()
    {
        // SyncVar와 참가자 Spawn이 모두 도착한 화면에서만 구성한다.
        if (NetworkClient.localPlayer == null)
            return;

        if (race.Results.Count == 0)
            return;

        records.AddRange(race.Results.OrderByDescending(record => record.Total).ThenBy(record => record.PlayerId));

        if (records.Count == 0)
            return;

        var sourceText = FindFirstObjectByType<TMP_Text>();
        font = sourceText != null ? sourceText.font : TMP_Settings.defaultFontAsset;
        CacheHUD();
        BuildScreen();
        showing = true;

        bool hasWinner = race.EndReason != RaceEndReason.PlayerDisconnected;
        heading.text = hasWinner ? "최종 우승자" : "경기 종료";
        winnerNameColors.Clear();
        if (hasWinner)
        {
            MatchResultRecord[] winners = records.Where(record => race.Winners.Contains(record.PlayerId)).ToArray();
            int start = 0;
            foreach (MatchResultRecord winner in winners)
            {
                winnerNameColors.Add((start, winner.Name.Length, winner.Color));
                start += winner.Name.Length + 3; // 이름 사이의 " · " 길이.
            }
            winnerNames.text = string.Join(" · ", winners.Select(winner => winner.Name));
        }
        else
            winnerNames.text = "참가자가 퇴장하여 경기가 종료되었습니다.";

        if (hasWinner)
            CreateCrowns();
    }

    /// <summary>결과 창과 톱니바퀴 메뉴를 제외한 화면 HUD의 원래 표시 상태를 기억한다.</summary>
    private void CacheHUD()
    {
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace ||
                canvas.name.StartsWith("GameMenu"))
                continue;

            CanvasGroup group = canvas.GetComponent<CanvasGroup>();
            if (group == null)
                group = canvas.gameObject.AddComponent<CanvasGroup>();

            hud.Add((group, group.alpha, group.interactable, group.blocksRaycasts));
        }
    }

    /// <summary>반응형 결과 Canvas, 비스듬한 우승 배너와 통계 모달을 만든다.</summary>
    private void BuildScreen()
    {
        root = Rect("MatchResultsCanvas", transform, Vector2.zero, Vector2.zero);
        var canvas = root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = root.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root.gameObject.AddComponent<GraphicRaycaster>();

        BuildReveal();

        // 제목과 이름의 배치·등장 동작만 묶는다. 뒤를 가리는 배경 판은 만들지 않는다.
        var banner = Rect("WinnerBanner", root, Vector2.zero, new Vector2(1100, 330));
        winnerBanner = banner;
        AnchorCorner(banner, new Vector2(0.5f, 1), new Vector2(0, -190));
        banner.localRotation = Quaternion.identity;
        heading = Label(banner, "", new Vector2(0, 75), new Vector2(1040, 145), 110, Color.white);
        winnerNames = Label(banner, "", new Vector2(0, -75), new Vector2(1040, 140), 64, Color.white);
        winnerNames.OnPreRenderText += ApplyWinnerNameColors;
        winnerNames.textWrappingMode = TextWrappingModes.Normal;
        winnerNames.enableAutoSizing = true;
        winnerNames.fontSizeMin = 36;
        winnerNames.fontSizeMax = 64;

        var statisticsButton = Button(root, "통계 보기", Vector2.zero, new Vector2(275, 74), () => SetStatistics(true));
        var lobbyButton = Button(root, "게임 나가기", Vector2.zero, new Vector2(275, 74), ReturnToLobby);
        AnchorCorner(statisticsButton, new Vector2(1, 0), new Vector2(-480, 85));
        AnchorCorner(lobbyButton, new Vector2(1, 0), new Vector2(-170, 85));

        modal = Rect("StatisticsModal", root, Vector2.zero, Vector2.zero);
        modal.anchorMin = Vector2.zero;
        modal.anchorMax = Vector2.one;
        var shade = Panel("Shade", modal, Vector2.zero, new Vector2(2400, 1500), new Color(0.04f, 0.02f, 0.07f, 0.6f));
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.sizeDelta = Vector2.zero;
        shade.GetComponent<Image>().raycastTarget = true;
        var board = Rect("StatisticsBoard", modal, Vector2.zero, new Vector2(1420, 780));
        var paper = board.gameObject.AddComponent<Image>();
        EnsureArtwork();
        paper.sprite = woodBoard;
        paper.color = paper.sprite != null ? Color.white : Paper;
        paper.type = Image.Type.Sliced;
        paper.raycastTarget = false;
        scoreTab = WoodTabButton(board, "점수", new Vector2(-545, 320), new Vector2(210, 65), () => ShowTab(false));
        statisticsTab = WoodTabButton(board, "통계", new Vector2(-310, 320), new Vector2(210, 65), () => ShowTab(true));
        WoodTabButton(board, "×", new Vector2(635, 320), new Vector2(65, 65), () => SetStatistics(false));

        scorePage = Rect("Scores", board, new Vector2(0, -25), new Vector2(1320, 600));
        statsPage = Rect("Statistics", board, new Vector2(0, -25), new Vector2(1320, 600));
        BuildScores();
        BuildStatistics();
        ShowTab(false);
        modal.gameObject.SetActive(false);
    }

    /// <summary>우승자 확대가 시작될 때 화면 중앙에서 원형으로 열리는 GPU 합성 막을 만든다.</summary>
    private void BuildReveal()
    {
        if (race.EndReason == RaceEndReason.PlayerDisconnected)
            return;

        Shader shader = Shader.Find("Game/UI/MatchResultReveal");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogError("우승 화면의 원형 밝아짐 셰이더를 불러오지 못했습니다.", this);
            return;
        }

        var rect = Rect("WinnerRadialReveal", root, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        revealImage = rect.gameObject.AddComponent<Image>();
        revealImage.raycastTarget = false;
        revealMaterial = new Material(shader);
        revealMaterial.SetFloat(RevealProgress, 0f);
        revealMaterial.SetFloat(RevealAspect, (float)Screen.width / Mathf.Max(1, Screen.height));
        revealImage.material = revealMaterial;
    }

    /// <summary>실제 시간으로 원형 파동을 열고 제목을 짧게 확대했다가 정착시킨다.</summary>
    private void UpdateWinnerPresentation()
    {
        float elapsed = (float)System.Math.Max(0d, NetworkTime.time - race.ResultsStartedAt);

        if (revealImage != null && revealImage.enabled)
        {
            float progress = Mathf.Clamp01(elapsed / race.ResultRevealDuration);
            revealMaterial.SetFloat(RevealProgress, Mathf.SmoothStep(0f, 1f, progress));
            revealMaterial.SetFloat(RevealAspect, (float)Screen.width / Mathf.Max(1, Screen.height));
            if (progress >= 1f)
                revealImage.enabled = false;
        }

        if (winnerBanner != null && elapsed < 0.6f)
        {
            float scale = elapsed < 0.28f
                ? Mathf.Lerp(0.7f, 1.08f, Mathf.SmoothStep(0f, 1f, elapsed / 0.28f))
                : Mathf.Lerp(1.08f, 1f, Mathf.SmoothStep(0f, 1f, (elapsed - 0.28f) / 0.27f));
            winnerBanner.localScale = Vector3.one * scale;
        }
        else if (winnerBanner != null && winnerBanner.localScale != Vector3.one)
            winnerBanner.localScale = Vector3.one;
    }

    /// <summary>공동 우승 이름도 각자의 로비 색상으로 칠한다. 이름을 리치 텍스트로 해석하지 않는다.</summary>
    private void ApplyWinnerNameColors(TMP_TextInfo textInfo)
    {
        for (int index = 0; index < textInfo.characterCount; index++)
        {
            TMP_CharacterInfo character = textInfo.characterInfo[index];
            if (!character.isVisible)
                continue;

            foreach (var span in winnerNameColors)
            {
                if (character.index < span.start || character.index >= span.start + span.length)
                    continue;

                Color32[] colors = textInfo.meshInfo[character.materialReferenceIndex].colors32;
                for (int corner = 0; corner < 4; corner++)
                    colors[character.vertexIndex + corner] = span.color;
                break;
            }
        }
    }

    /// <summary>1점당 한 칸인 막대와 선택 색상, 캐릭터 그림, 최종 점수를 표시한다.</summary>
    private void BuildScores() => PopulateScores(scorePage, records, null, null, true);

    /// <summary>교대 화면에서도 최종 통계와 같은 나무 틀·얼굴·20칸 그래프를 재사용한다.</summary>
    internal RectTransform BuildTurnScoreBoard(Transform parent, IReadOnlyList<MatchResultRecord> entries,
        List<MatchResultSketchGraphic> bars, List<TMP_Text> totals)
    {
        EnsureArtwork();
        var sourceText = FindFirstObjectByType<TMP_Text>();
        font = sourceText != null ? sourceText.font : TMP_Settings.defaultFontAsset;

        var board = Panel("TurnScoreBoard", parent, Vector2.zero, new Vector2(1420, 780), Paper);
        var image = board.GetComponent<Image>();
        image.sprite = woodBoard;
        image.type = Image.Type.Sliced;
        image.color = woodBoard != null ? Color.white : Paper;
        Label(board, "토탈 점수", new Vector2(0, 326), new Vector2(600, 65), 46, Ink);

        PopulateScores(board, entries, bars, totals, false);
        return board;
    }

    /// <summary>행 배치와 점수 눈금을 공유한다. 교대 화면은 막대와 숫자 참조만 받아 증가분을 그린다.</summary>
    private void PopulateScores(Transform page, IReadOnlyList<MatchResultRecord> entries,
        List<MatchResultSketchGraphic> bars, List<TMP_Text> totals, bool dust)
    {
        Sketch("ScoreGuides", page, new Vector2(100, 10), new Vector2(660, 530),
            MatchResultSketchGraphic.Drawing.ScoreGuides, Ink);
        for (int tick = 0; tick <= 4; tick++)
            Label(page, (tick * 5).ToString(), new Vector2(-230 + tick * 165, -280), new Vector2(65, 38), 23, Ink);
        Label(page, "목표 20점", new Vector2(430, 285), new Vector2(150, 38), 25, Ink);
        Label(page, "총점", new Vector2(555, 285), new Vector2(120, 38), 25, Ink);

        for (int row = 0; row < entries.Count; row++)
        {
            MatchResultRecord record = entries[row];
            int score = record.Total;
            float y = 200 - row * 140;

            Label(page, record.Name, new Vector2(-460, y + 34), new Vector2(270, 45), 29, record.Color);
            Portrait(page, record, new Vector2(-460, y - 24), new Vector2(96, 96));

            var graphic = Sketch("ScoreBar", page, new Vector2(100, y), new Vector2(660, 72),
                MatchResultSketchGraphic.Drawing.ScoreBar, record.Color, score, variation: row + 1);
            bars?.Add(graphic);
            RectTransform bar = graphic.rectTransform;

            if (dust && score > 0)
            {
                var dustRect = Rect("ScoreDust", bar, new Vector2(-330 + score * 16.5f, 0), new Vector2(score * 33, 65));
                dustRect.gameObject.AddComponent<Canvas>();
                dustRect.gameObject.AddComponent<CanvasRenderer>();
                dustRect.gameObject.AddComponent<MatchResultDust>().color = record.Color;
            }

            TMP_Text total = Label(page, score.ToString(), new Vector2(555, y), new Vector2(120, 70), 44, Ink);
            totals?.Add(total);
        }
    }

    /// <summary>서버가 확정한 6개 통계를 실제 참가 인원수만큼 열로 표시한다.</summary>
    private void BuildStatistics()
    {
        string[] labels = { "총점", "골인 횟수", "골인 점수", "적중 횟수", "적중 점수", "총 사용 코스트" };
        Sketch("StatisticsLines", statsPage, Vector2.zero, new Vector2(1320, 600),
            MatchResultSketchGraphic.Drawing.Table, Ink, playerColumns: records.Count);

        for (int row = 0; row < labels.Length; row++)
            Label(statsPage, labels[row], new Vector2(-490, 175 - row * 77), new Vector2(290, 60), 29, Ink);

        float width = 900f / records.Count;
        for (int column = 0; column < records.Count; column++)
        {
            MatchResultRecord record = records[column];
            int[] values = { record.Total, record.GoalCount, record.GoalPoints, record.HitCount, record.HitPoints, record.TotalSpent };
            float x = -315 + width * (column + 0.5f);
            Label(statsPage, record.Name, new Vector2(x, 260), new Vector2(width - 12, 60), 29, record.Color);

            for (int row = 0; row < values.Length; row++)
                Label(statsPage, values[row].ToString(), new Vector2(x, 175 - row * 77), new Vector2(width - 12, 60), 32, Ink);
        }
    }

    /// <summary>공동 우승자 모두의 머리 위에 월드 Canvas 왕관을 붙인다.</summary>
    private void CreateCrowns()
    {
        foreach (uint id in race.Winners)
        {
            if (!NetworkClient.spawned.TryGetValue(id, out NetworkIdentity identity))
                continue;

            var player = identity.GetComponent<PlayerState>();
            var sprite = player.GetComponent<SpriteRenderer>();
            var crown = new GameObject("WinnerCrown", typeof(RectTransform), typeof(Canvas), typeof(CanvasRenderer));
            crown.transform.SetParent(player.transform, false);
            Vector3 top = sprite != null ? new Vector3(sprite.bounds.center.x, sprite.bounds.max.y + 0.7f, 0) : player.transform.position + Vector3.up;
            if (player.TryGetComponent(out NetworkPlayerScore nameplate))
                top.y = Mathf.Max(top.y, nameplate.GetNameTopWorld() + 0.35f);
            crown.transform.position = top;
            // 플레이어 루트의 스케일과 무관하게 월드에서 같은 크기로 표시한다.
            Vector3 parentScale = player.transform.lossyScale;
            crown.transform.localScale = new Vector3(0.01f / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
                0.01f / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)), 0.01f);
            var canvas = crown.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingLayerID = sprite != null ? sprite.sortingLayerID : 0;
            canvas.sortingOrder = 100;
            var rect = (RectTransform)crown.transform;
            rect.sizeDelta = new Vector2(70, 43);
            crown.AddComponent<MatchResultCrown>().raycastTarget = false;
            crowns.Add(crown);
        }
    }

    /// <summary>통계를 여는 본인의 남은 이동·점프 입력을 비워 이동을 중단한다.</summary>
    public void SetStatistics(bool open)
    {
        statisticsOpen = open;
        modal.gameObject.SetActive(open);
        closedFrame = Time.frameCount;
        InputManager.ClearInputs();
        if (NetworkClient.localPlayer != null)
            NetworkClient.localPlayer.GetComponent<PlayerMovement>()?.ResetMovement();
    }

    /// <summary>열린 점수·통계 창이 ESC를 먼저 처리해 같은 입력으로 메뉴까지 열리지 않게 한다.</summary>
    public static bool TryCloseStatistics()
    {
        if (instance == null || !instance.showing || !instance.statisticsOpen)
            return false;

        instance.SetStatistics(false);
        return true;
    }

    /// <summary>같은 모달 안에서 점수 그래프와 상세 통계만 전환한다.</summary>
    private void ShowTab(bool statistics)
    {
        scorePage.gameObject.SetActive(!statistics);
        statsPage.gameObject.SetActive(statistics);
        scoreTab.color = statistics ? Color.white : new Color(1f, 0.92f, 0.78f);
        statisticsTab.color = statistics ? new Color(1f, 0.92f, 0.78f) : Color.white;
    }

    /// <summary>소유 플레이어의 Command를 통해 전원 로비 복귀를 요청한다.</summary>
    public void ReturnToLobby()
    {
        if (NetworkClient.localPlayer != null)
            NetworkClient.localPlayer.GetComponent<PlayerState>()?.CmdReturnResultsToLobby();
    }

    /// <summary>이름은 리치 텍스트로 해석하지 않고 정해진 폭 안에서 표시한다.</summary>
    private TMP_Text Label(Transform parent, string text, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var label = Rect("Label", parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.richText = false;
        label.text = text;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        return label;
    }

    /// <summary>결과에 기록된 캐릭터 종류에 맞는 얼굴 전용 낙서 초상화를 표시한다.</summary>
    private void Portrait(Transform parent, MatchResultRecord record, Vector2 position, Vector2 size)
    {
        EnsureArtwork();
        if (doodleCharacters == null)
            return;

        var image = Rect("Portrait", parent, position, size).gameObject.AddComponent<RawImage>();
        image.texture = doodleCharacters;
        // 얼굴 전용 2×2 시트: 좌상단부터 인형·기사·잭오랜턴·유령 순서다.
        int index = Mathf.Clamp((int)record.Character, 0, PlayerIdleBoil.CharacterCount - 1);
        image.uvRect = new UnityEngine.Rect((index % 2) * 0.5f, index < 2 ? 0.5f : 0f, 0.5f, 0.5f);
        image.raycastTarget = false;
    }

    /// <summary>모든 씬이 공유하는 미리 로드된 결과 UI 그림을 한 번만 찾는다.</summary>
    private void EnsureArtwork()
    {
        if (artworkLoaded)
            return;

#if UNITY_EDITOR
        // 빌드와 달리 에디터 Play에서는 Preloaded Assets가 아직 메모리에 없을 수 있다.
        UnityEditor.PlayerSettings.GetPreloadedAssets();
#endif
        Texture2D[] textures = Resources.FindObjectsOfTypeAll<Texture2D>();
        Texture2D boardTexture = textures.FirstOrDefault(texture => texture.name == "Statistics_WoodBoard");
        doodleCharacters = textures.FirstOrDefault(texture => texture.name == "Statistics_DoodleFaces");
        pencilMaterial = Resources.FindObjectsOfTypeAll<Material>()
            .FirstOrDefault(artwork => artwork.name == "StatisticsColoredPencil");
        if (boardTexture != null)
        {
            // Importer의 Sprite 데이터를 수정하지 않고, UI 전용 9-slice Sprite 하나만 공유한다.
            woodBoard = Sprite.Create(boardTexture, new UnityEngine.Rect(0, 0, boardTexture.width, boardTexture.height),
                Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, new Vector4(80, 80, 80, 80));
            woodBoard.name = "Statistics_WoodBoard_Runtime";
        }
        artworkLoaded = true;
    }

    /// <summary>버튼의 클릭 영역과 표시를 같은 사각형에 맞춘다.</summary>
    private RectTransform Button(Transform parent, string title, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        EnsureArtwork();
        var rect = Rect(title, parent, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = woodBoard;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 4f;
        image.color = woodBoard != null ? Color.white : new Color(0.88f, 0.79f, 0.66f);
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Label(rect, title, Vector2.zero, size - new Vector2(12, 4), 31, Ink);
        return rect;
    }

    /// <summary>통계 탭과 닫기 버튼은 바깥 나무 틀과 같은 반듯한 프레임으로 표시한다.</summary>
    private Image WoodTabButton(Transform parent, string title, Vector2 position,
        Vector2 size, UnityEngine.Events.UnityAction action)
    {
        return Button(parent, title, position, size, action).GetComponent<Image>();
    }

    /// <summary>점수·구분선은 그림 한 장에 굽지 않고 실제 값에 맞춘 정적인 UI 메시로 그린다.</summary>
    private MatchResultSketchGraphic Sketch(string name, Transform parent, Vector2 position, Vector2 size,
        MatchResultSketchGraphic.Drawing kind, Color tint, int value = 0, int playerColumns = 1, int variation = 0)
    {
        var rect = Rect(name, parent, position, size);
        rect.gameObject.AddComponent<CanvasRenderer>();
        var graphic = rect.gameObject.AddComponent<MatchResultSketchGraphic>();
        graphic.Configure(kind, tint, value, playerColumns, variation);

        if (kind == MatchResultSketchGraphic.Drawing.ScoreBar && pencilMaterial != null)
            graphic.material = pencilMaterial;

        return graphic;
    }

    /// <summary>화면 비율이 달라도 배너와 버튼을 화면 모서리 안에 유지한다.</summary>
    private static void AnchorCorner(RectTransform rect, Vector2 anchor, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
    }

    /// <summary>단색 판은 공유 UI 머티리얼을 사용하고 입력을 가리지 않게 만든다.</summary>
    private RectTransform Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var rect = Rect(name, parent, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    /// <summary>기준 해상도의 중앙을 기준으로 UI 사각형을 생성한다.</summary>
    private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    /// <summary>로비 복귀·접속 종료 시 숨긴 HUD와 로컬 입력 차단을 복구한다.</summary>
    private void OnDestroy()
    {
        if (winnerNames != null)
            winnerNames.OnPreRenderText -= ApplyWinnerNameColors;

        if (woodBoard != null)
            Destroy(woodBoard);

        if (revealMaterial != null)
            Destroy(revealMaterial);

        foreach (var saved in hud)
        {
            if (saved.group == null)
                continue;

            saved.group.alpha = saved.alpha;
            saved.group.interactable = saved.interactable;
            saved.group.blocksRaycasts = saved.raycasts;
        }

        foreach (var crown in crowns)
            if (crown != null) Destroy(crown);

        if (instance == this)
            instance = null;
    }
}

/// <summary>별도 이미지 파일 없이 작은 금색 왕관의 UI 메시를 그린다.</summary>
public sealed class MatchResultCrown : MaskableGraphic
{
    /// <summary>일곱 꼭짓점으로 왕관 실루엣을 구성한다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Vector2[] points = { new(-0.5f, -0.4f), new(0.5f, -0.4f), new(0.5f, 0.4f),
            new(0.23f, 0f), new(0f, 0.5f), new(-0.23f, 0f), new(-0.5f, 0.4f) };
        Rect rect = GetPixelAdjustedRect();
        for (int index = 0; index < points.Length; index++)
            mesh.AddVert(rect.center + Vector2.Scale(points[index], rect.size), new Color(1f, 0.75f, 0.15f), Vector2.zero);
        for (int index = 2; index < points.Length; index++)
            mesh.AddTriangle(0, index - 1, index);
    }
}

/// <summary>점수 막대 안에서 작은 먼지 18개만 재사용해 은은하게 떠오르게 한다.</summary>
public sealed class MatchResultDust : MaskableGraphic
{
    /// <summary>먼지 그림은 클릭을 가로채지 않는다.</summary>
    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    /// <summary>활성화된 점수 탭에서만 작은 입자 메시를 갱신한다.</summary>
    private void Update() => SetVerticesDirty();

    /// <summary>입자 오브젝트를 생성하지 않고 재사용하는 사각형 메시를 채운다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        for (int index = 0; index < 18; index++)
        {
            float t = Mathf.Repeat(Time.unscaledTime * 0.14f + index * 0.137f, 1f);
            float x = rect.xMin + rect.width * Mathf.Repeat(index * 0.618f, 1f);
            float y = Mathf.Lerp(rect.yMin, rect.yMax, t);
            Color tint = Color.Lerp(color, Color.white, 0.7f);
            tint.a = Mathf.Sin(t * Mathf.PI) * 0.4f;
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector2(x - 1.5f, y - 1.5f), tint, Vector2.zero);
            mesh.AddVert(new Vector2(x - 1.5f, y + 1.5f), tint, Vector2.zero);
            mesh.AddVert(new Vector2(x + 1.5f, y + 1.5f), tint, Vector2.zero);
            mesh.AddVert(new Vector2(x + 1.5f, y - 1.5f), tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
