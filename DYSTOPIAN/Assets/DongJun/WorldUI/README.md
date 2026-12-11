# World UI

미로 보드의 동작 설계와 Figma 최신 화면의 배치를 독립 컴포넌트로 구현했습니다. 기존 게임 스크립트는 수정하지 않습니다.

배치 기준은 Figma의 `게임 입장 전 / 로비`, `인게임` 섹션입니다. `Legacy` 섹션은 사용하지 않았습니다. 3308px 너비의 설계 프레임 중 왼쪽 1920×1080 게임 화면만 구현하고, 오른쪽 주석 및 애니메이션 설명은 UI에 포함하지 않습니다. 참고용 게임 배경/캐릭터/아이콘 이미지는 요청에 따라 교체 가능한 단색 Image로 유지합니다.

## 시작

- `Prefabs/WorldUI.prefab`: Core 같은 공통 씬에 한 개 배치할 UI입니다. 자동 전역 생성은 하지 않습니다.
- `Scenes/WorldUI_Test.unity`: 별도 기능 확인 씬입니다. ESC 또는 오른쪽 위 버튼으로 일시정지합니다.
- 테스트 씬 하단 버튼으로 영화 연출, 맵 알림, 팝업, 게임 오버, 결과, 초기화, 로비/인게임 전환을 확인할 수 있습니다. 이 조작부는 프리팹에 포함되지 않습니다.
- `Assets/DongJun/Scenes/AddtiveScenes/Core.unity`에는 실제 스테이지용 UI를 연결했습니다. Core를 열고 Play하면 로비에서 시작하며 오른쪽으로 걸어 1-1로 진입할 수 있습니다.

## 확정 동작

- 로비에서는 OFF(게임 종료), 인게임에서는 OUT(로비 복귀)을 표시합니다. `SetLobby(bool)`로 변경합니다.
- 로비는 카운트다운 없이 즉시 재개합니다. 펼쳐진 메뉴와 상단 허브는 역방향 애니메이션으로 닫힙니다.
- 인게임 재개 시 `3 → 2 → 1 → 0`을 현재 BPM의 한 박씩 표시한 뒤 원래 `Time.timeScale`로 복원합니다. Figma의 GO 표기보다 사용자가 확정한 숫자 0과 네 박 동작을 우선합니다.
- 카운트다운 중 ESC 또는 일시정지 버튼을 누르면 취소하고 일시정지 메뉴로 돌아갑니다. 다음 재개는 다시 3부터입니다.
- 일시정지 허브는 상단 중앙에서 내려오고, 설정/재개/종료(또는 나가기) 버튼이 허브에서 펼쳐집니다. 카운트다운은 허브 안에 표시합니다.
- 미니맵과 맵 이름은 왼쪽 위에 배치했습니다. 하단 HUD는 왼쪽 원형 체력 바(로비에서는 골드)와 오른쪽 원형 인디케이터만 남깁니다. 리듬 막대, 판정선, 중앙 콤보, 검 게이지는 생성하지 않습니다. Core의 체력은 실제 PlayerHealth와 연결됩니다.
- `ScreenUI.Out(duration)`은 화면 밖, `In(duration)`은 화면 안으로 이동합니다.
- `MovieStart(duration, distance)`와 `MovieEnd(duration, distance)`는 초 단위 시간과 Canvas 좌표의 이동량을 받습니다. 매니저의 인자 없는 오버로드는 Inspector 기본값을 사용합니다.
- 영화 진입부터 퇴장 완료까지 ESC 및 일시정지 버튼을 잠급니다. 영화 진입은 게임 시간이나 BGM을 자동으로 멈추지 않습니다. 연출의 게임 진행 제어는 호출자가 담당합니다.
- `LyricsFadeIn(float duration = .3f)` / `LyricsFadeOut(float duration = .3f)`로 가사를 지정한 초 동안 페이드합니다. 숨겨진 가사는 투명도 0부터 표시하고, 반대 페이드로 전환하면 현재 투명도에서 이어집니다. 시간이 0 이하면 즉시 처리하며, 페이드 아웃 완료 시 가사 오브젝트를 숨깁니다. `WorldUIManager`에서 호출할 수 있고, 반환값은 없습니다.
- `LyricsEnable()` / `LyricsDisable()`은 진행 중인 가사 페이드를 취소하고 즉시 표시/숨김 처리합니다. 다시 표시할 때 투명도는 1로 복구됩니다. 가사 문구는 `SetLyrics(string)`으로 따로 지정합니다. `MovieEnd()`·초기화·UI 비활성화도 가사 페이드를 중단하고 즉시 숨깁니다.
- UI 애니메이션과 카운트다운은 DOTween의 independent update를 사용합니다. 변경 중인 tween을 취소하여 재호출 시 누적하지 않습니다.
- 매니저 비활성화/씬 종료 시 UI가 소유한 시간 정지를 해제합니다.

## 이미지 교체

버튼, 커버, 패널, 미니맵, 인디케이터는 모두 Unity UI `Image`입니다. 프리팹의 해당 오브젝트에서 **Source Image**를 지정하고, 이미지 원래 색을 사용하려면 **Color**를 흰색으로 바꿉니다. 단색은 역할 구분용입니다. 텍스트는 자식 오브젝트이므로 이미지에 글씨가 포함되어 있다면 끌 수 있습니다.

## 후속 시스템 연결

- `WorldUIAudio.bgmSources`: UI가 일시정지할 BGM AudioSource만 지정합니다. 효과음/카운트다운은 넣지 않습니다. UI가 멈춘 재생 중 소스만 다시 재생합니다.
- `WorldUIAudio.SetBpm(float)`: 음악 관리자가 곡 변경 시 BPM을 전달합니다. 미연결 기본값은 120입니다.
- `onPauseRhythm` / `onResumeRhythm`: BGM뿐 아니라 리듬 판정의 시계도 함께 멈추고 복원할 연결 지점입니다. DSP 시계는 `Time.timeScale`만으로 정지하지 않습니다.
- 선택적 `FreeRhythmWorldUIAdapter`에 `WorldUIAudio`와 `FreeRhythmSystem`을 연결하면 기존 소스를 수정하지 않고 BPM 및 판정 시계를 연결할 수 있습니다. FreeRhythm이 직접 관리하는 음악 소스는 `bgmSources`에 중복 등록하지 않습니다.
- 기존 `Dystopian.Rhythm.RhythmSystem`에는 판정 시계 Pause/Resume API가 없어 자동 연결하지 않았습니다. 이 컴포넌트의 BGM만 멈추는 연결은 노트/판정 시계와 어긋나므로 사용하지 않습니다.
- `WorldUIManager.onReturnToLobby`: 실제 게임 진행 관리자의 복귀 함수를 연결합니다. 런타임 `AddListener`로 연결하는 경우 `HasLobbyHandler = true`도 설정합니다. 미연결 상태에서 OUT 확인은 씬을 추측해서 바꾸지 않고 경고합니다.
- `LiveMiniMap`은 실제 `MiniMapTarget`의 Transform/Collider를 읽어 미니맵을 그립니다. 바닥/벽은 파란 회색, 플레이어는 초록색, 적은 빨간색, 목표는 파란색으로 표시합니다. 적의 사망/비활성화/리스폰도 반영합니다.
- 씬 오브젝트에 `MiniMapTarget`을 추가하고 종류를 지정하면 됩니다. Geometry/Structure는 Collider의 실제 영역을, Player/Enemy/Goal은 실제 위치를 표시합니다. 기존 적 스크립트/원본 프리팹은 변경하지 않고 씬 인스턴스에만 표식을 추가합니다.
- 기본 투영은 횡스크롤용 XY이며, `projectionRoot`로 맵의 로컬 좌표계를 지정하거나 XZ 투영으로 전환할 수 있습니다. `worldRoot`를 지정하면 해당 맵 아래의 표식만 표시합니다.
- 미니맵 자동 갱신은 `LiveMiniMap.LateUpdate`, 실제 인디케이터 갱신은 `StageWorldUIBridge.LateUpdate`가 각각 한 번 담당합니다. `ScreenUI.onMiniMapTick` / `onIndicatorTick`은 외부 확장용 이벤트로 유지하며, 같은 자동 갱신을 중복 연결하지 않습니다. 수동 미니맵 제어는 `autoTick = false`와 `Tick()`으로 가능합니다.
- `PauseUI.onEnterSyncAdjust` / `onSyncOffsetChanged`: 싱크 조정 UI 진입 및 오프셋 변경입니다. 오프셋 이벤트 단위는 초이며 실제 판정 적용/저장은 외부 시스템에서 합니다.
- `GameOver()`는 검은 가림막을 위아래에서 닫습니다. 완전히 덮이면 `onGameOverCovered`가 발생합니다. 실제 로비 이동/텔레포트는 이 이벤트에 연결합니다.
- `onGameOverStarted`에는 플레이어 조작 잠금, `onGameOverControlAvailable`에는 로비 조작 허용을 연결할 수 있습니다. UI 외의 플레이어/전투 로직은 이 패키지가 직접 변경하지 않습니다.
- `autoRevealGameOver = true`는 독립 실행용 기본값입니다. 실제 비동기 로비 복귀를 연결할 때는 false로 바꾸고, 복귀 완료 시 `RevealGameOver()`를 호출합니다. 테스트 씬은 화면이 덮인 후 바로 로비 결과 표시를 시연합니다.
- `ShowResult(GameOverResult)`로 도달 스테이지, 진행률(0~100), 최고 콤보, 총 피해량, NPC 대사를 전달합니다. `ShowResult(string)`는 추가 설명 문구를 위한 호환 오버로드입니다.
- 결과는 가림막 뒤에 미리 배치됩니다. 가운데부터 화면이 열리면서 `GAME`과 `OVER`가 좌우에 나타나고, 결과 네 항목과 NPC 대사를 보여줍니다. 대사 시작 후 `dialogueLeadSeconds`가 지나기 전에는 입력으로 건너뛸 수 없습니다.
- 대사 선행 시간이 지나면 `onGameOverControlAvailable`이 발생하고 입력을 받습니다. 이후 아무 키를 누르면 결과/대사가 페이드아웃되고 가림막이 위아래로 완전히 나갑니다. 완료 시 `onGameOverDismissed`가 발생하며 로비 UI로 돌아옵니다.
- 싱크 조정은 기존 오프셋 UI/이벤트를 유지합니다. Figma의 빈 게임 설정/키 설정 창은 색 구분 패널과 진입 이벤트까지 구현하며, 실제 설정 시스템은 후속 연결 대상입니다.
- `PopUp(PopUpKind, message, agree, cancel, onAgree, onCancel)`: Notice/Confirm/Warning 기본 팝업입니다. 콜백은 한 번만 실행됩니다.

`WorldUILegacyPauseGuard`는 이 프리팹이 존재하는 동안 기존 `PauseMenuController`의 입력과 캔버스를 런타임에만 비활성화하고, 제거될 때 이전 상태로 되돌립니다. 재활성화 시 즉시 다시 적용하며, 최초 실행 시 뒤늦게 자동 생성되는 메뉴는 첫 프레임 후에도 확인합니다. 기존 소스와 프리팹은 변경하지 않습니다.

## 제작 및 검증 도구

### 실제 스테이지 연결

- `StageWorldUIBridge`는 Core의 기존 `AdditiveMapFlow`와 `SideViewCameraFollow`를 읽습니다. 기존 가로/세로 추적, 경계 제한, 회전과 고정 보스방 카메라를 재구현하거나 덮어쓰지 않습니다.
- 미니맵에는 현재 구역 씬의 실제 지형/적과 Core의 플레이어만 표시합니다. Additive로 미리 로드한 이웃 구역의 적은 제외합니다. 씬 변경/동적 생성 시 표식은 런타임에 연결됩니다.
- 적의 식별 기준은 `Enemy` 태그입니다. 현재 구역 오브젝트에 이 태그만 지정하면 미니맵·남은 적 수·화면 밖 인디케이터가 함께 추적합니다. 체력 컴포넌트는 필수가 아니며, 기존 EnemyHealth/BossHealth/EnemyHealthDummy가 있으면 사망도 반영합니다. 태그 제거, 비활성화, 삭제 시 표시에서 제외합니다. 부모와 자식에 모두 Enemy 태그가 있으면 최상위 태그 오브젝트 하나로 집계합니다. 새 대상 발견에는 최대 0.5초가 걸릴 수 있습니다.
- `OffscreenEnemyUI`는 화면 밖의 살아 있는 적을 상하좌우 가장자리의 빨간 화살표로 알리고, 같은 방향의 적은 숫자로 묶습니다. 몸 일부가 화면 안에 보이면 해당 적의 가장자리 표시는 숨깁니다. 화면 재진입·사망·구역 변경도 반영하며 일시정지/카운트다운·영화·게임 오버·로비에서는 표시하지 않습니다. 네 표시를 재사용하고, DOTween으로 등장/퇴장 페이드를 처리합니다.
- Core의 `Screen UI/Offscreen Enemy Indicators`에서 Sprite·색·크기·가장자리 간격·숫자 표시를 조절할 수 있습니다. 기존 `IndicatorArrow.png`를 사용하므로 화살표 이미지는 교체 가능합니다. `Dystopian > World UI > Connect Offscreen Enemy Indicators`로 기존 Core UI에 연결하며, 프로젝트에 Enemy 태그가 없으면 추가합니다. 테스트로 배치한 적 인스턴스에만 태그를 지정하고 원본 적 프리팹은 변경하지 않습니다.
- `IndicatorUI`는 평상시 다음 구역 입구 방향을 카메라 좌표로 계산합니다. 전투 중에는 현재 구역에서 살아 있고 활성화된 적 수를 표시합니다. 5스테이지부터 비전투 길 안내는 `?`로 바뀝니다. 보스의 단일 노트 공격 횟수는 실제 `MerlinBossCombat.SingleNoteCounter`를 읽습니다.
- 보스 패턴 주기는 `StageWorldUIBridge.merlinPatternInterval`로 지정합니다. 현재 Merlin의 실제 찌르기/휘두르기 교대 주기에 맞춰 2입니다. N회째 공격 직전인 N-1회에서 원이 가득 차고, N회째 공격이 처리되면 다음 주기로 초기화됩니다. 다른 보스는 해당 전투 시스템의 횟수와 주기를 `IndicatorUI.ShowBossAttacks(total, interval)`에 전달하면 됩니다.
- 화살표와 숫자의 전환/보스 원형 게이지에는 DOTween을 사용합니다. `Materials/IndicatorArrow.png`와 각 Image는 교체할 수 있습니다.
- 왼쪽 체력 값/원형 게이지는 실제 `PlayerHealth`를 읽습니다. 기존 Core의 시작 체력이 0이어서 플레이 가능한 테스트를 위해 씬의 시작 체력을 최대로 설정했습니다.
- `StageDamageAdapter` 하나가 플레이어·일반 적·보스의 체력을 구분하고 기존 두 전투 인터페이스를 연결합니다. 플레이어/적/카메라 원본 소스와 원본 적 프리팹은 수정하지 않습니다.
- Core 플레이어의 루트 레이어는 적의 탐색/공격 마스크와 맞도록 `Player`로 설정했습니다. 기존 `PlayerHealth.TakeDamage`는 양수 피해를 체력에 더하고 있으므로, 연결 어댑터에서는 보호막 소비 이벤트를 유지하고 저항을 적용한 뒤 `SetHealth`로 실제 피해를 차감합니다. 원본의 디버그 피해/회복 함수 동작은 변경하지 않았습니다.
- `Stage_Test`(1-1)에 별도 `Stage UI Test Enemies` 루트로 기존 적 프리팹 4개를 배치하고 이 구역의 전투를 켰습니다. 마지막 적을 처치하면 해당 전투가 완료되고 길 안내로 돌아갑니다. 다른 구역의 전투 설정은 유지합니다.
- 선택적 `StageUIPreviewControls`는 리듬 입력 연결이 없는 테스트에서 A 일반 공격, D 누르기/놓기 차지 공격, K 현재 구역의 가장 가까운 적 처치를 제공합니다. 실제 리듬 입력 브리지가 있으면 A/D 테스트 입력은 사용하지 않습니다. 나중에 이 컴포넌트를 제거하면 테스트 입력만 사라집니다.
- 맵의 RoomLabel, 회색 Background와 강화 디버그 표시는 Core UI가 실행되는 동안만 숨기고, UI 연결 해제 시 복원합니다. 테스트 버튼 캔버스는 Core에 넣지 않았습니다.
- 지형과 디버그 표시 준비는 씬 로드 시 한 번 수행합니다. 새 Enemy 대상은 0.5초마다 Unity의 태그 검색으로 등록합니다. 남은 적 수와 화면 밖 표시는 별도 적 목록 없이 미니맵과 동일한 등록 목록·생존/구역 필터를 사용하므로, 이미 등록된 적의 비활성화·재활성화는 다음 프레임에 반영됩니다. 기존 피해 연결과 체력·방향 갱신은 유지합니다. 미니맵 지형 좌표는 프레임당 한 번 계산해 배율과 표시 양쪽에서 재사용합니다.
- `Dystopian > World UI > Connect Stage HUD`는 기존 WorldUI 인스턴스를 사용해 Core 연결을 구성합니다. 반복 실행 시 적이나 UI를 중복 생성하지 않습니다. `StageWorldUIChecks.StartChecks()`는 Play 중 실제 씬 연결을 검사하고 Captures/WorldUI에 결과와 화면을 남깁니다.

- `Dystopian > World UI > Build Prefab and Test Scene`: 기본 프리팹/테스트 씬 재생성. 프리팹을 꾸민 뒤에는 재생성이 해당 UI 자산을 덮어쓰므로 실행하지 마세요.
- `WorldUIValidation.ValidatePrefab()`: 프리팹 참조 검사.
- `Dystopian > World UI > Build Live Minimap Test`: 현재 WorldUI_Test 씬에 실제 바닥/플랫폼, 플레이어, 적 프리팹 4개와 미니맵을 연결합니다. 기존 UI 및 원본 적 스크립트를 유지합니다.
- `Dystopian > World UI > Verify Live Minimap`: Play 모드에서 이동·사망·비활성화·리스폰과 일시정지를 검사하고, `Captures/WorldUI/live-minimap-verification.txt`와 실행 화면을 저장합니다.
- 미니맵 테스트 씬 조작: 좌우 방향키 이동, 위 방향키 점프, J 공격, K 가까운 적 처치, R 적 재생성.
- 테스트 씬 Play 상태에서 `WorldUIValidation.StartChecks()`: 카운트다운, 취소, 시간 배속 복구, 영화 잠금, 가사, 맵 알림, 팝업 콜백, 게임 오버 전환 검증. `Result`와 Console의 `[WorldUI Checks]`에 결과가 표시됩니다.
