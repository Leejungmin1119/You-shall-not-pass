using Mirror;
using UnityEngine;

/// <summary>공격자의 시간 감속 입력과 서버 시각 기준 재사용 대기시간을 관리한다.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(PlayerState))]
public sealed class PlayerTimeSkill : NetworkBehaviour
{
    public const float CooldownDuration = 15f;

    [Header("스테이지 흑백 표시")]
    [SerializeField] private Material grayscaleLit;
    [SerializeField] private Material grayscaleUnlit;
    [SyncVar] private double cooldownEndsAt;
    private PlayerState player;
    private TimeSkillHud hud;

    public float CooldownRemaining => Mathf.Clamp((float)(cooldownEndsAt - NetworkTime.time), 0f, CooldownDuration);

    private bool IsRunnerTurn => player != null && player.IsAttacker && player.CanMove && player.Race.IsRunning;
    public bool CanUse => IsRunnerTurn && !player.Race.IsTimeSkillActive && CooldownRemaining <= 0f;

    /// <summary>동일 플레이어의 역할·생존 상태를 참조한다.</summary>
    private void Awake()
    {
        player = GetComponent<PlayerState>();
    }

    /// <summary>로컬 화면에 한 번만 표시 담당을 연결한다. 원격 플레이어는 별도로 실행하지 않는다.</summary>
    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();

        if (player.Race == null)
            return;

        var effect = player.Race.GetComponent<TimeSkillGrayscale>();

        if (effect == null)
            effect = player.Race.gameObject.AddComponent<TimeSkillGrayscale>();

        effect.Configure(player.Race, grayscaleLit, grayscaleUnlit);

        var raceTimer = FindFirstObjectByType<RaceTimerUI>();
        if (raceTimer != null)
            hud = raceTimer.CreateTimeSkillHud();
    }

    /// <summary>새 경기에서 생성된 플레이어의 스킬을 사용 가능한 상태로 준비한다.</summary>
    public override void OnStartServer()
    {
        base.OnStartServer();
        cooldownEndsAt = 0d;
    }

    public override void OnStopLocalPlayer()
    {
        if (hud != null)
            Destroy(hud.gameObject);

        base.OnStopLocalPlayer();
    }

    /// <summary>소유자의 입력만 서버로 전달한다. UI 입력 맵에서는 스킬 입력이 발생하지 않는다.</summary>
    private void Update()
    {
        if (!isLocalPlayer)
            return;

        bool gameplayInputBlocked = GameMenuUI.BlocksGameplayInput;
        bool canUse = CanUse;
        if (hud != null)
            hud.Refresh(IsRunnerTurn && !gameplayInputBlocked, CooldownRemaining, canUse);

        if (canUse && !gameplayInputBlocked && InputManager.TimeSkillWasPressed)
            CmdUseTimeSkill();
    }

    /// <summary>서버가 발동을 승인한 시점부터 15초를 센다.</summary>
    [Command]
    public void CmdUseTimeSkill()
    {
        if (!CanUse || !player.Race.TryStartTimeSkill(player))
            return;

        cooldownEndsAt = NetworkTime.time + CooldownDuration;
    }
}
