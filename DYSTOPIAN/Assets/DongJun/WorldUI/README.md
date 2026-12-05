# World UI

미로 보드의 동작 설계와 Figma 최신 화면의 배치를 독립 컴포넌트로 구현했습니다. 기존 게임 스크립트는 수정하지 않습니다.

배치 기준은 Figma의 `게임 입장 전 / 로비`, `인게임` 섹션입니다. `Legacy` 섹션은 사용하지 않았습니다. 3308px 너비의 설계 프레임 중 왼쪽 1920×1080 게임 화면만 구현하고, 오른쪽 주석 및 애니메이션 설명은 UI에 포함하지 않습니다. 참고용 게임 배경/캐릭터/아이콘 이미지는 요청에 따라 교체 가능한 단색 Image로 유지합니다.

## 시작

- `Prefabs/WorldUI.prefab`: Core 같은 공통 씬에 한 개 배치할 UI입니다. 자동 전역 생성은 하지 않습니다.
- `Scenes/WorldUI_Test.unity`: 별도 기능 확인 씬입니다. ESC 또는 오른쪽 위 버튼으로 일시정지합니다.
- 테스트 씬 하단 버튼으로 영화 연출, 맵 알림, 팝업, 게임 오버, 결과, 초기화, 로비/인게임 전환을 확인할 수 있습니다. 이 조작부는 프리팹에 포함되지 않습니다.
- 기존 Core/맵 씬에는 아직 프리팹을 배치하지 않았습니다.

## 확정 동작

- 로비에서는 OFF(게임 종료), 인게임에서는 OUT(로비 복귀)을 표시합니다. `SetLobby(bool)`로 변경합니다.
- 로비는 카운트다운 없이 즉시 재개합니다. 펼쳐진 메뉴와 상단 허브는 역방향 애니메이션으로 닫힙니다.
- 인게임 재개 시 `3 → 2 → 1 → 0`을 현재 BPM의 한 박씩 표시한 뒤 원래 `Time.timeScale`로 복원합니다. Figma의 GO 표기보다 사용자가 확정한 숫자 0과 네 박 동작을 우선합니다.
- 카운트다운 중 ESC 또는 일시정지 버튼을 누르면 취소하고 일시정지 메뉴로 돌아갑니다. 다음 재개는 다시 3부터입니다.
- 일시정지 허브는 상단 중앙에서 내려오고, 설정/재개/종료(또는 나가기) 버튼이 허브에서 펼쳐집니다. 카운트다운은 허브 안에 표시합니다.
- 미니맵과 맵 이름은 왼쪽 위에 배치했습니다. 하단 HUD는 왼쪽 원형 체력 바(로비에서는 골드)와 오른쪽 원형 인디케이터만 남깁니다. 리듬 막대, 판정선, 중앙 콤보, 검 게이지는 생성하지 않습니다. 체력/인디케이터의 실제 데이터 연결은 후속 작업입니다.
- `ScreenUI.Out(duration)`은 화면 밖, `In(duration)`은 화면 안으로 이동합니다.
- `MovieStart(duration, distance)`와 `MovieEnd(duration, distance)`는 초 단위 시간과 Canvas 좌표의 이동량을 받습니다. 매니저의 인자 없는 오버로드는 Inspector 기본값을 사용합니다.
- 영화 진입부터 퇴장 완료까지 ESC 및 일시정지 버튼을 잠급니다. 영화 진입은 게임 시간이나 BGM을 자동으로 멈추지 않습니다. 연출의 게임 진행 제어는 호출자가 담당합니다.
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
- `ScreenUI.onMiniMapTick` / `onIndicatorTick`: 후속 MiniMap/Indicator의 `Tick()`을 연결합니다. 현재 두 영역은 이미지 자리표시자입니다.
- `PauseUI.onEnterSyncAdjust` / `onSyncOffsetChanged`: 싱크 조정 UI 진입 및 오프셋 변경입니다. 오프셋 이벤트 단위는 초이며 실제 판정 적용/저장은 외부 시스템에서 합니다.
- `GameOver()`는 검은 가림막을 위아래에서 닫습니다. 완전히 덮이면 `onGameOverCovered`가 발생합니다. 실제 로비 이동/텔레포트는 이 이벤트에 연결합니다.
- `onGameOverStarted`에는 플레이어 조작 잠금, `onGameOverControlAvailable`에는 로비 조작 허용을 연결할 수 있습니다. UI 외의 플레이어/전투 로직은 이 패키지가 직접 변경하지 않습니다.
- `autoRevealGameOver = true`는 독립 실행용 기본값입니다. 실제 비동기 로비 복귀를 연결할 때는 false로 바꾸고, 복귀 완료 시 `RevealGameOver()`를 호출합니다. 테스트 씬은 화면이 덮인 후 바로 로비 결과 표시를 시연합니다.
- `ShowResult(GameOverResult)`로 도달 스테이지, 진행률(0~100), 최고 콤보, 총 피해량, NPC 대사를 전달합니다. `ShowResult(string)`는 추가 설명 문구를 위한 호환 오버로드입니다.
- 결과는 가림막 뒤에 미리 배치됩니다. 가운데부터 화면이 열리면서 `GAME`과 `OVER`가 좌우에 나타나고, 결과 네 항목과 NPC 대사를 보여줍니다. 대사 시작 후 `dialogueLeadSeconds`가 지나기 전에는 입력으로 건너뛸 수 없습니다.
- 대사 선행 시간이 지나면 `onGameOverControlAvailable`이 발생하고 입력을 받습니다. 이후 아무 키를 누르면 결과/대사가 페이드아웃되고 가림막이 위아래로 완전히 나갑니다. 완료 시 `onGameOverDismissed`가 발생하며 로비 UI로 돌아옵니다.
- 싱크 조정은 기존 오프셋 UI/이벤트를 유지합니다. Figma의 빈 게임 설정/키 설정 창은 색 구분 패널과 진입 이벤트까지 구현하며, 실제 설정 시스템은 후속 연결 대상입니다.
- `PopUp(PopUpKind, message, agree, cancel, onAgree, onCancel)`: Notice/Confirm/Warning 기본 팝업입니다. 콜백은 한 번만 실행됩니다.

`WorldUILegacyPauseGuard`는 이 프리팹이 존재하는 동안 기존 `PauseMenuController`의 입력과 캔버스를 런타임에만 비활성화하고, 제거될 때 이전 상태로 되돌립니다. 기존 소스와 프리팹은 변경하지 않습니다.

## 제작 및 검증 도구

- `Dystopian > World UI > Build Prefab and Test Scene`: 기본 프리팹/테스트 씬 재생성. 프리팹을 꾸민 뒤에는 재생성이 해당 UI 자산을 덮어쓰므로 실행하지 마세요.
- `WorldUIValidation.ValidatePrefab()`: 프리팹 참조 검사.
- 테스트 씬 Play 상태에서 `WorldUIValidation.StartChecks()`: 카운트다운, 취소, 시간 배속 복구, 영화 잠금, 가사, 맵 알림, 팝업 콜백, 게임 오버 전환 검증. `Result`와 Console의 `[WorldUI Checks]`에 결과가 표시됩니다.
