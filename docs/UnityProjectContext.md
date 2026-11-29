# 기획 대비 개발 진행 상태

> **2026-11-29 기본 스테이지 변경:** 로비의 GameplayScene은 `Assets/Scenes/Stage1_LevelTest.unity`다. 기존 Stage1 UI와 결과·교대 기능을 이 씬에서도 사용한다. 아래 최신 씬 전환 검증 기록을 참조한다.

> **2026-11-28 Stage1 UI 복구 기록 추가:** 이 문서 하단의 `Stage1 UI 복구 기준 — 2026-11-28`을 먼저 확인한다. 아래 11월 20일 분석과 UI·결과 흐름이 다르면 최신 복구 기록을 우선한다.

분석일: 2026-11-20 (한국 시간)  
기준 커밋: `4c2e078487c7fdc40b3b8e4a05dde0dc0b7621ef`  
프로젝트: `C:/Users/lee/Documents/GitHub/You-shall-not-pass`

## 참조 기준과 확인 범위

- 지침: `.claude/CLAUDE.md`. Git 변경 작업과 임의 폴더 재구성은 하지 않는다.
- 이번 기획 기준: `C:/Users/lee/Downloads/c266a51a-ba26-4d57-8802-e0297ac7de4a_ExportBlock-6f8b7f9d-d39a-4e2c-a2ae-dd2cc8f6ce4a`의 Markdown 본문과 관련 하위 명세.
- 이번 사용자 지정이 `.claude/CLAUDE.md`에 적힌 11월 8일 내보내기 경로보다 우선한다. 지침 파일 자체는 수정하지 않았다.
- 코드, 씬·프리팹의 직렬화 설정, 아이템 데이터, 커밋 기록, 저장된 검증 기록을 대조했다. Unity 실행·컴파일·빌드·다중 기기 플레이를 이번에 수행하지 않았다.
- 문서의 ‘구현 확인’은 코드 또는 연결 설정의 존재를 뜻한다. 현재 버전의 실행 성공이나 기획상 완성을 뜻하지 않는다.
- 파란색 의견·[제안]·[미정], 과거 기록, ‘쓰지 않게 된 아이디어’를 확정 요구사항과 구분한다. Markdown에서 의견의 색상이 보존되지 않은 부분은 팀 확정 여부를 단정하지 않는다.

## 현재 단계

기본 공수 교대 경기와 네트워크 기반을 갖춘 프로토타입이다. 최근에는 캐릭터 그림, 사망 연출, 슬로우 스킬, 발소리·BGM·배경까지 추가됐다. 남은 큰 작업은 기획과 규칙 합의, 결과 전달과 조작 피드백, 현재 버전의 실제 멀티플레이 검증이다. 작업별 규모가 달라 전체 진행률을 백분율로 계산하지 않았다.

| 영역 | 확인된 구현 | 남은 차이·확인 사항 | 근거 |
| --- | --- | --- | --- |
| 로비 | 최대 4명, 전원 준비 후 5초 카운트다운, 자리 배정, 이름·캐릭터 선택, 호스트 강퇴 | 4종·중복 금지 기획과 달리 3종·중복 허용. 공개 방·입장 승인·채팅·방장 승계는 없음 | `CapstoneRoomManager`, `CapstoneRoomPlayer`, `CapstoneLobbyUI` |
| 경기 규칙 | 최초 공격자 무작위, 이후 참가 순서 교대. 공격자만 이동, 수비자만 함정 사용. 사망·골인 시 교대와 아이템·코스트 초기화 | 기획 골인 +2 / 코드 +1. 카드 뽑기 방식은 현재 순서 결정과 다르며 범위 확정 필요 | `RaceManager`, `rolechangeManager`, `PlayerState` |
| 종료 | 판 전체 900초, 20점 선취, 최고점·공동 승자, 참가자 이탈 시 무승부 종료, 0.5초 뒤 로비 | 결과 화면과 골인·적중 점수의 별도 누적이 없음 | `RaceManager.EndMatch`, `PlayerScore` |
| 경제·보유 | 수비자 시작 100, 5초마다 +10, 상한 300. 공유 컨베이어, 인벤토리 3칸, 우클릭 즉시 들기, 숫자키 선택·취소 | 실패 이유가 화면에 나오지 않음. 부족 코스트 회색 표시·사용 불가 표시·드래그 정렬은 남음 | `PlayerCost`, `ConveyorController`, `PlayerInventory`, `PlayerHeldItem` |
| 아이템 | 폭탄·창 1~3개·커서 조종 미사일·농구공·바위. 서버 구매·사용·적중 및 소유자 득점 경로 | 농구공·바위의 이번 학기 포함 여부 미정. 야구 배트·빙의 장치는 다음 학기 보류이므로 이번 필수 미완성으로 세지 않음 | `SpearNetwork`, `Bomb`, `Spear`, `Missile`, `RoundTrap`, `Assets/SO` |
| 이동·피격 | 이동·가변 점프·벽 점프, 코요테·버퍼, 역할별 표시·충돌. 적중 후 6초 사망 연출, 히트스톱·슬로모션, 시간 정지 보정 | 골인 0.4초·낙사 0.3초 대기, 무적 깜빡임, 골인·득점 시각 연출은 남음 | `PlayerMovement`, `PlayerJumpMotor`, `PlayerState`, `DeathSequence`, `RaceManager` |
| 슬로우 스킬 | E, 공격자 전용. 5초 0.1배 + 1초 복귀, 공격자 이동·판 시간은 유지. 무대 흑백과 BGM 전환 | 사용 가능 표시 없음. 사망 때만 횟수 초기화되므로 스킬 사용 후 골인하면 다음 공격 차례에도 소모 상태 — 의도 확인 필요 | `PlayerTimeSkill`, `RaceManager`, `TimeSkillGrayscale`, `BgmPlayer` |
| 맵 | 실제 게임 씬 Stage1. 고정 대포·회전 불·쿵쿵이·사라지는 바닥·이동 발판 | 난이도·2~3인 밸런스는 사람의 플레이 확인 필요. 과거 문서의 라운드별 동적 맵을 현재 필수로 단정하지 않음 | `LobbyScene.unity` GameplayScene, `Stage1.unity`, 각 맵 함정 스크립트 |
| 화면·소리 | 점수·타이머·카운트다운·진행도 HUD, 공격자 추적·Tab 전체 보기, 할로윈 패럴랙스, BGM·발소리·일부 함정음 | YOUR TURN, 종료·이탈 알림, 스킬 상태, 일부 한글화·폰트, 설정·튜토리얼은 남음 | `RaceTimerUI`, `PlayerInfoHUD`, `RaceProgressUI`, `MapViewController`, `SoundPlayer`, `BgmPlayer` |
| 접속 | Mirror Host/KCP, LAN 검색·직접 IP, 중계 서버 코드와 배포 설정 | LobbyScene의 Relay URL이 비어 있음. 공개 인터넷 서비스 완료로 볼 수 없음 | `CapstoneLanDiscovery`, `LanRoomConnector`, `PasswordRelayTransport`, `Server/PasswordRelay` |

## 기획서 자체에서 먼저 정리할 부분

1. **골인 점수**: 1·2·3·9장과 6-7은 +2를 요구하고, 코드 및 6장 일부 우선순위 표는 +1이다. 10장도 팀 협의가 필요하다고 적는다.
2. **공격 순서**: 11월 6일 확정 기록은 최초 무작위 + 참가 순서다. 3장·7-6에는 카드 뽑기가 추가돼 있다. 단순 연출 추가가 아니라 서버 순서 규칙 변경이다.
3. **캐릭터**: 4종·중복 금지 팀 결정과 현재 3종·중복 허용의 차이가 있다. 4인 중복 금지를 하려면 네 번째 캐릭터가 먼저 필요하다.
4. **시작 보호**: 4장은 반경 3유닛·2초를 제시하지만 3장·5-0·실제 코드는 무적 0.5초 동안 반경 1.5유닛이다. 보호 규칙을 하나로 맞춰야 한다.
5. **복귀·역할 기록**: 6장 일부와 10장에는 ‘역할 구분 없음’, 피격·낙사 후 10유닛 뒤 복귀 같은 이전 모드 설명이 남아 있다. 현재 공수 모드는 차례가 끝나면 출발점으로 초기화한다.
6. **결과 화면과 로비 정책**: 3장은 0.5초 뒤 전원 로비, 7-8은 개별 [로비로]/[나가기]와 방장 승계다. Mirror의 현재 호스트 구조에서 개별 씬 이동·호스트 승계까지 하려면 UI 외 네트워크 설계가 필요하다.
7. **최신 소리 상태**: 7-9와 10장 일부는 배경음악·소리가 없다고 적지만, 9장과 현재 코드는 11월 17일 추가된 BGM·발소리·착지음을 반영한다. ‘없음’ 목록을 그대로 작업 목록으로 쓰면 중복 작업이 된다.

## 다음 작업 권장 순서

### 1. 이번 목표 범위와 규칙 확정

골인 +1/+2, 공격 순서, 캐릭터 4종·중복, 보호 범위, 슬로우 재충전 기준을 정한다. 결과 화면은 우선 승자·점수·종료 사유를 보여주고 방장이 전체 로비로 넘기는 범위부터 할지, 7-8의 개별 복귀·방장 승계까지 할지 나눈다. 다음 학기로 보류한 아이템과 미정 로비 확장 기능을 이번 필수 범위에 자동 포함하지 않는다.

완료 기준: 최신 요구사항 표에서 확정·보류·미정이 나뉘고, 각 규칙의 값과 적용 모드가 하나씩 정해져 있다.

### 2. 최신 버전으로 실제 2~4인 경기 확인

현재 코드를 새로 빌드해 로비 → 준비 → Stage1 → 수비자 구매·사용 → 적중·낙사·골인 → 교대 → 종료 → 재입장을 확인한다. 특히 11월 16일 이후 추가된 슬로우 스킬의 생성 중 함정·사망·골인·흑백 해제·BGM 복귀를 원격 화면에서도 확인한다. 가능하면 실제 서로 다른 PC에서 실행한다.

완료 기준: 각 화면에서 공격자·점수·함정·위치·스킬 해제가 일치하고, 한 판과 재경기까지 진행된다. 시험용 종료 조건 검사와 실제 사람이 플레이한 경기를 구분해 기록한다.

### 3. 경기 결과와 필수 안내 완성

결과 화면에 필요한 골인·적중 점수를 서버에서 별도로 보관하고 승자·공동 우승·이탈 종료를 표시한다. YOUR TURN, 구매·사용 실패 사유, 스킬 사용 가능 여부를 먼저 넣는다. 이후 시간 경고·사용 불가 미리보기·코스트 부족 표시를 연결한다.

완료 기준: 처음 하는 사람이 누구 차례인지, 왜 구매·사용이 안 됐는지, 누가 왜 이겼는지를 로그 없이 알 수 있다.

### 4. 짧은 전환과 캐릭터 요구사항 적용

합의된 골인·낙사 대기와 입력 잠금, 카메라 전환·득점 연출을 연결한다. 4종·중복 금지를 유지한다면 새 캐릭터 리소스와 서버의 선택·준비 중복 검사를 함께 만든다. 큰 연출보다 판정과 전환의 일관성을 먼저 확인한다.

### 5. 실전 밸런스와 접속 범위 마감

2인과 4인에서 공격 성공률, 함정 명중률, 골인·적중 점수 비율, 평균 경기 길이를 기록한다. 인터넷 플레이가 이번 목표라면 공개 중계 서버 배포와 WSS 설정·서로 다른 인터넷 접속 검증을 별도 필수 작업으로 올린다. 설정·튜토리얼·추가 효과음·세부 이펙트는 이 결과에 맞춰 진행한다.

## 환경과 구조

- Unity `6000.3.24f1`, URP `17.3.0`. `QualitySettings.asset`이 `Assets/Settings/UniversalRP.asset`을 참조한다. GraphicsSettings의 전역 파이프라인 값만 보고 Built-in으로 판단하면 안 된다.
- 새 Input System `1.20.0`, Cinemachine `3.1.7`, Unity Test Framework `1.6.0`. `activeInputHandler: 1`.
- 네트워크는 Assets에 포함된 Mirror를 실제 게임 코드가 사용한다. 플랫폼 목표는 PC이며, 저장된 기록에는 Windows x64·macOS 개발 빌드가 있다. Steam 연동 완료는 확인하지 않았다.
- 시작: 빌드 첫 씬 `LobbyScene` → `CapstoneRoomManager.GameplayScene`인 `Stage1` → 기존 방 로비. GameScene·NetworkPlatform·SampleScene도 빌드 목록에 있으나 실제 기본 게임 진입 씬과 구분한다.
- `Assets/Script`: 현재 공수 경기·아이템·이동·화면·소리. `Assets/MyGame/Scripts`: 로비·접속·플레이어 네트워크 및 개발 probe. 두 경로 모두 현재 런타임에 관여한다.
- `Assets/SO`: 아이템·이동 설정. `Assets/MyGame/Prefabs`: 네트워크 플레이어·룸 플레이어. `Assets/Scenes/Stage1.unity`: 경기·함정·HUD·배경 연결.
- 별도 first-party asmdef는 해당 코드 루트에서 발견하지 못했다. 런타임은 기본 Assembly-CSharp, Editor 도구는 Assembly-CSharp-Editor에 속한다. Mirror는 별도 어셈블리들로 구성된다.
- MonoBehaviour/NetworkBehaviour 중심이다. 경기·점수·구매·적중은 서버, 이동은 소유자 클라이언트가 계산한다. SyncVar/SyncList, Command/TargetRpc/ClientRpc 및 아이템 전용 메시지를 사용한다. 아이템·이동 수치는 ScriptableObject, 나머지 일부 규칙은 Inspector·상수에 나뉜다.
- 기존 코드는 중괄호 다음 줄, private 직렬화 필드, 한국어 설명 주석과 역할별 클래스를 주로 사용한다. 명명은 기존 기능별 차이가 있으므로 일괄 변경을 권하지 않는다.
- 이번 세션에 Unity 전용 MCP 도구는 제공되지 않았다. manifest에서 Unity MCP 패키지를 발견하지 못했고, Editor 연결·Console·Play 상태는 확인하지 않았다.

## 검증 기록과 한계

`docs/NETWORK_AUDIT_2026-11-14.md`와 `docs/validation/network-audit-2026-11-14.json`에는 다음 결과가 저장돼 있다.

- 실제 KCP 별도 프로세스 통합 76개, 강퇴 17개, 경계 사례 20개, Node 중계 서버 8개: 합계 121개 통과.
- macOS 개발 빌드 성공(경고 347건), Windows x64 개발 빌드 성공(경고 512건), 수집된 Unity 런타임 오류 0건.
- 네트워크 실행은 Mac 한 대의 Host + 최대 3개 Client다. Windows 실행·Mac/Windows 다중 기기 통신·공개 인터넷·지연/손실 환경 검증은 이 결과에 포함되지 않는다.
- 시간·점수 종료 등 일부 조건은 개발용 서버 fixture로 검사했다. 실제 15분 플레이 통과와 동일하지 않다.
- 기록 이후 11월 16~18일의 스킬·음향·배경·그림 변경이 있다. 과거 성공을 현재 HEAD 전체의 회귀 통과로 표시하지 않는다.
- `Tools/Network/verify_lan.py`, `verify_lobby_kick.py`, `verify_network_edges.py`, `Assets/MyGame/Editor/RaceNetworkChecks.cs`, `Server/PasswordRelay/relay.test.mjs`가 검증 수단이다. Unity Test Framework 설치와 first-party EditMode/PlayMode 테스트 보유를 혼동하지 않는다. 해당 코드 루트에서 별도 테스트 어셈블리는 확인되지 않았다.
- `Assets/MyGame/README.md`, `RACE_NETWORK.md`, 10월 상태 문서의 일부 미구현·미검증 설명은 오래됐다. 현재 코드와 11월 14일 기록이 더 최신인 부분을 우선한다.

분석 시작 시부터 ProjectSettings 네 파일이 변경 상태였다. 해당 설정·코드·씬·프리팹은 수정하지 않았고, 이 문서만 추가했다.

## 주요 근거 파일

기획서 1~10장 및 5·6·7장 관련 하위 명세, `.claude/CLAUDE.md`, `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `ProjectSettings/EditorBuildSettings.asset`, `QualitySettings.asset`, `Assets/Scenes/LobbyScene.unity`, `Stage1.unity`, `Assets/MyGame/Prefabs/NetworkPlatformPlayer.prefab`, `Assets/SO/*.asset`, `Assets/Script/RaceManager.cs`, `rolechangeManager.cs`, `Player/PlayerState.cs`, `Player/PlayerScore.cs`, `Player/PlayerCost.cs`, `Player/PlayerInventory.cs`, `Player/PlayerHeldItem.cs`, `Player/PlayerTimeSkill.cs`, `Player/PlayerIdleBoil.cs`, `SpearNetwork.cs`, `Bomb.cs`, `Missile.cs`, `RoundTrap.cs`, `DeathSequence.cs`, `RaceTimerUI.cs`, `PlayerInfoHUD.cs`, `BgmPlayer.cs`, `Assets/MyGame/Scripts/Network/CapstoneRoomManager.cs`, `PasswordRelayTransport.cs`, `Assets/MyGame/Scripts/Player/CapstoneRoomPlayer.cs`, `NetworkPlayerProfile.cs`, `Assets/MyGame/README.md`, `RACE_NETWORK.md`, `docs/MERGE_MAIN_2026-11-04.md`, `NETWORK_IMPLEMENTATION_STATUS.md`, `NETWORK_AUDIT_2026-11-14.md`, 해당 검증 JSON, `Server/PasswordRelay/README.md`.

## Stage1 UI 복구 기준 — 2026-11-28

사용자 요청: Unity 또는 씬 병합 충돌 뒤에도 이번에 만든 Stage1 UI를 복구할 수 있도록 구성과 동작을 기억한다. 이 절은 구현 의도와 연결 정보이며, 원본 소스·PNG·씬 파일의 백업을 대신하지 않는다. 이전 문서의 ‘결과 화면 없음’, ‘골인 +1’, ‘즉시 로비 복귀’, ‘최초 순서 무작위’ 설명은 현재 구현과 다르다.

### 씬에 저장된 UI와 실행 중 생성되는 UI

- 실제 경기 씬: `Assets/Scenes/Stage1.unity`. UI가 없다고 SampleScene이나 로비 씬의 내용을 임의로 덮어쓰지 않는다.
- Stage1에 직접 연결된 스크립트: `PlayerInfoHUD`, `PlayerInventoryUI`, `RaceTimerUI`, `RaceProgressUI`, `RoleUIVisibility`, `TurnCardSelectionUI`. `RaceManager`, `RaceProgress`, `rolechangeManager`, `DeathSequence`, `MapViewController`, `RaceStartCamera`, `ConveyorController`, `InputManager`도 씬에 연결되어 있다.
- `RaceManager.Awake()`가 같은 오브젝트에 `MatchResultsUI`, `TurnScorePresentation`을 없을 때 자동 추가한다. 결과 창은 에디터의 비실행 Hierarchy에 없어도 정상이다. 중복 Canvas를 수동 추가하지 않는다.
- 로비에서 유지되는 `CapstoneLobbyUI`가 `GameMenuUI.Initialize()`에 `gameMenuBoard`, `settingsGearIcon`, `stageFont`를 전달한다. 메뉴는 Stage1에만 배치된 오브젝트가 아니므로 로비 담당의 연결도 필요하다.

### 경기 중 HUD

- 좌측 상단 플레이어 정보: 이름 → 캐릭터 그림 → 점수. 이름은 로비에서 고른 색상. `PlayerInfoHUD`는 실제 접속 인원만 보여주고 빈 자리의 `—`, `Score: —`는 숨긴다. 투명 배경이며 프로필에 골드는 넣지 않는다.
- 자기 골드: G 금화 그림 + 숫자. 인벤토리는 골드 밑 3칸이며 숫자키 1·2·3과 연결된다. 배치는 Stage1의 RectTransform이 기준이다. `PlayerInventoryUI`의 ‘하단 중앙’ 주석만 보고 위치를 복원하지 않는다.
- 컨베이어: 우측 상단, 상품 아래 금화 + 가격 숫자. `ConveyorController`와 `Assets/Script/Conveyor/ConveyorItem.cs`의 아이템·priceText·아이콘 연결 유지. 좌클릭은 구매 후 인벤토리, 우클릭은 구매 후 손에 들기 경로다.
- `RoleUIVisibility.defenderPanels`: 공격자는 구매·골드·인벤토리 숨김, 수비자는 표시. 네트워크 오브젝트 자체를 꺼서는 안 된다. Solo Test의 함정 사용 허용은 개발용 예외다.
- 중앙 상단 타이머: TIMER 밑 남은 시간, 시작 15:00. `RaceTimerUI`의 3·2·1은 흰 글자/검은 외곽선과 크기 변화로 강조한다.
- 하단 진행도: 낙서 같은 가는 길, Goal 점, 현재 공격자의 선택 색상 점과 라벨, 플레이어별 색상 깃발과 이름. 현재 위치는 뒤로 이동하면 같이 되돌아간다. 수비자 얼굴은 표시하지 않는다. 깃발은 사망 시 최고 기록 갱신 여부를 확정하며 골인·시간 만료 시 기록 초기화. 경로 중간 지점을 쓰는 `RaceProgress` 연결 보존.
- 머리 위 이름: `Assets/MyGame/Scripts/Player/NetworkPlayerScore.cs`의 이름표 표시. 로비 색상 반영, 이름 크기와 왕관 간격 유지. HP 표시를 다시 켜지 않는다.

### 카드 선택

- `TurnCardSelectionUI` + `rolechangeManager`. 10장, 뒷면으로 시작, 왼쪽에서 부채처럼 펼침. 모으기·위아래 섞기 연출은 폐기된 과거 버전이다.
- 마우스가 카드 위에 있을 때 좌클릭 확정. A/D는 선택 커서 이동. 선택 시간 10초. 현재 커서 테두리와 확정 카드 테두리는 구분한다.
- 선택되지 않은 카드는 별도 불탄 PNG가 아니라 셰이더로 가장자리부터 타고 사라짐. 선택 카드의 숫자는 낮은 순으로 공개, 최고 카드는 반짝임 강조. 결과를 보여준 뒤 아래로 내려보냄.
- 캐릭터를 넣은 Your Turn 배너·호박 하이라이트 프리뷰는 현재 사용하지 않는다. 임의로 복구하지 않는다.

### 메뉴와 ESC 우선순위

- `GameMenuUI`: 우측 끝의 작은 톱니바퀴. 나무/종이 컨셉 메뉴에 계속하기, 설정, 게임 나가기 순서. 기둥·못·종이 펄럭임 없음.
- ‘게임 나가기’는 프로그램 종료가 아니라 기존 로비 복귀 경로를 실행한다. 최종 결과 상태에서는 전원 로비 복귀 요청을 사용한다.
- 설정은 가로로 넓은 판에 마스터 볼륨·배경음·효과음 3개. 가는 가로 트랙과 작은 원형 손잡이. `GameAudioSettings`, `VolumeSliderHandle`, `GameMenuBoardImage`의 기존 연결 유지.
- **최신 ESC 수정:** 점수/통계 창만 열렸으면 ESC로 그 창만 닫는다. `GameMenuUI.Update()`가 `MatchResultsUI.TryCloseStatistics()`를 먼저 호출하고 성공 시 즉시 return하여 같은 ESC로 메뉴가 열리지 않게 한다.
- 창이 없는 상태의 다음 ESC는 메뉴 열기, 다시 ESC는 메뉴 닫기. 설정 화면의 ESC는 메인 메뉴로 복귀. 이미 메뉴가 위에 열린 경우에는 메뉴 처리가 우선이다.
- 통계를 연 자기 플레이어만 이동 차단. 닫는 프레임도 입력을 비워 클릭·키가 이동/함정 사용으로 새지 않게 한다.

### 사망 후 점수 그래프와 교대

- `RaceManager` 서버 단계: 피격 사망 `DeathPresentation` 6초 → `TurnScorePresentation` → 암전 완료 후 다음 공격자. 낙사는 6초 피격 연출만 생략하고 같은 점수판을 표시한다.
- `TurnScores`는 `TurnScoreRecord`의 증가 전 총점과 `MatchResultRecord`의 확정 총점을 동기화한다. 사망 요청 시 증가 전 값 보관, 같은 프레임의 적중 지급이 끝난 다음 Update에서 증가 후 값 확정. UI는 점수를 다시 지급하지 않는다.
- `TurnScorePresentation.cs`: 아래에서 상승 0.65초 → 이번 증가분을 한 획씩 칠하기 1.2초 → 확인 대기 1초 → 암전 0.45초 → 교대 후 밝아짐 0.35초. 낙사는 채우기 없이 현재 점수 그대로 표시한다.
- 점수판/사망 연출 동안 기존 HUD 숨김, 이동·구매·설치 차단, 경기 타이머 유지. `DeathSequence`가 `TurnScoreCanvas`를 숨기지 않도록 예외 처리되어 있다. 끝나면 HUD/시간 배율 복구.
- 적중으로 승리 점수에 도달해도 이 흐름을 완료한 뒤 최종 결과로 간다. 골인 +2, 적중 점수 기존 설정, 승리 기준 20점. 테스트에서 런타임 임시로 낮춘 기준은 저장하지 않았다.

### 최종 결과와 점수·통계 그림체

- `MatchResultsUI.cs`: 기존 HUD 대신 결과 화면. 전원을 시작 위치에 생성하고 각자 움직일 수 있음. 통계 창을 열면 본인 이동만 막음. 톱니바퀴는 유지한다.
- 최종 우승자: 중앙 상단 큰 흰색 ‘최종 우승자’, 밑에 로비에서 고른 색상의 이름. 제목/이름 뒤 네모 패널 없음. 공동 우승은 각자 이름 색상 유지. 왕관은 머리 위 이름보다 위에 배치.
- 어두운 화면에서 원형으로 밝아지는 `Assets/Material/MatchResultReveal.shader`. 흰 테두리 없음. 1.5초 확산의 80%(1.2초)부터 1.2초 줌아웃. 카메라는 플레이어마다 다르다. Cinemachine 카메라를 출력 카메라 자식으로 만들지 않는다.
- 우측 아래 통계 보기 / 게임 나가기. 후자는 방을 유지하며 전원 로비 복귀. 임시 ‘우승 화면 보기’는 에디터/개발 빌드에서만 표시하고 점수를 변경하지 않는다.
- 바깥 판: 반듯하고 깔끔한 나무 프레임/크림색 종이. 탭은 점수/통계, X 닫기. 점수 그래프는 기존 4행 구성을 실제 인원만큼 사용한다.
- 얼굴은 실제 게임 스프라이트나 전신 그림이 아니라 **얼굴만 그린 낙서 그림**. 굵고 무딘 유성매직 같은 선, 어린아이의 삐뚤고 거친 빗금 채색. 인형·기사·호박·유령 4종.
- `MatchResultSketchGraphic.cs`: 20칸, 1점=1칸. 빈 칸 구분선도 항상 표시. X/Y 실선 축 없이 옅은 5점 간격 점선과 0·5·10·15·20 숫자 표시. 전체 폭과 눈금 기준 유지.
- **최신 불규칙성 수정:** 규칙적 sin 파형 대신 고정 해시로 칸 폭·높이·기울기, 선 굴곡, 위/아래/구분선의 굵기를 각각 다르게 한다. 한 획 안에서도 필압에 따라 굵기 변화. 채우는 빗금의 간격·각도·굵기도 다르다. 전역 Random이나 프레임 시간으로 모양을 바꿔서 떨리게 하지 않는다.
- 채우기는 플레이어 색상으로 크레파스 빗금을 왕복 한 획씩 그리는 방식. 이미 얻은 칸은 유지하고 새 증가분만 채운다. 사망 점수판과 최종 결과 그래프는 같은 `PopulateScores`/`BuildTurnScoreBoard`/그래픽을 공유한다.
- 통계 탭 6항목: 총점, 골인 횟수, 골인 점수, 적중 횟수, 적중 점수, 총 사용 코스트. 서버가 종료 시 확정한 `MatchResultRecord` 사용.

### 반드시 보존할 아트·프로젝트 연결

- `Assets/Image/UI/Statistics_WoodBoard.png` 및 `.meta`: 현재 나무 판. runtime에서 80px border의 9-slice Sprite 생성.
- `Assets/Image/UI/Statistics_DoodleFaces.png` 및 `.meta`: 활성 얼굴 전용 2×2 atlas. 좌상 인형 / 우상 기사 / 좌하 호박 / 우하 유령. RawImage UV로 선택.
- `Statistics_DoodleCharacters.png`(이전 전신 시트), `Statistics_DoodlePaper.png`(이전 종이)는 현재 활성 얼굴/나무 판 대신 연결하지 않는다.
- `ProjectSettings/ProjectSettings.asset`의 Preloaded Assets에 기존 InputSystem_Actions와 **Statistics_WoodBoard, Statistics_DoodleFaces** 유지. 이전 전신 시트만 넣으면 현재 얼굴이 표시되지 않는다. `EnsureArtwork()`가 메모리에서 이름으로 찾으므로 중요하다.
- `ProjectSettings/GraphicsSettings.asset`의 Always Included Shaders에 MatchResultReveal 유지.
- TMP 글꼴 자산 `Assets/Font/HEEJOY-Bold SDF.asset`의 기존 사용자 변경은 임의 덮어쓰기 금지.
- 신규 코드/PNG/shader와 `.meta`는 함께 보존해야 GUID 연결이 유지된다. Scene만 되돌리는 것으로 코드 생성 UI까지 복구되는 것은 아니다.

### 검증 기록과 복구 후 확인 순서

- 11월 28일 호스트+클라이언트 **총 2개**로 피격 2→3점 채우기, 낙사 점수 유지, 경기 타이머 유지, 조작 차단, 다음 공격자 교대, 승리 시 결과 전환 확인. 전체 밸런스/30경기 검증을 의미하지 않는다.
- 그래프 불규칙성 수정은 솔로 화면에서 20/12/5/0점의 임시 표시 자료로 확인, 컴파일·Console 오류 0. 임시 자료는 씬/데이터로 저장하지 않음.
- ESC 수정은 솔로에서 Input System ESC 누름/해제 입력으로 그래프 닫힘(메뉴 닫힌 채 유지), 다음 ESC 메뉴 열림, 다음 ESC 메뉴 닫힘을 확인. 오류 0.
- VP 실행 초기에 Unity Pipeline 내부 `ExecutionEngineException: String conversion error: Illegal byte sequence` 1건 관찰. 이번 UI 코드에서 발생한 예외로 확인되지 않았고 패키지 수정하지 않음.
- 복구 확인: Stage1의 직렬화 HUD 연결 → RaceManager의 runtime UI 추가 → 두 preloaded 그림 → shader 포함 → 실제 인원수 표시/역할별 HUD → 사망·낙사 그래프/암전·교대 → 최종 통계와 ESC → 방 유지 로비 복귀.
- 이 기록을 남기기 위해 런타임 코드·씬·이미지·Git 상태를 변경하지 않았다. 실제 소스 복구 시에는 현재 파일과 충돌 내용을 먼저 대조하고 사용자 변경을 덮어쓰지 않는다.

## Stage1_LevelTest 전환 및 검증 — 2026-11-29

- 실제 파일명은 `Stage1_LevelTest.unity`이며 `Stage_LevelTest`가 아니다. `Assets/Scenes/LobbyScene.unity`의 `CapstoneRoomManager.GameplayScene`과 활성 Build Settings에 연결했다.
- 새 씬은 기존 Stage1의 필수 경기·UI·카메라·오디오 연결을 이미 포함한다. 사용자 지형·함정 배치를 유지했으며 UI Canvas를 중복 복사하지 않았다.
- Unity에서 씬을 저장해 복제 네트워크 오브젝트의 sceneId 충돌을 해소하고 결과 연출 기본값을 직렬화했다. 기존 Stage1은 수정하지 않았다.
- 로비 호스트 + 가상 클라이언트 총 2개로 새 씬 진입, 시작 연출, 이동/점프, 구매/인벤토리/함정 사용, 실제 낙사·골인 트리거, 사망 점수 UI·교대, 결과/통계, 방 유지 전원 로비 복귀, 재시작까지 확인했다. 재시작 시 점수 0과 새 카드 선택을 확인했다.
- 결과 화면은 기존 개발용 ‘우승 화면 보기’ Command로 확인했다. 전체 15분/20점 경기와 전체 맵 밸런스, 실행 파일 빌드는 이번 검증 범위가 아니다.
- 확인된 추가 게임 실행 오류는 없었다. 시작 전 Editor의 중복 Global Light 기록과 가상 클라이언트 Unity Pipeline 내부 문자열 변환 오류 및 Unity AI 계정 메시지는 별도 이슈다. 실제 경기에서 Global Light/AudioListener/RaceManager 각 1개와 고유 sceneId를 확인했다.
- 검증 후 Play와 가상 클라이언트를 종료하고 로비 씬 하나만 열어 두었다. 로비와 새 스테이지를 Additive로 함께 열어 Play하면 조명/카메라가 중복될 수 있으므로 로비 단독으로 시작한다.
- 상세 검증: `docs/validation/stage1-leveltest-2026-11-29.json`. 기존 11월 28일 UI 복구 기준은 새 씬에도 적용되며, 기본 진입 씬 경로만 이번 기록을 우선한다.

### 시작 카메라 변경 — 2026-11-29

- `RaceStartCamera`는 전체 맵 줌아웃/정지/결승점 클로즈업/출발점 왕복을 사용하지 않는다.
- `previewZoomOutMultiplier=1.25`: 플레이 카메라보다 25% 넓은 시야를 처음부터 고정하고, `startView`에서 `goalView`로 6초 동안 한 번만 SmoothStep 이동한다. 종료 후 기존 Cinemachine 블렌드로 플레이어 복귀 및 카운트다운. 인스펙터의 배율로 조정 가능.
- Stage1_LevelTest 솔로 실행 113개 샘플에서 X=6→157.4996, OrthographicSize=10 고정(플레이 시야 8), X 역행 없음, 경로 오차 최대 약 0.000016유닛 확인.

### 그래프 색연필 표현 변경 — 2026-11-29

- 과장된 칸의 높낮이·기울기·선 굵기 변화를 크게 줄였다. 20칸 틀은 정돈하고 손으로 그린 정도의 미세한 차이만 남긴다.
- 평행 빗금을 한 줄씩 그리는 방식은 폐기했다. 칸 내부 색면에 고정된 종이 결·안료 농도·겹침을 표시하고, 증가분은 채색량에 따라 점차 진해진다. 프레임마다 질감이 움직이지 않는다.
- `Assets/Material/StatisticsColoredPencil.shader` + `StatisticsColoredPencil.mat`를 공유한다. `MatchResultSketchGraphic`의 UV0에 칸 내부 좌표·채색량·고정 씨앗을 전달하며 선에는 색면 질감을 적용하지 않는다.
- `ProjectSettings/ProjectSettings.asset`의 Preloaded Assets에는 기존 3개와 **StatisticsColoredPencil 재질**도 있어야 한다. `MatchResultsUI.EnsureArtwork()`에서 찾아 사망·최종 그래프에 같은 재질을 지정한다. PNG를 생성하거나 캐릭터 초상화를 변경한 작업이 아니다.
- 최초 수정 때 실행 중 재컴파일로 PlayerMovement/SoundPlayer 참조 오류가 반복되었으므로 Play를 종료했다. 깨끗한 솔로 재실행에서는 추가 오류/경고 0과 셰이더 컴파일 메시지 0을 확인했다. 재질을 Play 중 연결하면 설정이 복구될 수 있으므로 Edit Mode에서 Preloaded Assets를 저장한다.

### 골인 공통 점수 연출 연결 — 2026-11-29

- 골인도 즉시 교대하지 않고 `TurnScorePresentation`을 거친다. 골인 플레이어는 Finished 상태로 숨겨지고 점수판 상승 → 색연필 채색 → 대기 → 암전 → 다음 공격자 순서다. 피격 6초 연출을 골인에 추가한 것은 아니다.
- `RaceManager.CaptureTurnScores()`로 지급 전 총점을 보관하고, 골인 +2 지급 뒤 `FinalizeTurnScores(true)`로 확정한다. 적중은 기존처럼 채색, 낙사는 `FinalizeTurnScores(false)`로 점수 유지 표시.
- 공유 표시 플래그는 `AnimateTurnScore`다. 이전 `TurnScoreWasHit` 이름은 골인도 처리하므로 폐기했다.
- 골인 지급 중 `awardingGoal`로 승리 종료 요청을 잠시 보관한다. `endAfterTurn`이 참이면 점수 그래프와 암전이 끝난 뒤 EndMatch로 간다. 골인으로 20점에 도달해도 그래프가 생략되지 않는다.
- 호스트+가상 클라이언트 총 2개: 실제 골인 트리거로 0→2점 채색/교대, 낙사 점수 변화·채색 없음, 점수판 동안 타이머 유지, 테스트용 18점 준비 후 실제 골인 18→20점 채색→ScoreLimit 결과 전환을 모두 확인했다. 승리 기준 20점은 바꾸지 않았고 테스트 점수는 저장하지 않았다.
- 두 화면 모두 StatisticsColoredPencil 재질을 사용했다. 호스트 런타임 오류 0, 가상 클라이언트는 기존 Pipeline 부트스트랩 문자열 변환 오류 1건 외 추가 오류 없음. 검증 후 Play/가상 클라이언트를 종료하고 로비 단독으로 복원했다. 씬은 이번 수정에서 변경하지 않았다.

### 최종 결과 공간의 함정 피격 복귀 — 2026-11-29

- 최종 우승/결과 화면에서 함정에 맞으면 사망 상태·연출·점수·교대 없이 각 플레이어의 `resultStart`로 복귀한다. 낙사 복귀는 기존 경로를 유지한다.
- `PlayerState.CanReceiveHit`는 결과 화면의 살아 있는 전원에게도 허용한다. `TryRecoverResultHit()`가 기존 Respawn의 서버 텔레포트와 소유자 물리 초기화를 사용하며 기존 0.5초 무적을 적용한다. `TryDie()`의 결과 분기는 이 복귀만 호출한다.
- `RaceManager.CanRunHazards`로 고정 함정의 결과 공간 동작을 허용한다. `IsSimulating` 자체를 넓히지 않아 이동 발판 등 다른 시스템의 범위는 바꾸지 않는다.
- 대포·탄환·불기둥·쿵쿵이가 CanRunHazards를 사용한다. 대포/불기둥은 복귀 후 일반 부활 좌표로 다시 덮어쓰지 않게 별도 결과 분기로 끝낸다. 쿵쿵이는 결과에서 공격자가 아닌 참가자도 감지·피격 판정한다.
- `SpearNetwork.OnItemHit`의 결과 분기는 복귀 후 즉시 return하므로 득점이나 일반 적중 연출 메시지를 보내지 않는다. 결과에서 함정 구매/설치를 다시 허용한 것은 아니다.
- 호스트+원격 클라이언트 총 2개: 결과 화면 원격 비공격자의 실제 회전 불기둥 접촉과 쿵쿵이 준비→하강 적중으로 시작점 복귀 확인. 대포 TryKill 경로는 직접 호출 검증. 복귀 직후 중복 피격 차단, Alive 유지, Ended 유지, 점수·round 불변, 두 화면의 복귀 위치 일치를 확인했다.
- 호스트 게임 오류 0. 가상 클라이언트는 기존 Pipeline 내부 문자열 변환 예외 1건 외 추가 오류 없음. 검증 후 Play/가상 클라이언트를 종료했다. 씬·프리팹은 이번에 수정하지 않았다.
