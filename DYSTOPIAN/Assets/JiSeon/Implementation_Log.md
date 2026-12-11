# Enemy / Boss / NPC 구현 기록

이 문서는 `Assets/JiSeon` 파트의 Enemy / Boss / NPC 구현 현황을 정리한 기록입니다.

다른 파트 작업자나 다른 AI가 현재 구조를 빠르게 파악할 수 있도록, 시행착오 과정이 아니라 최종 구현 상태 기준으로 작성합니다.

---

## 2026-11-26 - Phase 2 갑옷 마법사 기본 프리팹

- `Assets/JiSeon/Prefabs/Enemies/ArmoredMage.prefab`: 기존 원거리 경비병을 별도 프리팹으로 복제. `EnemyController`, `EnemyHealth`, `EnemyRangedCombat`, `EnemyRhythmCombatBridge`, `EnemyAnimationController`와 기존 마법 투사체를 재사용합니다.
- `Assets/JiSeon/Scenes/EnemyBossNPC_Test.unity`: 시작 위치 기준 플레이어 왼쪽에 마법사를 배치했습니다. `R` → `T`로 차트를 시작해 공격을, 마법사 근처에서 `A`로 플레이어 공격을 테스트합니다.
- Unity Play 모드에서 추격, 단일·롱 노트 발사 및 플레이어 명중을 확인했습니다. 플레이어 일반 공격 네 번으로 HP가 100에서 0으로 내려가 사망하고 비활성화됐습니다.
- 외형은 마법사 로브와 오른손 드루이드 지팡이를 사용합니다. 기존 원거리 애니메이션과 강화 투사체를 재사용합니다.
- 최종 외형 Play 모드 검증: 롱 노트 차징·공격과 피격·사망 Animator 상태, 명중하지 않은 강화 투사체의 약 3초 후 소멸, 사망 후 오브젝트 비활성화를 확인했습니다.

## 작업 기준

- 작업 루트: `Assets/JiSeon`
- 스크립트 위치: `Assets/JiSeon/Scripts`
- 프리팹 위치: `Assets/JiSeon/Prefabs`
- 씬 위치: `Assets/JiSeon/Scenes`
- 애니메이션 컨트롤러 위치: `Assets/JiSeon/Animations`
- 원본 에셋은 직접 수정하지 않고, `Assets/JiSeon` 안에 복제본 또는 신규 에셋을 만들어 사용합니다.
- 게임은 3D 오브젝트 기반 사이드뷰 테스트 환경으로 구성합니다.

---

## 현재 테스트 씬

### Enemy 테스트 씬

- `Assets/JiSeon/Scenes/EnemyBossNPC_Test.unity`

포함 요소:

- `PlayerTest` 기반 Player
- `Rhythm System`
- `HealthCanvas`
- `UpgradeCanvas`
- `EventSystem`
- `ArmoredGuard_Melee`
- `ArmoredGuard_Ranged`

### Boss 테스트 씬

- `Assets/JiSeon/Scenes/MerlinBoss_Test.unity`

포함 요소:

- `PlayerTest` 기반 Player
- `Rhythm System`
- `HealthCanvas`
- `UpgradeCanvas`
- `EventSystem`
- `MerlinBoss`
- `BossHudCanvas`

보스 테스트 씬은 일반 Enemy와 분리된 보스 전용 테스트 씬입니다. 이후 보스별로 별도 씬을 추가하는 방식을 기준으로 합니다.

---

## 2026-07-17 - 1주차 독립 테스트 환경 구현

### 구현 완료 범위

1주차 목표였던 Enemy 독립 테스트 환경을 구현했습니다.

완료 기준:

- 다른 팀 코드 없이도 테스트 씬에서 적이 플레이어를 감지합니다.
- 적이 플레이어를 추격합니다.
- 플레이어가 임시 공격 입력을 통해 적을 피격시킬 수 있습니다.
- 적 HP가 감소하고, HP 0 도달 시 사망 처리됩니다.

### 주요 구현 기능

- Enemy / Boss / NPC 테스트용 사이드뷰 씬 구성
- 더미 플레이어 이동 / 점프 / 공격 기능
- 단일 노트 / 롱 노트 디버그 이벤트 발생 기능
- 적 HP / 피격 / 사망 처리
- 적 Idle / Wander / Chase / Dead 상태 처리
- 적 감지 범위 Gizmo 표시
- 적 머리 위 STATE 표시
- 적 머리 위 HP 바 / 현재 HP 숫자 표시

### 주요 스크립트

- `Assets/JiSeon/Scripts/Combat/DamageInfo.cs`
- `Assets/JiSeon/Scripts/Enemy/EnemyHealth.cs`
- `Assets/JiSeon/Scripts/Enemy/EnemyController.cs`
- `Assets/JiSeon/Scripts/Debug/EnemyDebugOverlay.cs`
- `Assets/JiSeon/Scripts/Debug/NoteDebugInput.cs`
- `Assets/JiSeon/Scripts/Test/DummyPlayerController.cs`
- `Assets/JiSeon/Scripts/Test/DummyPlayerAttack.cs`
- `Assets/JiSeon/Scripts/Test/DummyPlayerHealth.cs`

### 1주차 테스트 입력

| 입력 | 동작 |
|---|---|
| LeftArrow / RightArrow | 더미 플레이어 좌우 이동 |
| UpArrow | 더미 플레이어 점프 |
| A | 단일 노트 디버그 이벤트 / 접촉 중인 적 피격 테스트 |
| D 누름 | 롱 노트 디버그 시작 |
| D 뗌 | 롱 노트 디버그 종료 |
| J | 더미 플레이어 임시 공격 테스트 |

---

## 2026-07-23 - 2주차 적 전투 시스템 구현

### 구현 완료 범위

2주차 목표였던 적 전투 시스템의 기본 구조를 구현했습니다.

기획서의 “부패한 쥐”는 현재 사용 가능한 적 에셋 상황에 맞춰 “갑옷 경비병”으로 대체했습니다.

완료 기준:

- 테스트 씬에서 Rhythm System의 Enemy 노트 이벤트에 맞춰 적들이 공격합니다.
- 근거리 대표 적과 원거리 대표 적 기본 베이스가 존재합니다.
- Enemy는 노트 이벤트만으로 공격하며, 자동 공격하지 않습니다.

### 사용 원본 에셋

원본 에셋은 직접 수정하지 않았습니다.

- 캐릭터 원본: `Assets/Synty/PolygonDungeon/Prefabs/Characters/SM_Chr_Hero_Knight_Male_01.prefab`
- 근거리 무기 원본: `Assets/Synty/PolygonDungeon/Prefabs/Weapons/SM_Wep_Greatsword_Round_01.prefab`
- 원거리 무기 원본: `Assets/Synty/PolygonDungeon/Prefabs/Weapons/SM_Wep_Staff_Gem_01.prefab`
- 애니메이션 원본: `Assets/Kevin Iglesias/Human Animations`

### JiSeon 폴더 내 복제 / 제작 에셋

- 근거리 시각 프리팹: `Assets/JiSeon/Prefabs/SyntyCopies/ArmoredGuard_KnightVisual.prefab`
- 원거리 시각 프리팹: `Assets/JiSeon/Prefabs/SyntyCopies/ArmoredGuard_RangedVisual.prefab`
- 근거리 무기 프리팹: `Assets/JiSeon/Prefabs/SyntyCopies/ArmoredGuard_Greatsword_Round.prefab`
- 원거리 무기 프리팹: `Assets/JiSeon/Prefabs/SyntyCopies/ArmoredGuard_Staff.prefab`
- 근거리 적 프리팹: `Assets/JiSeon/Prefabs/Enemies/ArmoredGuard_Melee.prefab`
- 원거리 적 프리팹: `Assets/JiSeon/Prefabs/Enemies/ArmoredGuard_Ranged.prefab`
- 원거리 투사체 프리팹: `Assets/JiSeon/Prefabs/Projectiles/EnemyMagicProjectile.prefab`
- 원거리 투사체 임시 머티리얼: `Assets/JiSeon/Etc_/EnemyMagicProjectile.mat`

### ArmoredGuard_Melee 현재 구현 상태

역할:

- 근거리 갑옷 경비병입니다.
- 플레이어를 감지하면 Chase 상태가 됩니다.
- Enemy 단일 노트 / 롱 노트 이벤트가 판정선에 도달했을 때, Chase 중이면 공격합니다.

구성 컴포넌트:

- `CharacterController`
- `EnemyHealth`
- `EnemyController`
- `EnemyDebugOverlay`
- `EnemyMeleeCombat`
- `EnemyRhythmCombatBridge`
- `EnemyAnimationController`

단일 노트 공격:

- 조건: Enemy 단일 노트 도달 + 적이 Chase 상태
- 방식: 전방 근거리 히트박스
- 현재 데미지: `12`
- Hitbox Offset: `(1.15, 1, 0)`
- Hitbox Size: `(1.8, 1.8, 1.2)`
- 애니메이션: `HumanF@Attack2H01`
- 공격 애니메이션 속도: `1.5`
- 공격 중 이동 잠금 적용

롱 노트 차징 공격:

- 조건: Enemy 롱 노트 시작 / 종료 이벤트 + 적이 Chase 상태
- 롱 노트 시작: 차징 준비 자세 유지
- 롱 노트 종료: 플레이어 방향을 보고 강화 근거리 히트박스 공격
- 현재 최소 데미지: `20`
- 현재 최대 데미지: `40`
- Full Charge Time: `1.5초`
- Charged Hitbox Offset: `(1.45, 1, 0)`
- Charged Hitbox Size: `(2.6, 2, 1.4)`
- 공격 애니메이션: `HumanF@Attack2H01`
- 공격 애니메이션 속도: `1.5`
- 차징 / 공격 중 이동 잠금 적용

### ArmoredGuard_Ranged 현재 구현 상태

역할:

- 원거리 갑옷 경비병 기본 베이스입니다.
- 플레이어를 감지하면 Chase 상태가 됩니다.
- Enemy 단일 노트 / 롱 노트 이벤트가 판정선에 도달했을 때, Chase 중이면 투사체 공격을 실행합니다.

구성 컴포넌트:

- `CharacterController`
- `EnemyHealth`
- `EnemyController`
- `EnemyDebugOverlay`
- `EnemyRangedCombat`
- `EnemyRhythmCombatBridge`
- `EnemyAnimationController`

단일 노트 공격:

- 방식: 전방 원거리 투사체 발사
- 현재 데미지: `8`
- Fire Range: `8`
- Projectile Speed: `8`
- Projectile Hit Radius: `0.45`
- Projectile Life Time: `3초`

롱 노트 차징 공격:

- 롱 노트 시작: 차징 시작
- 롱 노트 종료: 플레이어 방향을 보고 강화 투사체 발사
- 현재 최소 데미지: `16`
- 현재 최대 데미지: `32`
- Full Charge Time: `1.5초`
- Charged Projectile Speed: `10`
- Charged Projectile Hit Radius: `0.6`

### Enemy 공통 공격 조건

Enemy 공격은 아래 조건을 모두 만족할 때만 실행됩니다.

1. `RhythmSystem`에서 Enemy 노트 이벤트가 발생해야 합니다.
2. 적이 플레이어를 Chase 중이어야 합니다.
3. 해당 적이 해당 노트 타입에 반응하도록 설정되어 있어야 합니다.
4. 적이 공격 가능한 상태여야 합니다.

### Enemy 관련 주요 스크립트

- `Assets/JiSeon/Scripts/Enemy/EnemyController.cs`
  - Idle / Wander / Chase / Dead 상태 관리
  - 플레이어 감지
  - 추격 / 배회
  - 플랫폼 이탈 방지
  - 공격 / 차징 중 이동 잠금

- `Assets/JiSeon/Scripts/Enemy/EnemyHealth.cs`
  - HP 감소
  - 피격 이벤트
  - 사망 이벤트
  - 사망 후 Collider 비활성화
  - 사망 후 2초 뒤 GameObject 비활성화

- `Assets/JiSeon/Scripts/Enemy/EnemyMeleeCombat.cs`
  - 단일 노트 근거리 히트박스 공격
  - 롱 노트 차징 시작
  - 롱 노트 종료 시 강화 근거리 히트박스 공격
  - 공격 직전 플레이어 방향 갱신

- `Assets/JiSeon/Scripts/Enemy/EnemyRangedCombat.cs`
  - 단일 노트 투사체 발사
  - 롱 노트 차징 시작
  - 롱 노트 종료 시 강화 투사체 발사
  - 공격 직전 플레이어 방향 갱신

- `Assets/JiSeon/Scripts/Enemy/EnemyProjectile.cs`
  - X축 방향 이동
  - 수명 시간 처리
  - Player 레이어 충돌 판정
  - `IDamageable` 대상에게 데미지 전달

- `Assets/JiSeon/Scripts/Enemy/EnemyRhythmCombatBridge.cs`
  - `RhythmSystem` Enemy 노트 이벤트와 Enemy 전투 스크립트 연결
  - 적마다 단일 노트 / 롱 노트 반응 여부 설정 가능
  - 적마다 근거리 / 원거리 전투 방식 선택 가능

- `Assets/JiSeon/Scripts/Enemy/EnemyAnimationController.cs`
  - 이동 / 정지 / 회전 / 차징 / 공격 / 피격 / 사망 애니메이션 전환
  - 공격 애니메이션 즉시 재생
  - 공격 요청이 연속으로 들어오면 이전 공격 모션 종료를 기다리지 않고 새 공격 모션 재생
  - Root Motion 비활성화 기준

### Player 연동 어댑터

- `Assets/JiSeon/Scripts/Test/PlayerHealthDamageAdapter.cs`
  - `PlayerTest`의 `PlayerHealth`를 `IDamageable` 방식으로 받을 수 있게 연결합니다.
  - 원본 Player 스크립트는 직접 수정하지 않습니다.

- `Assets/JiSeon/Scripts/Test/PlayerAttackEnemyDamageAdapter.cs`
  - `PlayerController.NormalAttackPerformed`
  - `PlayerController.ChargedAttackPerformed`
  - 플레이어 공격 범위 안의 `EnemyHealth` 또는 `BossHealth`에 데미지를 전달합니다.
  - 원본 Player 스크립트는 직접 수정하지 않습니다.

---

## 2026-07-27 - 3주차 멀린 보스 시스템 1차 구현

### 구현 완료 범위

3주차 목표인 `Merlin, The Indomitable Gatekeeper` 보스전 기본 구조를 구현했습니다.

멀린은 일반 Enemy처럼 배회하거나 추격하지 않습니다. 기획 기준에 맞춰 공격하지 않을 때는 이동하지 않고, Rhythm System의 Boss 노트 이벤트에 반응할 때만 패턴을 실행합니다.

### 보스 프리팹

- `Assets/JiSeon/Prefabs/Bosses/MerlinBoss.prefab`

구성 컴포넌트:

- `CharacterController`
- `BossHealth`
- `BossController`
- `MerlinBossCombat`
- `BossRhythmCombatBridge`
- `BossAnimationController`
- `MerlinHeldSpearPoseController`

### 임시 시각 프리팹

- `Assets/JiSeon/Prefabs/SyntyCopies/Merlin_TempVisual.prefab`

사용 원본:

- `Assets/Synty/PolygonDungeon/Prefabs/Characters/SM_Chr_Hero_Knight_Male_01.prefab`

멀린 전용 실제 프리팹이 완성되기 전까지 임시 보스 외형으로 사용합니다.

### 창 프리팹

- 손에 들고 있는 창: `Assets/JiSeon/Prefabs/SyntyCopies/Merlin_Spear.prefab`
- 창 투사체: `Assets/JiSeon/Prefabs/Projectiles/MerlinSpearProjectile.prefab`

사용 원본:

- `Assets/Synty/PolygonDungeon/Prefabs/Weapons/SM_Wep_Spear_01.prefab`

현재 구조:

- `MerlinBoss`
  - `VisualRoot`
    - `Merlin_TempVisual`
      - `Root/Hips/.../Hand_R`
        - `WeaponSocket_R`
          - `Merlin_Spear`

### 멀린 보스 공통 상태

관련 스크립트:

- `Assets/JiSeon/Scripts/Boss/BossController.cs`
- `Assets/JiSeon/Scripts/Boss/BossHealth.cs`

상태:

| State | 역할 |
|---|---|
| `Intro` | 등장 직후 짧은 대기 |
| `Idle` | 기본 대기, 이동하지 않음 |
| `Charging` | 롱 노트 시작 후 창 투척 준비 |
| `Attacking` | 단일 노트 공격 또는 롱 노트 종료 공격 |
| `Recovering` | 창 회수 후 짧은 복귀 |
| `Dead` | 사망 상태 |

보스 이동 규칙:

- 멀린은 Wander / Chase를 하지 않습니다.
- 공격하지 않을 때는 제자리에서 대기합니다.
- 패턴 실행 직전 플레이어 방향을 바라봅니다.
- Root Motion은 비활성화되어 있습니다.

### 보스 체력 / HUD

관련 스크립트:

- `Assets/JiSeon/Scripts/Boss/BossHealth.cs`
- `Assets/JiSeon/Scripts/Boss/BossHud.cs`

현재 임시 체력:

- Max HP: `500`
- Current HP: `500`

HUD 표시:

- 화면 중앙 상단: 보스 이름
- 화면 중앙 상단: 보스 HP 바
- 화면 중앙 상단: 현재 HP / 최대 HP
- 화면 우하단: 단일 노트 카운터
- 화면 우하단: 다음 단일 노트 패턴

현재 표시 예시:

- Boss Name: `Merlin, The Indomitable Gatekeeper`
- HP: `500/500`
- Single Counter: `0`
- Next: `Thrust`

### Rhythm System 연결

관련 스크립트:

- `Assets/JiSeon/Scripts/Boss/BossRhythmCombatBridge.cs`
- `Assets/DongJun/Scripts/Rhythm Scripts/RhythmSystem.cs`

`MerlinBoss_Test.unity`의 `RhythmSystem` 기준:

- `opponentActor`: `Boss`
- `R`: 리듬 UI 표시 / 숨김
- `T`: 차트 시작 / 정지

브리지 동작:

- Boss 단일 노트 이벤트 수신
- Boss 롱 노트 시작 이벤트 수신
- Boss 롱 노트 종료 이벤트 수신
- 테스트 편의를 위해 Enemy 이벤트도 수신 가능하도록 설정 가능

### 멀린 단일 노트 패턴

관련 스크립트:

- `Assets/JiSeon/Scripts/Boss/MerlinBossCombat.cs`
- `Assets/JiSeon/Scripts/Boss/BossAnimationController.cs`

규칙:

| 단일 노트 카운트 | 패턴 |
|---:|---|
| 홀수 | 창 찌르기 |
| 짝수 | 창 휘두르기 |

현재 임시 값:

- 공격력: `18`
- 찌르기 Hitbox Offset: `(1.35, 1.05, 0)`
- 찌르기 Hitbox Size: `(2.2, 1.25, 1.2)`
- 휘두르기 Hitbox Offset: `(1.15, 1.1, 0)`
- 휘두르기 Hitbox Size: `(2.6, 1.65, 1.4)`

동작:

- Boss 단일 노트가 판정선에 도달하면 실행됩니다.
- 공격 직전 플레이어 방향을 바라봅니다.
- 1회차 단일 노트는 창 찌르기입니다.
- 2회차 단일 노트는 창 휘두르기입니다.
- 이후 같은 규칙으로 반복됩니다.

### 멀린 롱 노트 패턴

관련 스크립트:

- `Assets/JiSeon/Scripts/Boss/MerlinBossCombat.cs`
- `Assets/JiSeon/Scripts/Boss/MerlinSpearProjectile.cs`
- `Assets/JiSeon/Scripts/Boss/MerlinHeldSpearPoseController.cs`

현재 임시 값:

- 창 투척 공격력: `28`
- 창 투척 속도: `90`
- 창 회수 속도: `180`
- 창 최대 거리: `14`
- 창 Hit Radius: `0.3375`
- 창 투척 release delay: `0.45초`
- Spear blocking mask: `SpearBlocker` 레이어

동작:

- 롱 노트 시작 시 `Charging` 상태로 전환합니다.
- 롱 노트 시작 동안 창을 플레이어 방향으로 가로로 눕힌 투척 준비 자세를 유지합니다.
- 롱 노트 종료 시 플레이어 방향을 바라보고 `SpearThrow` 애니메이션을 재생합니다.
- 손을 놓는 타이밍에 맞춰 `0.45초` 뒤에 손에 든 창을 숨기고, 같은 위치 / 회전에서 창 투사체를 생성합니다.
- 창 투사체는 손 애니메이션 위치가 낮아져도 최소 높이 `1.5` 이상에서 생성되며, Z는 `0`으로 고정됩니다.
- 창 투사체는 플레이어 몸통을 향하는 직선 방향으로 비행하되, 너무 아래로 꺾이지 않도록 발사 각도를 제한합니다.
- 창 투사체 발사 각도 제한:
  - 위 방향 최대 각도: `45도`
  - 아래 방향 기본 최대 각도: `18도`
  - 실제 아래 방향 최종 각도는 바닥 안전 높이를 기준으로 한 번 더 제한됩니다.
- 바닥 안전 제한:
  - `Environment` 레이어를 바닥 기준으로 사용합니다.
  - 바닥을 찾지 못하면 fallback 바닥 높이 `Y=0`을 사용합니다.
  - 창끝이 최대 비행거리까지 이동해도 바닥 안전 높이 아래로 내려가지 않는 각도로 자동 보정합니다.
- 창 투사체는 플레이어를 관통하며, 플레이어에게 피해를 입혀도 즉시 회수되지 않습니다.
- 창 투사체는 `SpearBlocker` 레이어의 벽에 닿으면 해당 지점에 꽂힌 상태로 잠시 멈춥니다.
- 창 투사체가 `SpearBlocker` 벽에 꽂히는 순간 Main Camera가 짧게 흔들립니다.
- 일반 `Environment` 플랫폼 / 발판은 창 투사체 blocker로 사용하지 않습니다.
- 창 투사체가 환경에 꽂히거나 최대 거리까지 날아가면 일정 시간 뒤 멀린 손 쪽으로 빠르게 회수됩니다.
- 창 회수 완료 후 손에 든 창을 다시 표시합니다.

---

## 2026-07-30 - 멀린 창 위치 / 투척 캔슬 보정

### 구현 목적

멀린이 들고 있는 창이 Kevin Iglesias 데모 씬의 창 사용 방식처럼 손 위치와 모션 흐름에 더 맞게 보이도록 보정했습니다.

특히 아래 기준을 반영했습니다.

- Idle / Charge / Thrust / Swing 중에는 두 손으로 창을 쥐는 느낌이 나야 합니다.
- Throw 중에는 손을 놓기 전까지 창이 손에 붙어 있어야 합니다.
- Throw release 시점에 손에 든 창을 숨기고, 그 위치에서 투사체 창이 나가야 합니다.
- 롱노트 투척 중 가까운 단일노트가 들어와도 기존 창던지기 모션 / 투사체가 캔슬되지 않아야 합니다.

### 추가 / 수정 스크립트

#### `Assets/JiSeon/Scripts/Boss/MerlinHeldSpearPoseController.cs`

멀린이 들고 있는 창의 위치를 애니메이션 상태에 맞춰 보정하는 스크립트입니다.

현재 동작:

- `LateUpdate()`에서 매 프레임 창 위치를 갱신합니다.
- `Animator`의 현재 상태를 확인합니다.
- `Intro`, `Idle`, `SpearThrust`, `SpearSwing` 상태에서는 오른손 / 왼손 본 위치를 기준으로 창의 축을 양손 사이에 맞춥니다.
- `SpearCharge` 상태에서는 던지기 직전 세로 창에서 가로 창으로 갑자기 꺾이는 현상을 줄이기 위해, 창 축을 플레이어 방향 가로축으로 고정합니다.
- `SpearThrow` 상태에서는 데모 씬의 오른손 prop 구조처럼 `WeaponSocket_R` 기준으로 창을 붙입니다.
- 오른손 / 왼손의 손바닥 위치는 Synty 캐릭터 손가락 본 위치를 기준으로 자동 추정합니다.
- 창 투척 직전 `ForceUpdatePose()`를 호출할 수 있어, 투사체 생성 위치가 현재 손에 들린 창 위치와 맞게 갱신됩니다.

프리팹 현재 값:

- `heldSpear`: `Merlin_Spear`
- `oneHandSocket`: `WeaponSocket_R`
- `autoEstimatePalmOffsets`: `true`
- `rightHandGripOffset`: `(0.08, 0.003, -0.013)`
- `leftHandGripOffset`: `(0.08, -0.003, 0.013)`
- `spearRightGripLocal`: `(0, 0, 0)`
- `oneHandSpearLocalPosition`: `(0, 0, 0)`
- `oneHandSpearLocalEuler`: `(0, 0, 180)`
- `minimumTwoHandDistance`: `0.18`
- `forceHorizontalChargePose`: `true`
- `horizontalChargeAxis`: `(1, 0.03, 0)`
- `forceTipTowardFacingDirection`: `true`

#### `Assets/JiSeon/Scripts/Boss/MerlinBossCombat.cs`

롱노트 투척 중 공격 요청 처리와 투척 release 위치 갱신을 보정했습니다.

현재 동작:

- 창 투척 예약 중이거나 창 투사체가 활성화되어 있으면 단일 노트 공격 요청을 무시합니다.
- 창 투척 예약 중이거나 창 투사체가 활성화되어 있으면 새로운 롱 노트 차징 요청을 무시합니다.
- 이미 투척 중인 상태에서 롱 노트 release가 다시 들어와도 기존 투척을 덮어쓰지 않습니다.
- 투척 직전 `MerlinHeldSpearPoseController.ForceUpdatePose()`를 호출합니다.
- 그 직후 손에 들린 창의 월드 위치 / 회전을 캡처해 `MerlinSpearProjectile`을 생성합니다.
- 더 이상 단일 노트 입력이 롱노트 창던지기 모션이나 투사체를 취소하지 않습니다.
- `spearBlockingMask`로 창 투사체가 막히는 전용 레이어를 설정합니다.

#### `Assets/JiSeon/Scripts/Boss/MerlinSpearProjectile.cs`

멀린 롱노트 창 투사체의 비행 / 관통 / 꽂힘 / 회수를 처리합니다.

현재 동작:

- 창은 포물선이 아니라 플레이어 몸통을 향한 조준 방향으로 직선 비행합니다.
- 창은 손 애니메이션 위치가 낮아져도 최소 높이 `1.5` 이상에서 생성되며, Z는 `0`으로 고정됩니다.
- `lockOutgoingToHorizontalLine`은 `false`이며, 플레이어 몸통을 향해 직선으로 날아갑니다.
- `clampOutgoingVerticalAngle`은 `true`이며, 창이 바닥 쪽으로 과하게 기울어지는 것을 막습니다.
- `maxOutgoingUpAngleDegrees`는 `45`입니다.
- `maxOutgoingDownAngleDegrees`는 `18`입니다.
- `preventOutgoingGroundHit`은 `true`이며, 창이 바닥에 꽂히는 각도로 던져지지 않도록 최종 발사 각도를 한 번 더 보정합니다.
- `outgoingGroundSafetyMask`는 `Environment` 레이어입니다.
- `fallbackOutgoingGroundY`는 `0`입니다.
- `outgoingGroundClearance`는 `0.35`입니다.
- `outgoingGroundProbeDistance`는 `20`입니다.
- `lockToSideViewPlane` 기본값은 `true`이며, 투사체의 Z 위치를 `0`으로 고정해 사이드뷰 카메라 기준에서 창이 앞뒤 깊이로 빠져 보이지 않는 상황을 줄입니다.
- `useTipAsBlockingProbe` 기본값은 `true`이며, 벽 / 바닥 / 천장 충돌을 창 피벗이 아니라 창끝 기준으로 판정합니다.
- `autoCalculateTipForwardOffset` 기본값은 `true`이며, 현재 창 모델 바운드 기준 창끝 오프셋은 약 `1.929`입니다.
- `onlyStickToFacingWallsDuringHorizontalThrow`는 수평 발사 모드에서만 진행 방향을 정면으로 막는 벽면을 골라내는 옵션입니다.
- 현재 멀린 창은 각도 제한 직선 발사 방식이며, `SpearBlocker` 벽에 닿으면 창 피벗은 뒤쪽에 남고 창끝이 벽 표면에 꽂힌 위치로 정지합니다.
- 런타임 테스트용 `TrailRenderer`를 창 피벗이 아니라 창끝 위치에 자동으로 추가해, 창이 빠르게 날아가도 Game View에서 이동 궤적을 볼 수 있게 했습니다.
- 디버그 로그를 통해 `spawned`, `pierced Player`, `stuck by ...`, `returning` 상태를 Console에서 확인할 수 있습니다.
- `minimumBlockingDistance` 기본값은 `0.75`이며, 발사 직후 너무 가까운 환경 충돌은 무시해 손 주변 플랫폼에 즉시 박히는 상황을 줄입니다.
- Player는 관통합니다.
- Player를 관통하는 동안 `IDamageable` 대상에게 한 번만 피해를 줍니다.
- Player에게 피해를 줘도 창은 즉시 회수되지 않습니다.
- `blockingMask`에 포함된 `SpearBlocker` 오브젝트는 관통하지 않습니다.
- 일반 `Environment` 플랫폼 / 발판은 관통합니다.
- `SpearBlocker` 벽에 닿으면 해당 지점에 창이 꽂힌 상태로 잠시 멈춥니다.
- 꽂힌 뒤 `0.18초`가 지나면 멀린 손 쪽으로 빠르게 회수됩니다.
- 환경에 닿지 않고 최대 거리까지 날아간 경우에도 `0.12초` 뒤 자동 회수됩니다.
- `SpearBlocker` 벽에 꽂히는 순간 `MerlinCameraShake`를 통해 Main Camera가 짧게 흔들립니다.
- 회수 중에는 플레이어에게 추가 피해를 주지 않습니다.

### 수정 프리팹

- `Assets/JiSeon/Prefabs/Bosses/MerlinBoss.prefab`

변경된 구성:

- `MerlinHeldSpearPoseController` 컴포넌트 추가
- `MerlinBossCombat.heldSpearPoseController` 참조 연결
- `MerlinBossCombat.spearBlockingMask`를 `SpearBlocker` 레이어로 설정
- `spearThrowSpeed`를 `90`으로 설정
- `spearReturnSpeed`를 `180`로 설정
- `spearMaxDistance`를 `14`로 설정
- `lockThrowReleaseToHorizontalLine`을 `true`로 설정
- `minimumHorizontalThrowHeight`를 `1.5`로 설정
- `horizontalThrowLockedZ`를 `0`으로 설정
- `Merlin_Spear.localPosition`을 `(0, 0, 0)` 기준으로 정리
- `Merlin_Spear.localEulerAngles`는 `(0, 0, 180)` 기준 유지

### 수정 테스트 씬

- `Assets/JiSeon/Scenes/MerlinBoss_Test.unity`

추가 오브젝트:

- `MerlinSpearTestWall_Left`
- `MerlinSpearTestWall_Right`

현재 값:

- `MerlinSpearTestWall_Left`
  - 위치: `(-5.75, 2, 0)`
  - 크기: `(0.35, 4, 6)`
  - 레이어: `SpearBlocker`
- `MerlinSpearTestWall_Right`
  - 위치: `(6.25, 2, 0)`
  - 크기: `(0.35, 4, 6)`
  - 레이어: `SpearBlocker`

용도:

- 멀린이 플레이어 방향으로 창을 던졌을 때, 왼쪽 / 오른쪽 어느 방향에서도 창이 플레이어를 관통한 뒤 테스트 벽에 꽂히는지 확인하기 위한 테스트 벽입니다.

### 애니메이션 컨트롤러

- `Assets/JiSeon/Animations/Boss/MerlinBoss.controller`

현재 상태:

| State | Motion |
|---|---|
| `Intro` | `HumanM@CombatIdlePolearm01` |
| `Idle` | `HumanM@CombatIdlePolearm01` |
| `SpearThrust` | `HumanM@AttackPolearm01` |
| `SpearSwing` | `HumanM@Attack2H01` |
| `SpearCharge` | `HumanM@ThrowSpear01_R - Hold` |
| `SpearThrow` | `HumanM@ThrowSpear01_R` |
| `Hit` | `HumanM@CombatDamage01` |
| `Death` | `Kneeling Down` |

현재 재생 값:

- 공격 애니메이션 속도: `1.5`
- 찌르기 시작 normalized time: `0.46`
- 휘두르기 시작 normalized time: `0.22`
- 차징 hold normalized time: `0.20`
- 투척 시작 normalized time: `0.14`

Death 애니메이션:

- 사용 파일: `Assets/JiSeon/Animations/Boss/Mixamo/Kneeling Down.fbx`
- Import Rig: `Humanoid`
- Clip Name: `Kneeling Down`
- Loop Time: `false`
- Root Transform Position Y는 발 기준에 맞게 사용할 수 있도록 `heightFromFeet`를 켠 상태입니다.
- 멀린 `Death` state는 사망 후 쓰러지는 모션이 아니라 한쪽 무릎을 꿇는 Mixamo 애니메이션을 사용합니다.

Death 지면 보정:

- 관련 스크립트: `Assets/JiSeon/Scripts/Boss/BossAnimationController.cs`
- `alignDeathPoseToGround`: `true`
- `deathVisualRoot`: `VisualRoot`
- `deathGroundMask`: `Environment`
- `useDeathSupportBones`: `true`
- 사망 상태에서는 매 프레임 `LeftFoot`, `RightFoot`, `LeftLowerLeg`, `RightLowerLeg` 중 가장 낮은 bone을 지면 높이에 맞춥니다.
- 렌더러 bounds 기준이 아니라 실제 Humanoid 발 / 무릎 지지점 기준으로 보정합니다.
- 이 보정은 Death 애니메이션이 무릎 꿇은 상태에서 바닥보다 뜨거나 과하게 박히는 것을 줄이기 위한 최종 시각 보정입니다.

### 검증 상태

빌드:

- `dotnet build DYSTOPIAN/Assembly-CSharp.csproj --no-restore`
- 결과: 경고 0개 / 오류 0개

Unity 에디터:

- `MerlinBoss_Test.unity` 기준으로 창끝 판정용 물리 경로를 확인했습니다.
- 현재 발사 루트 샘플: `releaseRoot=(4.224, 1.521, 0.000)`
- 현재 창끝 오프셋 샘플: `tipOffset=1.929`
- 현재 창끝 시작 샘플: `tipOrigin=(2.295, 1.521, 0.000)`
- 왼쪽 벽 충돌 샘플: `MerlinSpearTestWall_Left`, `wallPoint=(-5.575, 1.521, 0.000)`, `normal=(1.000, 0.000, 0.000)`, `wallDot=1.000`
- 벽에 꽂힌 상태의 루트 / 창끝 샘플: `stuckRoot=(-3.616, 1.521, 0.000)`, `stuckTip=(-5.545, 1.521, 0.000)`
- 플레이어 관통 판정 샘플: `player sweep hits=1`
- 실제 Play Mode에서 Unity Game View에 `R` / `T` 입력을 넣어 RhythmSystem 차트를 시작한 뒤 롱노트 창 투척 로그를 확인했습니다.
- 실제 R/T 플로우에서 기존 문제 로그였던 `stuck by Platform at (1.96, 0.00, 0.00)`는 더 이상 발생하지 않습니다.
- 실제 R/T 플로우 기준 현재 로그 순서: `Long note charge started -> Long note charge released -> spawned -> pierced Player -> stuck by MerlinSpearTestWall_Left -> returning`
- 실제 R/T 플로우 기준 창 생성 샘플: `spawned at (4.33, 2.19, 0.00)`, `tip (2.41, 2.19, 0.00)`, `direction (-1.00, 0.00, 0.00)`
- 실제 R/T 플로우 기준 플레이어 관통 샘플: `pierced Player for 28 damage`
- 실제 R/T 플로우 기준 벽 꽂힘 샘플: `stuck by MerlinSpearTestWall_Left at (-3.62, 2.19, 0.00)`
- Unity 콘솔 기준 스크립트 컴파일 오류는 없습니다.
- 코드 컴파일과 프리팹 직렬화 값 기준으로 `MerlinBoss` 프리팹에 창 보정 컴포넌트와 전투 코드 참조가 반영되어 있습니다.

---

## 2026-07-31 - 멀린 보스 외형 프리팹 교체

### 구현 목적

기존 임시 Synty 기사 외형을 실제 멀린 전용 모델로 교체했습니다.

전투 로직 / 체력 / HUD / 리듬 연결은 유지하고, `MerlinBoss` 프리팹의 시각 모델과 Animator / 손 무기 소켓만 새 모델 기준으로 재연결했습니다.

### 사용 에셋

- 새 멀린 모델: `Assets/JiSeon/Prefabs/Bosses/Merlin/Merlin_0722/C_Merlin.fbx`
- 멀린 텍스처:
  - `Assets/JiSeon/Prefabs/Bosses/Merlin/Merlin_0722/TX_Merlin_Basic.png`
  - `Assets/JiSeon/Prefabs/Bosses/Merlin/Merlin_0722/TX_Merlin_metallic.png`
  - `Assets/JiSeon/Prefabs/Bosses/Merlin/Merlin_0722/TX_Merlin_roughness.png`
- 새 멀린 머티리얼: `Assets/JiSeon/Prefabs/Bosses/Merlin/Merlin_0722/MAT_Merlin.mat`
- 보스 프리팹: `Assets/JiSeon/Prefabs/Bosses/Merlin/MerlinBoss.prefab`
- 테스트 씬: `Assets/JiSeon/Scenes/MerlinBoss_Test.unity`

### 모델 Import 설정

`C_Merlin.fbx`는 기존 `MerlinBoss.controller`의 Humanoid 애니메이션을 사용할 수 있도록 아래 기준으로 설정했습니다.

- Rig Animation Type: `Humanoid`
- Avatar Setup: `Create From This Model`
- 생성 Avatar: `C_MerlinAvatar`
- Avatar 상태: `valid`, `human`

### 현재 프리팹 구조

`MerlinBoss`의 현재 외형 구조:

- `MerlinBoss`
  - `VisualRoot`
    - `Merlin_Visual`
      - `Root_GRP/Root/Merlin_Hips/.../Merlin_R_Hand`
        - `WeaponSocket_R`
          - `Merlin_Spear`

기존 `Merlin_TempVisual`은 사용하지 않습니다.

### 재연결된 컴포넌트

`MerlinBoss.prefab` 기준:

- `BossController.visualRoot`: `VisualRoot`
- `BossAnimationController.animator`: `Merlin_Visual`
- `BossAnimationController.deathVisualRoot`: `VisualRoot`
- `MerlinBossCombat.heldSpear`: `Merlin_Spear`
- `MerlinBossCombat.spearSocket`: `WeaponSocket_R`
- `MerlinBossCombat.throwOrigin`: `WeaponSocket_R`
- `MerlinHeldSpearPoseController.animator`: `Merlin_Visual`
- `MerlinHeldSpearPoseController.heldSpear`: `Merlin_Spear`
- `MerlinHeldSpearPoseController.oneHandSocket`: `WeaponSocket_R`

### 애니메이션 연결 상태

- Runtime Animator Controller: `Assets/JiSeon/Animations/Boss/MerlinBoss.controller`
- Animator Avatar: `C_MerlinAvatar`
- `Idle` state 확인됨
- `SpearThrow` state 확인됨
- 오른손 Humanoid Bone: `Merlin_R_Hand`
- 왼손 Humanoid Bone: `Merlin_L_Hand`

### 머티리얼 / 텍스처

`M_Merlin` SkinnedMeshRenderer에 `MAT_Merlin`을 적용했습니다.

현재 머티리얼 값:

- Shader: `Universal Render Pipeline/Lit`
- BaseMap / MainTex: `TX_Merlin_Basic`
- Metallic texture 참조: `TX_Merlin_metallic`
- Metallic: `0.25`
- Smoothness: `0.35`

### 검증 상태

빌드:

- `dotnet build DYSTOPIAN/Assembly-CSharp.csproj --no-restore`
- 결과: 경고 0개 / 오류 0개

Unity 에디터:

- `MerlinBoss_Test.unity`에서 `MerlinBoss` 씬 인스턴스가 새 `Merlin_Visual`을 사용함을 확인했습니다.
- `Merlin_TempVisual`은 씬 인스턴스에서 존재하지 않습니다.
- Play Mode에서 `Merlin_Visual` Animator가 `Idle` 상태로 정상 재생됨을 확인했습니다.
- Play Mode에서 활성 렌더러 bounds 샘플: `size=(1.767, 2.312, 2.448)`, `center=(3.568, 1.235, 0.000)`
- Play Mode에서 `MAT_Merlin`과 `TX_Merlin_Basic` 텍스처가 적용된 상태를 확인했습니다.
- 실제 Game View에 `R` / `T` 입력을 넣어 RhythmSystem 차트를 시작한 뒤, 모델 교체 후에도 멀린 패턴과 롱노트 창 투척이 정상 동작함을 확인했습니다.
- 실제 R/T 플로우 기준 창 생성 샘플: `spawned at (4.34, 2.01, 0.00)`, `tip (2.42, 2.01, 0.00)`, `direction (-1.00, 0.00, 0.00)`
- 실제 R/T 플로우 기준 현재 로그 순서: `Single note pattern -> Long note charge started -> Long note charge released -> spawned -> pierced Player -> stuck by MerlinSpearTestWall_Left -> returning`

---

## 2026-08-12 - 멀린 보스 크기 1.5배 조정

### 구현 목적

멀린 보스가 화면에서 과하게 크게 보이지 않도록 외형 / 콜라이더 / 공격 판정 / 모션 보정 기준을 현재 1.5배 스케일로 맞췄습니다.

### 수정 대상

- 보스 프리팹: `Assets/JiSeon/Prefabs/Bosses/Merlin/MerlinBoss.prefab`
- 테스트 씬 인스턴스: `Assets/JiSeon/Scenes/MerlinBoss_Test.unity`의 `MerlinBoss`

### 현재 값

- `VisualRoot.localScale`: `(1.6667, 1.6667, 1.6667)`
- `Merlin_Visual.lossyScale`: `(1.5, 1.5, 1.5)`
- `CharacterController.height`: `3`
- `CharacterController.radius`: `0.675`
- `CharacterController.center`: `(0, 1.5, 0)`
- `CharacterController.stepOffset`: `0.2625`
- `BossAnimationController.deathGroundRayStartHeight`: `3`
- `BossAnimationController.deathGroundRayDistance`: `6`
- `BossAnimationController.maxDeathGroundCorrection`: `1.125`

공격 / 모션 보정 값:

- `MerlinBossCombat.thrustCenterOffset`: `(1.0125, 0.7875, 0)`
- `MerlinBossCombat.thrustSize`: `(1.65, 0.9375, 0.9)`
- `MerlinBossCombat.swingCenterOffset`: `(0.8625, 0.825, 0)`
- `MerlinBossCombat.swingSize`: `(1.95, 1.2375, 1.05)`
- `MerlinBossCombat.spearHitRadius`: `0.3375`
- `MerlinHeldSpearPoseController.minimumTwoHandDistance`: `0.135`
- `MerlinHeldSpearPoseController.thrustForwardWorldOffset`: `0.675`

### 검증 상태

- `MerlinBoss.prefab` 기준 `Merlin_Visual.lossyScale=(1.5000, 1.5000, 1.5000)` 확인
- `MerlinBoss_Test.unity` 씬 인스턴스 기준 `Merlin_Visual.lossyScale=(1.5000, 1.5000, 1.5000)` 확인
- Play Mode 단일 공격 / 롱노트 차징 상태에서 `Merlin_Visual.lossyScale=(1.5000, 1.5000, 1.5000)` 유지 확인
- Unity 콘솔 기준 에러 0개 확인

---

## 2026-07-31 - 멀린 롱노트 창 투척 조준 / 창날 가시성 보정

### 구현 목적

멀린 롱노트 종료 시 창이 완전 수평으로만 날아가 플레이어 몸통을 빗나가는 문제와, 벽에 꽂힌 창이 사이드뷰에서 칼날 면이 잘 보이지 않는 문제를 보정했습니다.

### 수정 대상

- 스크립트: `Assets/JiSeon/Scripts/Boss/MerlinBossCombat.cs`
- 스크립트: `Assets/JiSeon/Scripts/Boss/MerlinSpearProjectile.cs`
- 보스 프리팹: `Assets/JiSeon/Prefabs/Bosses/Merlin/MerlinBoss.prefab`
- 투사체 프리팹: `Assets/JiSeon/Prefabs/Projectiles/MerlinSpearProjectile.prefab`
- 테스트 씬: `Assets/JiSeon/Scenes/MerlinBoss_Test.unity`

### 최종 구현 상태

- 멀린 창 투척은 곡선 궤적이 아니라 직선 궤적을 유지합니다.
- 기존처럼 발사 높이에 맞춘 완전 수평선으로 날아가지 않고, 창 발사 위치에서 플레이어 몸통 부근을 향하는 직선 방향으로 날아갑니다.
- `MerlinBossCombat.spearAimOffset` 값을 `(0, 1.35, 0)`으로 조정하여 플레이어 루트가 아니라 몸통 근처를 조준하도록 했습니다.
- `MerlinBossCombat.forceThrowAimToReleaseHeight` 값을 `false`로 두어 조준점의 y값을 발사 높이로 강제하지 않도록 했습니다.
- `MerlinSpearProjectile.lockOutgoingToHorizontalLine` 값을 `false`로 두어 발사체가 실제 조준 방향 벡터를 사용하도록 했습니다.
- `MerlinSpearProjectile.spearVisualRollDegrees` 값을 `90`으로 두어 창이 날아가거나 벽에 꽂혔을 때 사이드뷰에서 창날의 면이 더 보이도록 했습니다.
- 창은 플레이어를 관통하면서 피해를 주고, `SpearBlocker` 레이어의 `MerlinSpearTestWall_Left`에 닿으면 꽂힌 뒤 자동 회수됩니다.

### 검증 상태

- `dotnet build DYSTOPIAN/Assembly-CSharp.csproj --no-restore`
- 결과: 경고 0개 / 오류 0개
- Unity `MerlinBoss_Test.unity` Play Mode에서 실제 Game View에 R/T 입력을 넣어 롱노트 창 투척을 확인했습니다.
- 실제 로그 기준 발사 방향 샘플: `direction (-0.96, -0.29, 0.00)`
- 실제 로그 기준 플레이어 관통 샘플: `pierced Player for 28 damage`
- 실제 로그 기준 벽 고정 샘플: `stuck by MerlinSpearTestWall_Left`
- Unity Play Mode에서 발사체가 `Stuck` 상태가 되는 순간을 자동 pause로 잡아 확인했으며, 해당 시점의 창 회전 샘플은 `euler=(286.53, 270.00, 180.00)`입니다. 창날 롤 보정이 적용된 상태로 벽에 꽂힘을 확인했습니다.

---

## 2026-08-12 - 멀린 창 크기 1.5배 조정

### 구현 목적

멀린이 손에 들고 있는 창과 던지는 창의 최종 월드 크기가 멀린 1.5배 스케일과 맞도록 창 시각 크기를 조정했습니다.

손에 들고 있는 창은 `VisualRoot`와 멀린 모델 부모 스케일 영향을 받아 실제 월드 크기가 더 커집니다. 투척용 창은 월드에 별도 생성되기 때문에 같은 local scale을 써도 더 작게 보였으므로, 투척용 창은 held spear의 실제 월드 스케일에 맞춰 별도로 보정했습니다.

### 수정 대상

- 보스 프리팹: `Assets/JiSeon/Prefabs/Bosses/Merlin/MerlinBoss.prefab`
- 투사체 프리팹: `Assets/JiSeon/Prefabs/Projectiles/MerlinSpearProjectile.prefab`

### 최종 구현 상태

- 손에 들고 있는 `Merlin_Spear` local scale을 `1`로 설정했습니다.
- 손에 들고 있는 `Merlin_Spear`의 최종 월드 스케일은 `(1.5, 1.5, 1.5)`입니다.
- 투척용 `MerlinSpearProjectile` 내부 `Merlin_Spear` local scale을 `1.5`로 설정했습니다.
- 투척용 `MerlinSpearProjectile` 내부 `spearTipForwardOffset`을 `1.18`로 설정했습니다.
- held spear와 projectile spear의 실제 월드 크기를 동일하게 맞춰, 던지는 순간 또는 벽에 꽂힌 순간 창 크기가 갑자기 작아 보이지 않도록 했습니다.

### 검증 상태

- Unity 씬 기준 held spear local scale: `held local=(1.00, 1.00, 1.00)`
- Unity 씬 기준 held spear 월드 스케일: `held lossy=(1.50, 1.50, 1.50)`
- Unity 프리팹 기준 projectile spear local scale: `projectile local=(1.50, 1.50, 1.50)`
- Unity 프리팹 기준 projectile spear 월드 스케일: `projectile lossy=(1.50, 1.50, 1.50)`
- held / projectile 월드 스케일 비율: `1.000`
- Unity Play Mode 단일 공격 / 롱노트 차징 상태에서 held spear 월드 스케일이 `(1.5000, 1.5000, 1.5000)`으로 유지되는 것을 확인했습니다.
- Unity 콘솔 기준 에러 0개 확인

---

## 2026-07-31 - 멀린 창 회수 타이밍 / 창 찌르기 가시성 보정

### 구현 목적

롱노트 창 투척 후 다음 Boss 노트가 오기 전에 창이 최대한 빠르게 회수되도록 조정하고, 단일 노트 창 찌르기 모션에서 창이 앞으로 나가는 움직임이 더 잘 보이도록 보정했습니다.

### 수정 대상

- 스크립트: `Assets/JiSeon/Scripts/Boss/MerlinBossCombat.cs`
- 스크립트: `Assets/JiSeon/Scripts/Boss/MerlinSpearProjectile.cs`
- 스크립트: `Assets/JiSeon/Scripts/Boss/MerlinCameraShake.cs`
- 스크립트: `Assets/JiSeon/Scripts/Boss/MerlinHeldSpearPoseController.cs`
- 스크립트: `Assets/JiSeon/Scripts/Boss/BossAnimationController.cs`
- 보스 프리팹: `Assets/JiSeon/Prefabs/Bosses/Merlin/MerlinBoss.prefab`
- 투사체 프리팹: `Assets/JiSeon/Prefabs/Projectiles/MerlinSpearProjectile.prefab`

### 최종 구현 상태

롱노트 창 회수:

- `MerlinBossCombat.spearThrowSpeed`: `90`
- `MerlinBossCombat.spearReturnSpeed`: `180`
- `MerlinBossCombat.returnRecoverSeconds`: `0.1`
- `MerlinSpearProjectile.stuckSecondsBeforeReturn`: `0.18`
- `MerlinSpearProjectile.maxDistanceReturnDelaySeconds`: `0.12`
- `MerlinSpearProjectile.returnArriveDistance`: `0.15`
- `MerlinSpearProjectile.shakeCameraOnBlockingImpact`: `true`
- `MerlinSpearProjectile.blockingImpactShakeDuration`: `0.28`
- `MerlinSpearProjectile.blockingImpactShakeAmplitude`: `0.35`
- `MerlinSpearProjectile.blockingImpactShakeFrequency`: `55`
- 창 투척 중 다음 노트가 먼저 들어오면 무시하지 않고, 창 회수 직후 실행되도록 큐 처리합니다.
- 큐 로그 예시: `Queued long note charge until spear returns.`

창 찌르기 가시성:

- `BossAnimationController.thrustStartNormalizedTime`: `0.18`
- `MerlinHeldSpearPoseController.forceForwardThrustPose`: `true`
- `MerlinHeldSpearPoseController.thrustAxis`: `(1, 0.015, 0)`
- `MerlinHeldSpearPoseController.thrustForwardWorldOffset`: `0.675`
- 찌르기 상태에서는 창 축을 플레이어 방향으로 잡고, 애니메이션 진행에 따라 창을 전방으로 밀었다가 되돌립니다.

### 검증 상태

- `dotnet build DYSTOPIAN/Assembly-CSharp.csproj --no-restore`
- 결과: 경고 0개 / 오류 0개
- Unity `MerlinBoss_Test.unity` Play Mode에서 실제 Game View에 R/T 입력을 넣어 롱노트 창 투척을 확인했습니다.
- 실제 로그 기준 창 벽 고정 대기 시간: `for 0.18s`
- 실제 로그 기준 창 회수: `returning from`
- 실제 로그 기준 다음 노트 처리: `Queued long note charge until spear returns` 이후 창 회수 직후 `Long note charge started`
- 단일 창 찌르기 수동 샘플에서 `Merlin_Spear` x 위치 변화 범위가 `1.71`로 확인되었습니다.
- Play Mode 런타임 검증에서 창이 `SpearBlocker` 벽에 꽂힐 때 `MerlinCameraShake`가 Main Camera에 추가되고, 카메라 local offset이 생기는 것을 확인했습니다.

---

## 2026-07-31 - 멀린 보스 HP 바 Fill 동기화 수정

### 구현 목적

멀린 보스 HP 숫자는 감소하지만 중앙 상단의 빨간 HP 바가 숫자 비율에 맞춰 줄어들지 않는 문제를 수정했습니다.

### 수정 대상

- 스크립트: `Assets/JiSeon/Scripts/Boss/BossHud.cs`
- 스크립트: `Assets/JiSeon/Scripts/Boss/BossHealth.cs`
- 테스트 씬: `Assets/JiSeon/Scenes/MerlinBoss_Test.unity`

### 최종 구현 상태

- `BossHud`가 `BossHealth.NormalizedHealth` 값을 기준으로 HP 숫자와 HP Fill을 함께 갱신합니다.
- `Image.fillAmount`만 갱신하지 않고, `BossHpFill`의 `RectTransform.anchorMax.x`도 HP 비율에 맞춰 조정합니다.
- 빨간 HP 바는 왼쪽 기준으로 줄어들도록 `pivot.x = 0` 기준으로 처리합니다.
- `BossHealth.HealthChanged` 이벤트를 추가하여 데미지 / 회복 / 리셋처럼 HP 값이 바뀌는 모든 흐름에서 HUD가 갱신될 수 있게 했습니다.

### 검증 상태

- `dotnet build DYSTOPIAN/Assembly-CSharp.csproj --no-restore`
- 결과: 경고 0개 / 오류 0개
- Unity `MerlinBoss_Test.unity` Play Mode에서 보스에게 100 데미지를 직접 적용해 확인했습니다.
- 검증 샘플: `hp=400/500`, `text=400/500`, `fillAmount=0.800`, `anchorMaxX=0.800`
- HP가 0이 되었을 때도 `fillAmount=0.000`, `anchorMaxX=0.000`으로 확인했습니다.

---

## 2026-08-06 - 4주차 NPC 상호작용 / 대화 시스템 구현

### 구현 완료 범위

4주차 목표인 NPC 및 안정화 범위 중 NPC 독립 동작에 필요한 기본 시스템을 구현했습니다.

완료 기준:

- NPC가 플레이어 접근을 감지합니다.
- 플레이어가 상호작용 키를 누르면 대화가 시작됩니다.
- 대화 중 플레이어 조작이 제한됩니다.
- 대화 종료 시 플레이어 조작이 복구됩니다.
- 조건별 대화 분기와 튜토리얼 진행 상태를 처리할 수 있습니다.
- 대화 완료 시 다른 파트에서 연결할 수 있는 이벤트 호출 지점을 제공합니다.
- Enemy / Boss 시스템과 별개로 NPC 대화 이벤트가 독립적으로 동작합니다.

### 테스트 씬

- `Assets/JiSeon/Scenes/NPC_Test.unity`

구성 요소:

- `Main Camera`
- `Directional Light`
- 사이드뷰 테스트 맵
- `Player`
- `Rhythm System`
- `NpcDialogueManager`
- `TutorialNPC`
- `EventSystem`

`Player`와 `Rhythm System`은 `MerlinBoss_Test.unity`에서 사용하던 테스트 구성을 복사해 배치했습니다. 기존 임시 `DummyPlayer`는 NPC 테스트 씬에서 제거했습니다.

### 생성 프리팹

- NPC 대화 매니저: `Assets/JiSeon/Prefabs/NPCs/NpcDialogueManager.prefab`
- 튜토리얼 NPC: `Assets/JiSeon/Prefabs/NPCs/TutorialNPC.prefab`

`TutorialNPC.prefab`은 Synty 원본 캐릭터 프리팹을 직접 수정하지 않고, NPC 프리팹 내부에 인스턴스로 포함해 테스트용 외형으로 사용합니다.

사용한 외형 원본:

- `Assets/Synty/PolygonDungeon/Prefabs/Characters/SM_Chr_Hero_Knight_Female_01.prefab`

### 주요 구현 스크립트

- `Assets/JiSeon/Scripts/NPC/NpcInteractable.cs`
  - 플레이어 접근 감지
  - 상호작용 키 입력 처리
  - NPC 머리 위 `E : 대화` 프롬프트 표시
  - 조건에 맞는 대화 분기 선택
  - NPC가 플레이어 방향을 바라보도록 처리

- `Assets/JiSeon/Scripts/NPC/NpcDialogueManager.cs`
  - 대화 시작 / 종료 처리
  - NPC 머리 위 World Space 대화 UI 자동 생성 / 위치 갱신
  - Space / Enter / E 입력으로 다음 대사 진행
  - Escape 입력으로 대화 취소
  - 마지막 대사에서 E 입력으로 대화가 끝난 직후 같은 프레임에 대화가 다시 시작되지 않도록 처리
  - 대화 중 플레이어 조작 잠금 / 종료 후 복구
  - 대화 시작 / 종료 이벤트 제공

- `Assets/JiSeon/Scripts/NPC/NpcDialogueData.cs`
  - 대사 라인 데이터
  - 대화 분기 데이터
  - Flag / TutorialStep 기반 조건 검사
  - 대화 완료 시 Flag 변경, TutorialStep 변경, UnityEvent 호출 처리

- `Assets/JiSeon/Scripts/NPC/NpcDialogueState.cs`
  - NPC 대화용 전역 상태 저장
  - 문자열 Flag 저장
  - 튜토리얼 진행도 저장
  - 상태 변경 이벤트 제공

- `Assets/JiSeon/Scripts/NPC/NpcPlayerControlLock.cs`
  - 대화 중 플레이어 조작 제한
  - 원본 플레이어 스크립트를 수정하지 않고 외부에서 컴포넌트를 임시 비활성화
  - 현재 기본 비활성화 대상:
    - `PlayerController`
    - `PlayerRhythmAttackBridge`
    - `DummyPlayerController`
    - `DummyPlayerAttack`

- `Assets/JiSeon/Scripts/NPC/NpcDialogueEventBridge.cs`
  - Inspector / UnityEvent에서 호출 가능한 NPC 이벤트 브릿지
  - Flag 설정, 튜토리얼 단계 변경, 디버그 이벤트 로그 호출 가능

- `Assets/JiSeon/Scripts/Editor/NpcTestAssetBuilder.cs`
  - NPC 프리팹 / 테스트 씬 자동 생성용 에디터 빌더
  - 메뉴 경로: `Dystopian/NPC/Rebuild NPC Test Assets`
  - `NPC_Test.unity` 재생성 시 `MerlinBoss_Test.unity`의 `Player`와 `Rhythm System`을 함께 복사합니다.
  - 보스 테스트 씬에서 Player 구성을 찾지 못할 때만 `DummyPlayer`를 fallback으로 생성합니다.

### TutorialNPC 현재 대화 분기

`TutorialNPC.prefab`에는 조건별 대화 테스트를 위해 3개 분기가 들어 있습니다.

| 분기 | 조건 | 완료 결과 |
|---|---|---|
| `first_talk` | `TutorialStep <= 0` | `tutorial_npc_met = true`, `TutorialStep = 1` |
| `tutorial_step_1_rhythm_hint` | `tutorial_npc_met = true`, `TutorialStep = 1` | `TutorialStep` 1 증가 |
| `tutorial_step_2_repeat` | `TutorialStep >= 2` | 반복 안내 대화 |

분기 선택 방식:

- `NpcInteractable`에 들어 있는 대화 분기 배열을 위에서부터 검사합니다.
- 조건을 처음 만족한 분기를 실행합니다.
- 구체적인 조건 분기를 위쪽에 두고, 기본 대화를 아래쪽에 두는 방식으로 사용합니다.

### 다른 파트 연결용 문서

- `Assets/JiSeon/NPC_Integration_Guide.md`

문서에 정리한 내용:

- 씬에 배치해야 하는 NPC 프리팹
- NPC 대화 매니저 사용 방식
- 플레이어 쪽 요구사항
- 조건별 대화 구조
- 다른 파트에서 호출 가능한 API
- UnityEvent에서 호출 가능한 이벤트 브릿지 메서드
- 현재 검증 상태

### 검증 상태

빌드:

- `dotnet build DYSTOPIAN/Assembly-CSharp.csproj`
- 결과: 경고 0개 / 오류 0개
- `dotnet build DYSTOPIAN/Assembly-CSharp-Editor.csproj`
- 결과: 경고 0개 / 오류 0개

Unity:

- `NPC_Test.unity` 생성 확인
- `NPC_Test.unity`에 보스 테스트 씬 기준 `Player` 배치 확인
- `NPC_Test.unity`에 보스 테스트 씬 기준 `Rhythm System` 배치 확인
- 기존 임시 `DummyPlayer`가 제거된 상태를 확인했습니다.
- `TutorialNPC.prefab` 생성 확인
- `NpcDialogueManager.prefab` 생성 확인
- Play Mode에서 플레이어가 NPC 범위 안에 있을 때 프롬프트가 활성화되는 것을 확인했습니다.
- NPC 대화 시작 시 `NpcDialogueManager.IsDialogueActive = true`가 되는 것을 확인했습니다.
- 마지막 대사 종료 직후 같은 프레임에 NPC 상호작용이 다시 실행되지 않는 것을 확인했습니다.
- 대화 시작 시 `PlayerController.enabled = false`로 플레이어 조작이 잠기는 것을 확인했습니다.
- 대화 종료 후 `PlayerController.enabled = true`로 플레이어 조작이 복구되는 것을 확인했습니다.
- 첫 대화 완료 후 `tutorial_npc_met = true`, `TutorialStep = 1`이 되는 것을 확인했습니다.
- 두 번째 대화 완료 후 `TutorialStep = 2`가 되는 것을 확인했습니다.
- 세 번째 대화부터 `tutorial_step_2_repeat` 분기로 진입하는 것을 확인했습니다.
- Unity 콘솔 기준 에러 0개를 확인했습니다.

---

## 2026-08-12 - NPC 머리 위 대사 UI 적용

### 구현 완료 범위

NPC 대화 UI를 화면 하단 고정 UI가 아니라, 현재 대화 중인 NPC 머리 위에 표시되는 World Space UI 방식으로 정리했습니다.

완료 기준:

- 플레이어가 NPC와 대화를 시작하면 대화창이 NPC 머리 위에 표시됩니다.
- 대화 중 NPC가 움직이거나 카메라 기준이 바뀌어도 대화창이 NPC 머리 위 위치를 따라갑니다.
- 대화창은 Main Camera를 바라보도록 갱신됩니다.
- 마지막 대사 종료 또는 Escape 취소 시 대화창이 닫히고 플레이어 조작이 복구됩니다.

### 수정 스크립트

- `Assets/JiSeon/Scripts/NPC/NpcInteractable.cs`
  - `dialogueAnchor` / `dialogueAnchorOffset` 기준으로 대화창 위치를 제공
  - 기본 대화창 위치: NPC 기준 `(0, 2.75, 0)`
  - Scene View에서 선택 시 대화 UI 앵커 위치를 Gizmo로 확인 가능

- `Assets/JiSeon/Scripts/NPC/NpcDialogueManager.cs`
  - 런타임 자동 생성 대화 UI를 `Screen Space Overlay`가 아닌 `World Space` Canvas로 생성
  - 기본 패널 크기: `560 x 220`
  - 기본 월드 캔버스 스케일: `0.0085`
  - 이름 폰트 크기: `24`
  - 본문 폰트 크기: `28`
  - 본문 3줄 기준으로 NPC 이름 영역과 겹치지 않도록 레이아웃 분리
  - 대화 중 매 프레임 현재 NPC의 `DialogueAnchorPosition`으로 위치 갱신
  - 카메라와 겹쳐 보이지 않도록 카메라 방향으로 `0.05`만큼 보정
  - 대화창이 Main Camera를 바라보도록 회전 갱신
  - 개구리 말풍선 느낌을 위해 작은 꼬리 UI 포함

### 현재 동작

- `TutorialNPC` 근처에서 `E`를 누르면 NPC 머리 위에 대화창이 뜹니다.
- `Space`, `Enter`, `E`로 다음 대사를 넘길 수 있습니다.
- 마지막 대사 이후 대화창이 꺼지고 플레이어 조작이 복구됩니다.
- 마지막 대사 종료 입력이 같은 프레임에 다시 상호작용으로 처리되지 않도록 방지되어 있습니다.

### 검증 상태

- Unity `NPC_Test.unity` Play Mode에서 시작 / 종료 흐름을 확인했습니다.
- 검증 샘플:
  - 대화 시작: `started=True`
  - World Space Canvas 위치: NPC 앵커 `(1.25, 2.75, 0.00)` 기준 `(1.24, 2.75, -0.05)`
  - 패널 크기: `560 x 220`
  - 3줄 대사 샘플 기준 NPC 이름 / 본문 영역 겹침 여부: `overlaps=False`
  - 대화 종료 후 상태: `activeAfterEnd=False`
  - 대화 종료 후 UI: `canvasActive=False`, `alpha=0.00`
  - 대화 종료 후 플레이어 조작 잠금: `playerLocked=False`
  - 같은 프레임 재상호작용 방지: `sameFrameRestartAttempt=False`
- Unity 콘솔 기준 에러 0개를 확인했습니다.

---

## 2026-08-12 - 적 / 보스 애니메이션 속도 상향

### 구현 완료 범위

Enemy와 Merlin Boss의 애니메이션 재생 속도를 전반적으로 빠르게 조정했습니다.

### 수정 대상

- 스크립트: `Assets/JiSeon/Scripts/Enemy/EnemyAnimationController.cs`
- 스크립트: `Assets/JiSeon/Scripts/Boss/BossAnimationController.cs`
- 근거리 적 프리팹: `Assets/JiSeon/Prefabs/Enemies/ArmoredGuard_Melee.prefab`
- 원거리 적 프리팹: `Assets/JiSeon/Prefabs/Enemies/ArmoredGuard_Ranged.prefab`
- 보스 프리팹: `Assets/JiSeon/Prefabs/Bosses/Merlin/MerlinBoss.prefab`

### Enemy 애니메이션 현재 값

`EnemyAnimationController`에 상태별 재생 속도 필드를 추가했습니다.

- `normalSpeed`: `1.2`
- `attackSpeed`: `1.8`
- `hitSpeed`: `1.4`
- `turnSpeed`: `1.3`
- `deathSpeed`: `1.15`

적 공격 모션이 빨라진 만큼 액션 잠금 시간도 함께 줄였습니다.

- `singleAttackLockSeconds`: `0.85`
- `chargedAttackLockSeconds`: `0.95`
- `turnLockSeconds`: `0.27`
- `hitLockSeconds`: `0.25`

적용 프리팹:

- `ArmoredGuard_Melee`
- `ArmoredGuard_Ranged`

### Merlin Boss 애니메이션 현재 값

`BossAnimationController`의 재생 속도 값을 상향했습니다.

- `normalSpeed`: `1.2`
- `attackSpeed`: `1.8`
- `hitSpeed`: `1.4`

보스 패턴 판정 시간과 리듬 이벤트 처리 구조는 변경하지 않고, 시각 애니메이션 재생 속도만 빠르게 조정했습니다.

### 검증 상태

- `ArmoredGuard_Melee.prefab`에 Enemy 속도 값 저장 확인
- `ArmoredGuard_Ranged.prefab`에 Enemy 속도 값 저장 확인
- `MerlinBoss.prefab`에 Boss 속도 값 저장 확인
- Unity 콘솔 기준 에러 0개 확인

---

## 현재 테스트 방법

### Enemy 테스트

테스트 씬:

- `Assets/JiSeon/Scenes/EnemyBossNPC_Test.unity`

기본 흐름:

1. 씬을 실행합니다.
2. 플레이어를 방향키로 움직여 경비병 감지 범위에 들어갑니다.
3. 적 머리 위 STATE가 `Chase`로 바뀌는지 확인합니다.
4. `R`로 리듬 UI를 표시합니다.
5. `T`로 리듬 차트를 시작합니다.
6. 오른쪽 리듬 UI의 Enemy 노트가 판정선에 도달하면 적이 공격하는지 확인합니다.

### Boss 테스트

테스트 씬:

- `Assets/JiSeon/Scenes/MerlinBoss_Test.unity`

기본 흐름:

1. 씬을 실행합니다.
2. `R`로 리듬 UI를 표시합니다.
3. `T`로 리듬 차트를 시작합니다.
4. 오른쪽 리듬 UI의 Boss 노트가 판정선에 도달하면 멀린이 패턴을 실행하는지 확인합니다.
5. 단일 노트는 `창 찌르기 -> 창 휘두르기` 순서로 반복되는지 확인합니다.
6. 롱 노트 시작 시 차징 자세를 잡고, 롱 노트 종료 시 창을 던지는지 확인합니다.
7. 창이 일직선으로 날아가는지 확인합니다.
8. 창이 플레이어를 관통하면서 피해를 주고, 즉시 회수되지 않는지 확인합니다.
9. 창이 `MerlinSpearTestWall_Left`에 닿으면 벽에 꽂혔다가 자동으로 빠르게 회수되는지 확인합니다.
10. 창 투척 중 다음 단일 노트가 가까이 붙어 있어도 창 투척 모션 / 투사체가 캔슬되지 않는지 확인합니다.
11. 플레이어 공격 입력으로 보스 HP가 감소하는지 확인합니다.

### NPC 테스트

테스트 씬:

- `Assets/JiSeon/Scenes/NPC_Test.unity`

기본 흐름:

1. 씬을 실행합니다.
2. 플레이어를 방향키로 움직여 `TutorialNPC` 근처로 이동합니다.
3. NPC 머리 위에 `E : 대화` 프롬프트가 표시되는지 확인합니다.
4. `E`를 눌러 대화를 시작합니다.
5. NPC 머리 위에 대화창이 표시되는지 확인합니다.
6. 대화 중 플레이어가 움직이지 않는지 확인합니다.
7. `Space`, `Enter`, 또는 `E`로 다음 대사를 넘깁니다.
8. 마지막 대사 이후 대화창이 닫히고 플레이어 조작이 복구되는지 확인합니다.
9. 다시 말을 걸었을 때 조건별 대화가 다음 분기로 넘어가는지 확인합니다.

### 입력

| 입력 | 동작 |
|---|---|
| LeftArrow / RightArrow | 플레이어 좌우 이동 |
| UpArrow | 플레이어 점프 |
| A | 플레이어 단일 노트 입력 |
| D 누름 / 뗌 | 플레이어 롱 노트 시작 / 종료 입력 |
| E | NPC 대화 시작 / 다음 대사 |
| Space / Enter | NPC 다음 대사 |
| Q | NPC 대화 취소 |
| Escape | 대화창을 유지한 채 일시정지 |
| R | 리듬 UI 표시 / 숨김 |
| T | 리듬 차트 시작 / 정지 |

---

## 다른 파트와의 연결 상태

현재 테스트를 위해 `PlayerTest` 씬의 주요 오브젝트를 `EnemyBossNPC_Test.unity`와 `MerlinBoss_Test.unity`에 복사해 사용합니다.

참조 중인 다른 파트 요소:

- `Assets/DongJun/Scripts/Rhythm Scripts/RhythmSystem.cs`
- `Assets/DongJun/Scripts/Player Scripts/PlayerHealth.cs`
- `Assets/DongJun/Scripts/Player Scripts/PlayerController.cs`
- `Assets/DongJun/Scripts/Player Scripts/PlayerRhythmAttackBridge.cs`

연결 방식:

- 원본 Player / Rhythm 스크립트는 직접 수정하지 않습니다.
- Enemy / Boss 쪽에서 필요한 연결은 JiSeon 폴더의 Bridge / Adapter 스크립트로 처리합니다.
- NPC는 원본 Player / UI 스크립트를 직접 수정하지 않고, `NpcDialogueManager`와 `NpcPlayerControlLock`을 통해 독립적으로 동작합니다.
- 다른 파트 코드가 아직 안정화되지 않은 상황을 고려해, Enemy / Boss / NPC 자체 기능은 최대한 독립적으로 유지합니다.

---

## 이후 참고 사항

- 실제 스테이지 씬에 Enemy 또는 Boss를 배치할 때는 해당 씬에 `RhythmSystem`이 있어야 합니다.
- 실제 플레이어 오브젝트의 레이어가 `Player`가 아니면 Enemy / Boss의 `targetMask`를 프로젝트 기준에 맞게 조정해야 합니다.
- 실제 UI가 준비되면 `EnemyDebugOverlay`의 임시 STATE / HP 표시는 교체하거나 비활성화하면 됩니다.
- 실제 멀린 전용 캐릭터 프리팹이 완성되면 `MerlinBoss.prefab`의 `Merlin_TempVisual`을 교체하면 됩니다.
- 멀린 실제 캐릭터 프리팹으로 교체할 경우 `MerlinHeldSpearPoseController`의 손 위치 보정 값은 새 리그 기준으로 다시 확인해야 합니다.
- 실제 UI 파트의 대화창이 완성되면 `NpcDialogueManager`의 임시 UI 참조를 정식 UI로 교체하면 됩니다.
- NPC 머리 위 대화창 위치가 캐릭터별로 맞지 않으면 `NpcInteractable.dialogueAnchor` 또는 `dialogueAnchorOffset`을 조정하면 됩니다.
