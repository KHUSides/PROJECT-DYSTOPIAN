# Additive 맵과 게임플로우 사용법

`Assets/DongJun/Scenes/AddtiveScenes/Core.unity`를 열고 Play합니다. Core는 유지하고 현재·이전·다음 구역과 Additional Neighbors만 Additive로 유지합니다.

## Core 배치

```text
Core
├─ MapLoader
│  └─ AdditiveMapFlow
├─ CameraManager
│  ├─ SideViewCameraFollow
│  └─ LevelMovementPlane
├─ Main Camera
│  └─ Camera / AudioListener / URP 설정
└─ Player
   └─ 기존 PlayerCameraShake와 플레이·전투·VFX 컴포넌트
```

MapLoader의 Player, Movement Plane, Camera Controller를 각각 연결합니다. CameraManager의 Controlled Camera는 Main Camera, Target과 이동 평면의 Actor는 Player입니다. 카메라 제어는 CameraManager의 Transform 대신 실제 Controlled Camera를 갱신합니다.

## 블록처럼 순서대로 연결하기

큰 게임플로우는 `IEnumerator`로 만들고, 완료를 기다릴 행동에 `yield return`을 붙입니다.

```csharp
yield return maps.WaitUntilReady();
yield return maps.TeleportTo(sceneIndex, worldPosition);
yield return cameraController.MoveTo(introView, 1.2f, 6f);
yield return new WaitForSecondsRealtime(0.5f);
cameraController.ResumeFollow();
yield return maps.WaitForBossClear(1);
```

`yield return`이 있으면 해당 행동이나 조건이 끝난 뒤 다음 줄로 갑니다. Wait 계열은 IEnumerator이므로 yield return으로 실행해야 합니다. `TeleportTo`, `MoveTo`, `FixAt`은 호출 즉시 시작하므로 yield를 생략하면 다음 줄도 바로 실행합니다. 일반 void 함수에서 시작하려면 `StartCoroutine(MainFlow())`를 사용합니다. `IEnumerator Start()`는 Unity가 자동으로 실행합니다.

## AdditiveMapFlow: 게임플로우에서 호출할 함수

| 호출 | 반환 | 의미 |
| --- | --- | --- |
| `WaitUntilReady()` | IEnumerator | 최초 맵 로딩과 이동·카메라 초기화 완료 대기 |
| `TeleportTo(int index, Vector3 worldPosition)` | Coroutine | 구역과 인접 씬 준비 후 플레이어 이동. 다른 로딩·이동 중이면 기다렸다 진행 |
| `WaitForSection(int index)` | IEnumerator | 해당 구역이 현재 구역이고 스트리밍·이동도 끝날 때까지 대기 |
| `WaitForBossClear(int stage)` | IEnumerator | 해당 보스 클리어 상태가 기록될 때까지 대기 |
| `ClearBoss(int stage)` | void | 보스 클리어 기록 및 조건부 장벽 갱신. 중복 호출 가능 |
| `HasClearedBoss(int stage)` | bool | 클리어 여부 확인 |

씬 index는 0부터, 보스 stage는 1부터입니다. **보스 1 방의 씬 index는 6이고, 보스 클리어 번호는 1입니다.** 이동 위치는 월드 좌표입니다.

`WaitForSection`은 현재 구역을 기다리므로 그 구역에 도착하기 전에 흐름에 배치합니다. `WaitForBossClear`는 기록된 상태를 확인하므로 이미 클리어했다면 바로 진행합니다. 보스를 생성하거나 전투를 시작하는 함수는 아닙니다.

`Player`, `MovementPlane`, `CurrentIndex`, `IsReady`, `IsBusy`는 조회용입니다. 순차 진행에서는 IsBusy를 직접 반복 검사하는 대신 반환된 이동 코루틴을 기다리는 것이 명확합니다. 여러 이동을 정확한 순서로 처리하려면 각 호출에 yield를 붙입니다.

잘못된 씬 index와 0 이하의 보스 번호는 예외로 알립니다. 초기 설정이 잘못되면 Console에 원인을 출력하고 준비 대기에서도 실패를 알립니다.

## SideViewCameraFollow: 카메라 행동 블록

| 호출 | 반환 | 의미 |
| --- | --- | --- |
| `StopFollow()` | void | 현재 위치·회전·배율에 정지 |
| `FixAt(Transform view, float size = -1, bool instant = false)` | Coroutine | 기본 0.6초 이동 후 고정. instant=true는 즉시 배치 |
| `MoveTo(Transform view, float duration = 0.8f, float size = -1, bool resumeAfter = false)` | Coroutine | 지정 시간 동안 위치·회전·줌 연출 |
| `ResumeFollow(bool snap = false)` | void | 현재 구역의 자동 카메라 규칙으로 복귀. true면 즉시 배치 |
| `SnapToTarget()` | void | 현재 제어 규칙에 맞는 시점으로 즉시 배치 |
| `SetTarget(Transform value)` | void | 자동 추적 대상 변경 |
| `SetZoom(float size, bool instant = false)` | void | 배율 목표 설정. 일반 호출은 서서히 반영 |
| `ResetZoom()` | void | 구역 크기에 맞춘 배율로 복귀 |
| `SetSmoothing(float seconds)` | void | 일반 자동 추적의 위치·배율 감쇠 시간 |
| `SetRotationSpeed(float degreesPerSecond)` | void | 일반 자동 방향 전환의 회전 속도 |
| `SetShakeOffset(Vector3 value)` | void | 카메라 로컬 축의 흔들림 오프셋. 자동 복귀하지 않으므로 종료 시 Vector3.zero 설정 |

`FixAt`과 `MoveTo`에는 Vector3 위치와 Quaternion 회전을 받는 오버로드도 있습니다. view는 카메라 위치·회전을 배치한 Empty Transform이며, 호출 시점의 값을 복사합니다. 구역이 언로드돼도 유지할 연출 마커는 Core에 둡니다.

- size는 직교 카메라의 화면 절반 높이입니다. 작으면 줌인, 크면 줌아웃합니다. -1이면 현재 배율을 유지합니다.
- MoveTo와 FixAt은 자동 추적을 중단하고 수동 연출을 시작합니다. 기본값은 도착 후 고정입니다.
- `resumeAfter: true`는 MoveTo 도착 후 자동 규칙으로 복귀합니다. 잠시 고정해 둘 때는 기본값을 사용하고 나중에 ResumeFollow를 호출합니다.
- ResumeFollow는 구역 규칙을 복구합니다. 고정 보스방에서는 다시 보스방의 고정 화면이 됩니다.
- 수동 시점은 구역 변경과 TeleportTo에도 유지됩니다. 이동 후 자동 화면으로 돌아오려면 ResumeFollow를 호출합니다.
- 수동 연출은 unscaled time을 사용하므로 Time.timeScale이 0이어도 진행합니다. 대기에도 WaitForSecondsRealtime을 쓰면 정지 중 동작합니다.
- 새 MoveTo/FixAt 또는 StopFollow/ResumeFollow는 이전 이동을 취소합니다. 취소된 이동을 기다리던 코루틴도 종료돼 다음 단계로 진행할 수 있습니다. 이때 이전 연출을 기다리던 GameFlow도 다음 줄로 진행합니다. 전체 시퀀스의 취소 정책은 GameFlow에서 별도로 관리합니다. GameObject 자체를 비활성화하는 대신 이 API로 연출을 전환합니다.
- 자동 추적 SetZoom은 구역 경계보다 넓어지는 줌아웃을 제한합니다. 자유로운 줌아웃 연출은 MoveTo/FixAt의 size로 지정합니다.

`SetBounds(CameraBounds2D)`는 기존 단일 씬 경계 설정용입니다. Additive 구역에서는 구역의 CameraFrame이 우선합니다.

`ControlledCamera`로 실제 카메라를 읽을 수 있습니다. `HasManualOverride`, `IsFollowing`, `IsTransitioning`, `TurnProgress`, `TurnStrength`는 상태 조회용입니다. 다른 스크립트에서 실제 카메라 Transform을 계속 변경하면 컨트롤러의 LateUpdate가 덮어쓸 수 있으므로 연출은 위 함수로 요청합니다.

## 전체 흐름 스크립트 예제

나중에 만드는 GameFlow에 아래와 같이 연결합니다. introView와 exitView에는 Core의 카메라 시점 마커를 연결합니다.

```csharp
using System.Collections;
using UnityEngine;

public class GameFlow : MonoBehaviour
{
    [SerializeField] private AdditiveMapFlow maps;
    [SerializeField] private SideViewCameraFollow cameraController;
    [SerializeField] private Transform introView;
    [SerializeField] private Transform exitView;

    private IEnumerator Start()
    {
        yield return maps.WaitUntilReady();
        yield return Stage1BossIntro();
        yield return maps.WaitForBossClear(1);
        yield return cameraController.FixAt(exitView, 5f);
        yield return new WaitForSecondsRealtime(0.5f);
        cameraController.ResumeFollow();
    }

    private IEnumerator Stage1BossIntro()
    {
        yield return maps.WaitForSection(6);
        bool wasEnabled = maps.Player.enabled;
        maps.Player.enabled = false;
        try
        {
            yield return cameraController.MoveTo(introView, 1.2f, 6f);
            yield return new WaitForSecondsRealtime(0.5f);
        }
        finally
        {
            cameraController.ResumeFollow();
            maps.Player.enabled = wasEnabled;
        }
    }

    public void OnBoss1Defeated()
    {
        maps.ClearBoss(1);
    }
}
```

실제 보스의 사망 이벤트에서 OnBoss1Defeated를 호출하면 대기 중인 흐름이 이어집니다. 현재 테스트 보스는 E 상호작용에서 ClearBoss를 호출합니다.

직접 구역 이동을 담당하는 단계는 다음처럼 연결합니다.

```csharp
yield return maps.TeleportTo(6, new Vector3(146f, 0.08f, 0f));
cameraController.ResumeFollow();
```

현재 TestMapInteraction에도 문 이동과 보스 4 복귀 등의 테스트 흐름이 있습니다. 실제 GameFlow로 해당 이동을 옮길 때는 해당 테스트 상호작용을 비활성화하거나 Destination 설정을 제거해서 같은 이동이 두 번 실행되지 않게 합니다.

## 자동 처리 스크립트와 내부 함수

| 스크립트 | 자동 처리 | GameFlow에서의 사용 |
| --- | --- | --- |
| AdditiveMapSection | 콜라이더 진입·이탈, 이동 평면과 구역 카메라 활성화, 장벽 갱신 | 보통 직접 호출하지 않고 구역 데이터를 설정 |
| LevelMovementPlane | Prepare(), Displacement(), Project()로 플레이어 방향·이동량·경로 보정 | PlayerController가 호출. GameFlow가 반복 호출할 필요 없음 |
| LevelCameraZone | 범위에 들어가면 고정하고 나가면 자동 규칙 복귀 | 강제 연출에는 FixAt/MoveTo 사용 |
| LevelCameraTurn | 플레이어 통과율로 회전·줌·높이 계산 | 경로와 연출 수치를 Inspector에서 설정 |
| TestMapInteraction | E/자동 문·보스·입구 테스트 | TryInteract()는 플레이어가 범위 안이고 조건을 만족해야 true 반환 |
| TestOneWayPlatform | 아래에서 통과하고 위에서 착지하는 발판 | 직접 호출할 공개 행동 없음 |

AdditiveMapFlow.EnterSection/ReleaseSection, AdditiveMapSection.Activate/SetNeighborsReady, 카메라의 SetSectionView/EnterZone/ExitZone은 구역 시스템의 연결용입니다. EnterSection은 플레이어를 이동시키지 않습니다. 실제 이동에는 TeleportTo를 사용합니다.

## 카메라 구역 설정

- CameraFrame은 화면 경계용 비활성 BoxCollider입니다. 일반 가로 구간은 바닥·천장 높이, 세로 구간은 양쪽 벽 너비에 맞춰 화면을 채웁니다.
- 같은 스테이지의 서브 구역은 같은 Camera Group을 사용합니다. 스테이지 끝에서 멈췄다가 다음 그룹에 실제로 진입하면 입구 화면을 거쳐 자동 추적합니다.
- 보스 1·2·3·5·6·7은 고정 화면, 보스 4는 세로 스크롤입니다.
- LevelCameraTurn은 Route Points의 통과 거리로 진행합니다. 멈추면 유지하고 후진하면 거꾸로 진행합니다. 기본 줌아웃 1.3배와 최대 15도 내려보기를 사용하며, 3스테이지 원형 구간은 1.6배입니다.
- Fade Fraction은 진입·이탈에 쓰는 경로 비율입니다. 수평 회전은 Start/End Yaw 또는 Follow Path Heading을 사용합니다.
- 이 회전은 통과 거리 기반이므로 SetRotationSpeed/SetSmoothing/MoveTo duration과 별개입니다. 연출 거리를 늘리면 같은 이동 속도에서 천천히 진행합니다.
- 회전 중 실제로 플레이어를 가리는 앞쪽 오브젝트만 일시적으로 숨기고 복구합니다. 충돌은 유지합니다. 원형 바닥·천장의 연속 표시 메시는 Meshes 폴더에 있습니다.

## 씬 인덱스와 현재 테스트 흐름

| 인덱스 | 구역 |
| --- | --- |
| 0 | 로비 |
| 1~5 / 6 | 스테이지 1 / 보스 1 |
| 7~11 / 12 | 스테이지 2 / 보스 2 |
| 13~17 / 18 / 19 | 스테이지 3 / 보스 3 / 분기점 2 |
| 20~24 / 25 | 스테이지 4 / 보스 4 |
| 26~30 / 31 | 스테이지 5 / 보스 5 |
| 32~36 / 37 | 스테이지 6 / 보스 6 |
| 38 / 39 | 최종 연결 통로 / 보스 7 |
| 40 | 분기점 1 |

로비 → 1 → 보스 1 → 분기점 1 → 2 → 보스 2 별도 방 → 3 → 보스 3 → 분기점 2 → 4 → 보스 4 클리어 후 보스 1 방 복귀 → 다른 입구로 5 → 보스 5 클리어 후 되돌아와 6 → 보스 6 → 최종 연결 통로 → 보스 7 순서입니다.

좌우 방향키로 통로를 따라 이동하고 위 방향키로 점프합니다. E는 테스트 문·보스·입구 상호작용입니다. 보스 클리어 상태는 현재 Core의 플레이 동안 유지됩니다.

## 리팩토링과 검증

`TeleportTo`와 `FixAt`은 이제 Coroutine을 반환합니다. 기존처럼 반환값을 무시해도 호출할 수 있고, yield return을 붙이면 완료를 기다립니다. 내부용 `LevelMovementPlane.Prepare(float)`는 `Prepare()`로, `AdditiveMapSection.Activate(PlayerController)`는 `Activate()`로 정리했습니다.

씬 생성·경로 동기화 도구와 namespace는 추가하지 않았습니다. 스크립트 파일 구성과 현재 오브젝트 배치는 유지합니다. 미사용 구역 크기 필드와 미사용 인자, 중복 검색을 정리했고, 카메라와 경로 계산을 역할별 메서드로 풀어 썼습니다. 기존 PlayerCameraShake와 다른 테스트 씬의 카메라 경계 옵션은 유지했습니다.

검증 결과와 실행 기록은 `Library/AdditiveMapFlowChecks/`에, 이번 수정 전 백업은 `Library/AdditiveMapFlowBackups/FlowBlocks_20261125_133849/`에 있습니다.



최종 검증: 실제 IEnumerator 순차 연결, 연속 이동 대기, 구역·보스 조건 대기, 일시정지 중 연출, 취소된 카메라 연출의 대기 해제, 41개 맵 로딩·착지와 프레이밍, 48개 회전 위치, 고정 카메라 16개 항목, 물리 연결 9곳, 문·보스 분기 12개, 기존 플레이어 흔들림 이벤트를 통과했습니다. Unity 오류 로그 0개를 확인했습니다.

## 함수 소속과 파라미터 참조

GameFlow에서 maps 필드에는 MapLoader의 AdditiveMapFlow를, cameraController 필드에는 CameraManager의 SideViewCameraFollow를 연결합니다. introView/exitView는 Core에 둔 카메라 시점용 Empty Transform입니다.

### AdditiveMapFlow — MapLoader

| 함수 | 역할·반환 | 파라미터 |
| --- | --- | --- |
| WaitUntilReady() | 초기 로딩 완료 대기. IEnumerator | 없음 |
| TeleportTo(index, worldPosition) | 씬 준비와 이동을 실행. Coroutine | index: MapLoader의 Scenes 배열 번호. worldPosition: 도착할 월드 좌표 Vector3 |
| WaitForSection(index) | 현재 구역과 로딩 완료 대기. IEnumerator | index: Scenes 배열 번호 |
| WaitForBossClear(stage) | 보스 클리어 기록 대기. IEnumerator | stage: 1부터 시작하는 보스 구분 번호 |
| ClearBoss(stage) | 클리어 상태 기록과 장벽 갱신. void | stage: 클리어한 보스 번호 |
| HasClearedBoss(stage) | 기록 여부 조회. bool | stage: 확인할 보스 번호 |

index는 Unity Build Settings의 번호가 아닙니다. 현재 보스 1 방은 index=6이고 보스 1 클리어 키는 stage=1입니다. WaitForSection은 과거 방문 기록이 아니라 현재 구역을 확인합니다. ClearBoss는 보스를 직접 처치하지 않고 상태만 기록합니다.

### SideViewCameraFollow — CameraManager

| 함수 | 역할 | 파라미터 |
| --- | --- | --- |
| StopFollow() | 현재 시점에 자동 추적 정지 | 없음 |
| FixAt(view, size=-1, instant=false) | 기본 0.6초 이동 후 고정. Coroutine | view: 목표 카메라 위치·회전. size: 화면 절반 높이. instant: 즉시 배치 여부 |
| MoveTo(view, duration=0.8, size=-1, resumeAfter=false) | 이동·회전·줌 연출. Coroutine | view: 목표 시점. duration: 소요 초. size: 화면 절반 높이. resumeAfter: 도착 후 자동 구역 규칙 복귀 여부 |
| ResumeFollow(snap=false) | 자동 구역 규칙으로 복귀 | snap=false: 부드럽게, true: 즉시 배치 |
| SnapToTarget() | 현재 제어 규칙에 따라 즉시 배치 | 없음. 수동 고정 중이면 수동 시점 유지 |
| SetTarget(value) | 추적 대상 교체 | value: 새 대상의 Transform |
| SetZoom(size, instant=false) | 줌 목표 설정 | size: 직교 화면 절반 높이. instant: 즉시 배율 적용 여부 |
| ResetZoom() | 구역 배율 복귀 | 없음 |
| SetSmoothing(seconds) | 일반 추적의 위치·배율 감쇠 설정 | seconds: 감쇠 기준 초. 정확한 완료 시간은 아님. 최소 0.01 |
| SetRotationSpeed(degreesPerSecond) | 일반 자동 방향 전환 속도 | degreesPerSecond: 초당 회전 각도. 최소 1. 통과율 회전에는 적용하지 않음 |
| SetShakeOffset(value) | 흔들림 위치 오프셋 | value: 카메라 로컬 축 기준 Vector3. 종료 시 Vector3.zero로 복구 |
| SetBounds(bounds) | 기존 단일 씬의 범위 설정 | bounds: CameraBounds2D 컴포넌트. Additive CameraFrame이 있으면 그 프레임 우선 |

FixAt/MoveTo에는 view 대신 position(Vector3 월드 위치), rotation(Quaternion 월드 회전)을 받는 오버로드가 있습니다. size는 배수가 아니라 직교 화면 절반 높이입니다. MoveTo/FixAt의 size가 0 이하이면 현재 배율을 유지합니다. SetZoom은 최소 0.1로 제한합니다. duration이 0 이하이거나 instant=true이면 즉시 처리합니다.

view는 호출할 때 위치·회전을 복사하므로 이후 마커를 움직여도 이미 시작한 연출의 도착점은 바뀌지 않습니다. Quaternion.Euler(15, 90, 0)은 도 단위 각도로 Quaternion을 만드는 Unity 함수입니다.

### 구역 시스템의 자동 연결 함수

| 소속 함수 | 호출 연결·역할 | 파라미터 |
| --- | --- | --- |
| AdditiveMapFlow.EnterSection(index, entered=null) | AdditiveMapSection이 진입 알림. 현재 구역·스트리밍 변경 | index: 구역 번호. entered: 진입한 AdditiveMapSection. 플레이어 위치는 이동하지 않음 |
| AdditiveMapFlow.ReleaseSection(section) | AdditiveMapSection이 이탈 알림 | section: 떠난 구역 컴포넌트 |
| AdditiveMapSection.Activate() | AdditiveMapFlow가 호출. 이동 경로와 카메라 구역 전달 | 없음 |
| AdditiveMapSection.SetNeighborsReady(previousReady, nextReady) | AdditiveMapFlow가 장벽 상태 갱신 | 두 bool은 이전·다음 씬의 로딩 완료 여부. 보스 조건도 함께 확인 |
| SideViewCameraFollow.SetSectionView(value) | AdditiveMapSection이 구역 설정 전달 | value: 현재 AdditiveMapSection |
| SideViewCameraFollow.EnterZone(zone) / ExitZone(zone) | LevelCameraZone이 고정 구역 진입·이탈 알림 | zone: 해당 LevelCameraZone. 영역 밖에서 강제 고정하려면 FixAt 사용 |
| LevelMovementPlane.SetTarget(target) | AdditiveMapFlow가 이동 대상 연결 | target: 이동 계산 대상인 플레이어 Transform |
| LevelMovementPlane.SetSection(movementPlane, path) | AdditiveMapSection이 이동 경로 전달 | movementPlane: 이동 기준 Transform. path: 순서대로 연결한 경로 Transform 배열. 점이 2개 미만이면 평면 사용 |
| LevelMovementPlane.Prepare() | PlayerController가 통로 방향으로 루트 회전 | 없음 |
| LevelMovementPlane.Displacement(horizontal, vertical) | PlayerController가 이번 프레임의 월드 이동량 계산 | horizontal: 통로를 따라 이동할 거리. vertical: 월드 Y 이동 거리. 속도·입력축 값이 아님 |
| LevelMovementPlane.Project(position, depth=0) | PlayerController/VFX가 경로에 위치 보정 | position: 월드 좌표. depth: 플레이어 정면 축으로 띄울 거리. 보정한 Vector3 반환 |
| LevelCameraZone.Contains(player) | 카메라가 영역 겹침 여부 확인 | player: CharacterController가 붙은 플레이어 Transform. bool 반환 |
| LevelCameraTurn.Sample(position, out rotation, out zoom, out progress, out strength) | SideViewCameraFollow가 통과율 연출 계산 | position: 플레이어 월드 좌표. 나머지는 계산해 돌려주는 출력값 |
| TestMapInteraction.TryInteract() | 자체 Update/E 입력 또는 테스트 호출. 상호작용 수락 여부 bool | 없음. 범위·보스 조건·로딩 상태 검사. true여도 씬 이동 완료를 뜻하지는 않음 |
| TestOneWayPlatform | Unity 물리 갱신에서 자동 처리 | 직접 호출할 공개 행동 함수 없음 |

LevelCameraTurn.Sample의 출력은 rotation=카메라 회전 Quaternion, zoom=줌아웃 배수, progress=경로 통과율 0~1, strength=연출 강도 0~1입니다. bool 반환은 해당 위치에 연출을 적용할 수 있는지 뜻합니다. Sample 자체는 카메라를 움직이지 않습니다.

### 예제 GameFlow 안의 함수

앞의 Start, Stage1BossIntro, OnBoss1Defeated는 문서 예제의 GameFlow에 직접 작성하는 함수입니다. 현재 맵 스크립트 안에 들어 있는 함수가 아닙니다.

| 함수 | 호출 연결 | 파라미터·역할 |
| --- | --- | --- |
| IEnumerator Start() | Unity가 자동 호출 | 없음. 전체 순차 흐름 시작 |
| Stage1BossIntro() 또는 BossIntro() | Start에서 yield return으로 호출 | 없음. 도착 대기·카메라 연출을 묶은 사용자 행동 블록 |
| OnBoss1Defeated() | 실제 보스 사망 이벤트에서 연결 | 없음. maps.ClearBoss(1)을 호출하는 사용자 콜백 |
| new WaitForSecondsRealtime(seconds) | Unity 제공 대기 객체를 yield return | seconds: 실제 시간 초. Time.timeScale의 영향을 받지 않음 |

1.2f와 6f에서 f는 float 숫자 표기입니다. MoveTo의 두 번째 인자 1.2f는 소요 시간, 세 번째 인자 6f는 화면 절반 높이입니다. 서로 다른 의미이므로 이름 붙인 인자로 호출해도 됩니다.

```csharp
yield return cameraController.MoveTo(
    view: introView,
    duration: 1.2f,
    size: 6f,
    resumeAfter: false);
```

## 서브스테이지 전조와 전투 구역

스테이지 1~6의 기존 서브스테이지 30개에 적용합니다. 로비·보스방·분기점·스테이지 7 진입로는 제외합니다. 새 씬은 만들지 않았습니다.

현재 테스트 설정은 **3스테이지 서브스테이지 5개만 Battle Enabled를 켠 상태**입니다. 1스테이지를 포함한 나머지 25개는 전조·전투가 꺼져 있으며 인스펙터에서 다시 켤 수 있습니다. 안쪽 입구는 카운트다운이 끝나 열린 뒤, 실제 전투가 시작되어도 다시 닫히지 않습니다. 바깥 입구·출구는 전투 종료까지 닫힌 상태를 유지합니다.

구조는 **바깥 입구 → 전조 구간 → 안쪽 입구(SubstageEntrance) → 전투 공간 → 바깥 출구**입니다. 기존 공간의 입구 쪽 일부를 전조 구간으로 사용합니다. BattleArea/PreparationArea 아래의 SubstageEntrance 위치로 전조 구간 길이를 조정할 수 있습니다.

1. 평소에는 바깥 입구를 통과할 수 있고 안쪽 입구는 닫혀 있습니다.
2. 몸 전체가 바깥 입구를 통과하면 바깥 입구·출구를 닫고 플레이어 조작을 잠급니다. 이때부터 스테이지 카메라 범위를 적용해 전조 이전 구간이 보이지 않는 구도로 이동합니다. 콘솔에 3, 2, 1을 표시합니다. 중력과 충돌 처리는 유지합니다.
3. 카운트다운이 끝나면 안쪽 입구와 플레이어 조작을 해제합니다. 바깥 입구·출구는 계속 닫혀 있습니다.
4. 플레이어 몸 전체가 안쪽 입구를 지나면 전투 시작 이벤트를 호출합니다. 카메라 범위는 전조 때 적용한 상태를 유지하고, 안쪽 문도 열린 상태를 유지합니다.
5. CompleteBattle을 호출하면 클리어를 기록하고 모든 전투용 문·조작 잠금·카메라 제한을 해제합니다. 준비 중에도 완료할 수 있습니다.

**SubstageBattle → Countdown Seconds**에서 시간을 조정합니다. 기본값은 3초이며 0이면 즉시 안쪽 입구가 열립니다. 입력 잠금은 PlayerController의 소유자별 잠금을 사용하므로 다른 연출이 걸어둔 잠금을 해제하지 않습니다.

**SubstageBattleToggle → Battle Enabled**는 임시 테스트 옵션입니다. 끄면 전조와 전투를 함께 건너뛰고, 실행 중 끄면 클리어 기록 없이 잠금을 정리합니다. 이 컴포넌트를 제거하면 영구 SubstageBattle은 활성 상태로 남습니다. Game 뷰에 포커스를 두고 **T키**를 누르면 카운트다운·입장 대기·전투 중 어느 상태에서든 현재 전투 전체를 완료합니다. 단축키는 임시 옵션 컴포넌트에만 있습니다.

BattleEntrance/BattleExit/SubstageEntrance는 씬 로딩용 PreviousGate/NextGate와 별개입니다. 전투가 끝나도 로딩·보스 조건 때문에 닫힌 기존 게이트는 유지됩니다. 클리어 기록은 Core의 AdditiveMapFlow에 남아 씬 재로딩 후에도 유지되지만, 플레이 종료 시 초기화됩니다.

### 카메라 위치 제한

기존 구역과 LevelCameraTurn이 회전·줌·높이를 먼저 계산하고, 전투 제한은 위치만 보정합니다. 화면을 방에 맞추기 위한 자동 줌인이나 회전각 덮어쓰기는 하지 않습니다. 좁은 방에서 화면이 범위보다 크면 중심을 정렬하므로 문 바깥이 일부 보일 수 있습니다.

평면 구간은 카메라 방향으로 투영한 BattleCameraFrame의 범위를 사용합니다. 회전 중 카메라가 방 평면과 나란해져도 각도를 강제로 되돌리지 않습니다. 회전 연출의 높이와 내려보기 각도를 유지합니다. 3스테이지 원형 경로는 경로의 출입구 평면을 기준으로 XZ 시선 중심을 보정합니다. 문 사이에 화면 전체가 들어가지 못하는 경우에도 줌은 유지합니다. 회전 연출 자체는 경로 진행량을 따라가며, 전투 시작·해제 시 위치 보정만 부드럽게 전환합니다.

3스테이지의 원형 경로에서는 출입구 경계에 도달하면 그 지점의 카메라 회전각을 유지합니다. 플레이어가 경계 쪽으로 더 움직여도 제자리에서 추가 회전하지 않고, 다시 안쪽 구간으로 돌아오면 경로 회전을 이어갑니다. 전투 제한 해제나 다음 방 진입 시에는 회전 속도에 맞춰 고정된 각도를 부드럽게 해제합니다.

구역 진입 이동은 SideViewCameraFollow의 Entry Smooth Time(기본 0.4초)으로 조정합니다. 일반 추적과 범위 보정은 긴 로딩 프레임의 시간값을 제한하여 한 프레임에 크게 진행되지 않도록 합니다.

### 외부 호출과 상태

| 함수 | 스크립트 | 반환형 | 인자 | 동작 |
| --- | --- | --- | --- | --- |
| BeginPreparation | SubstageBattle | void | 없음 | 현재 구역에 몸 전체가 입장했으면 전조 카운트다운 시작 |
| BeginBattle | SubstageBattle | void | 없음 | 카운트다운 완료 후 안쪽 문을 완전히 통과했으면 실제 전투 시작. 준비 단계를 건너뛰지 않음 |
| CompleteBattle | SubstageBattle | void | 없음 | 준비·입장 대기·전투를 완료하고 클리어 기록 후 모든 해당 잠금 해제 |
| CancelBattle | SubstageBattle | void | 없음 | 클리어 기록 없이 현재 전조·전투의 잠금 해제 |
| AcquireControlLock | PlayerController | void | owner: 잠금을 소유할 UnityEngine.Object | 이동 입력·점프·공격을 잠금. 중력·충돌 유지 |
| ReleaseControlLock | PlayerController | void | owner: 잠금을 걸었던 동일 객체 | 해당 소유자의 잠금만 해제 |
| HasClearedSection | AdditiveMapFlow | bool | index: Scenes 배열의 구역 번호 | 클리어 기록 확인 |
| ClearSection | AdditiveMapFlow | void | index: 유효한 구역 번호 | 클리어 기록만 추가. 문까지 해제하려면 CompleteBattle 사용 |
| SetConfinement | SideViewCameraFollow | void | bounds: 범위 BoxCollider, null이면 해제 | 회전과 줌을 유지하며 카메라 위치 제한 |
| ClearConfinement | SideViewCameraFollow | void | bounds: 해제할 동일 BoxCollider | 지정한 현재 제한만 해제 |

IsPreparing은 카운트다운, IsWaitingForEntry는 안쪽 문 개방 후 입장 대기, IsRunning은 실제 전투, IsEncounterActive는 이 세 단계를 포함한 전체 진행 상태입니다. Active는 진행 중인 SubstageBattle입니다. IsCleared는 해당 구역의 클리어 기록입니다.

적 생성은 On Battle Started, 전투 완료 처리는 On Battle Cleared에 연결합니다. 적 전멸 판정은 기존 시스템에서 CompleteBattle을 호출합니다. TeleportTo로 강제 이동하거나 컴포넌트를 비활성화하면 준비 중인 입력 잠금까지 정리합니다.
