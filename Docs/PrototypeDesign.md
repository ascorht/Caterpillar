# 애벌레 하강 프로토타입 설계

## 조작

- A / D: 이동. 실에 매달리면 해당 방향으로 진자 가속.
- Space: 발판에서 점프.
- 발판에서 왼쪽 버튼을 누르고 있으면 그 자리에서 실이 풀리며 하강한다. 오른쪽 버튼을 먼저 누른 경우에는 왼쪽 버튼을 유지한 채 오른쪽 버튼을 떼는 순간 발판과 스태미나 조건을 확인하고 방출을 시작한다.
- 왼쪽 버튼을 놓거나 스태미나가 모두 소진되면 실에서 떨어진다. 이때의 속도로 날아간다.
- 왼쪽 버튼을 유지한 채 오른쪽 버튼을 누르면 실이 감기고, 오른쪽 버튼만 놓으면 현재 길이에서 다시 풀린다. 회수 경로가 다른 발판에 막히면 현재 길이로 매달린다. 출발점까지 전부 감으면 연결이 끝나며 다음 방출은 새 왼쪽 클릭으로 시작한다.
- R을 누르면 씬을 다시 시작한다. 맨 아래 지면에 착지하면 클리어하며 체력이 바닥나거나 지면 아래로 15유닛 넘게 떨어지면 실패한다.

## SampleScene 플레이어 스탯

플레이에 적용되는 값은 `Caterpillar`의 **Player Controller → Stats**에 저장된다.

| 항목 | 씬 적용값 | 설명 |
|---|---:|---|
| 최대 체력 / 스태미나 | 100 / 100 | 장애물과 낙하 피해로 체력이 감소 |
| 이동 속도 | 5 | 초당 유닛 |
| 점프 높이 / 중력 | 2.5 / 20 | 점프 초기 속도는 `sqrt(2 × 중력 × 높이)`로 산출 |
| 안전 착지 속도 / 피해량 | 12 / 초과 속도당 5 | 착지 시 아래 방향 속도 기준 |
| 최대 실 길이 / 방출 속도 / 회수 속도 | 8 / 4 / 9 | 최대 8유닛, 초당 4유닛 방출, 초당 9유닛 회수. 새 `PlayerStats`의 코드 초기값은 각각 18 / 4 / 12 |
| 최대 진자 각도 | 75도 | 수직 아래 방향 기준 양쪽 |
| 진자 가속 / 감쇠 / 최대 속도 | 15 / 0.15 / 12 | 입력에 의한 접선 가속, 초당 감쇠율, 속도 제한 |
| 실 유지 소모 / 지상 회복 | 8 / 15 | 방출·매달림 중 초당 8 소모, 지상에서 초당 15 회복. 느슨한 실을 포함해 감는 동안 소모는 0이며, 회수가 막히면 매달림 소모가 적용된다. |
| 장애물 피해 / 재피해 간격 | 20 / 1초 | 장애물에 닿은 동안 적용 |

공중 이동 가속은 4, 지상 가속은 40유닛/초²다. 실을 놓은 직후에는 공중 가속이 적용되어 진자 속도를 이어받는다.

## 클래스 다이어그램

`PrototypeBootstrap.Awake()`가 씬의 플레이어·실·세션·HUD를 초기화하고 카메라 대상을 지정한 뒤 맵 생성을 호출한다. 실 입력은 `SilkController.Update()`에서 읽고, 길이와 진자 운동은 `FixedUpdate()`에서 계산한다. 그 프레임의 모델 자세가 결정된 뒤 `LateUpdate()`에서 실 끝점을 입 기준점에 맞춘다.

```mermaid
classDiagram
class PlayerStats {
 +float maxHealth, maxStamina
 +float moveSpeed, jumpHeight, gravity
 +float safeLandingSpeed, fallDamagePerSpeed
 +float maxSilkLength, silkExtendSpeed, silkRetractSpeed
 +float maxSwingAngle, swingAcceleration, swingDamping, maxSwingSpeed
 +float staminaDrain, staminaRecovery, hazardDamage, damageCooldown
 +float JumpSpeed
}
class PrototypeBootstrap {
 -LevelGenerator generator
 -GameSession session
 -PlayerController player
 -SilkController silk
 -PrototypeHUD hud
 -CameraFollow cameraFollow
 -Awake()
}
class LevelGenerator {
 +int PlatformLayer, HazardLayer, LevelCount
 +float LevelSpacing, GroundY
 -Material branchMaterial, hazardMaterial
 +GenerateLevel()
 -CreateBranch(name, x, y, width, height)
 -CreateHazard(x, y, index)
 +MakeMaterial(color) Material
 +CreateCube(name, position, scale, color, material) GameObject
}
class PlayerController {
 -PlayerStats stats
 +PlayerStats Stats
 +Rigidbody2D Body
 +BoxCollider2D Collider
 +float Health, Stamina, Horizontal
 +bool Grounded, IsPlaying
 +Collider2D Ground
 -GameSession session
 -SilkController silk
 -float lastDamageTime, lastVerticalSpeed
 -bool jumpRequested
 +Initialize(owner)
 +SetSilk(controller)
 -Update()
 -FixedUpdate()
 +ConsumeStamina(amount) bool
 -HandleLanding(impactSpeed)
 +ApplyDamage(amount, useCooldown)
}
class SilkController {
 +bool Attached, Retracting
 +float Length
 +Vector2 Anchor
 -Transform silkEmissionPoint
 -PlayerController player
 -Vector2 anchor
 -Collider2D source, ignoredSource
 -LineRenderer line
 -bool beginRequested, held, retractHeld
 +Initialize(owner)
 -Update()
 -LateUpdate()
 -FixedUpdate()
 -BeginSilk()
 -UpdateSilk()
 -RetractSilk() bool
 -ReleaseSilk()
 -RestoreIgnoredWhenClear()
}
class PlayerVisualAnimator {
 -Transform visualRoot, silkEmissionPoint
 -Vector3 modelLengthAxis
 -PlayerController player
 -SilkController silk
 -Transform[] bones
 -Quaternion[] restRotations
 -Quaternion restRotation, silkPoseRotation
 -bool wasHanging
 -Vector3 restScale, restPosition
 -float phase, facing
 -Awake()
 -LateUpdate()
}
class Hazard {
 -OnTriggerStay2D(other)
}
class GameSession {
 +GameState State
 +float ElapsedTime, GroundY
 -PlayerController player
 +Initialize(value, groundY)
 -Update()
 +Win()
 +Lose()
 +Restart()
}
class GameState {
 <<enumeration>>
 Playing
 Won
 Lost
}
class CameraFollow {
 +Transform target
 -LateUpdate()
}
class PrototypeHUD {
 -GameSession session
 -PlayerController player
 -SilkController silk
 +Initialize(s, p, thread)
 -OnGUI()
}
PrototypeBootstrap --> LevelGenerator
PrototypeBootstrap --> PlayerController
PrototypeBootstrap --> GameSession
PrototypeBootstrap --> SilkController
PrototypeBootstrap --> PrototypeHUD
PrototypeBootstrap --> CameraFollow
LevelGenerator ..> Hazard : CreateHazard()
PlayerController *-- PlayerStats : stats
PlayerController --> GameSession : Lose()
PlayerVisualAnimator --> PlayerController
PlayerVisualAnimator --> SilkController
PlayerController --> SilkController
SilkController --> PlayerController
Hazard --> PlayerController
GameSession --> PlayerController
GameSession --> GameState
CameraFollow --> Transform : target
PrototypeHUD --> GameSession
PrototypeHUD --> PlayerController
PrototypeHUD --> SilkController
```

## 실 조작 상태 전이

왼쪽 버튼을 계속 누른 채 실 길이를 조절하는 흐름이다. 최대 길이에 도달하면 길이를 유지한 채 진자 운동을 계속한다.

```mermaid
stateDiagram-v2
    state "연결 해제" as Free
    state "방출·매달림" as Extend
    state "회수" as Reel
    state "회수가 막혀 매달림" as Blocked
    [*] --> Free
    Free --> Extend : 발판에서 왼쪽 클릭, 오른쪽 버튼 해제, 스태미나 있음
    Extend --> Reel : 오른쪽 버튼 누름
    Reel --> Extend : 오른쪽 버튼 뗌
    Reel --> Blocked : 다른 발판이 회수 경로를 막음
    Blocked --> Reel : 오른쪽 유지 중 경로가 열림
    Blocked --> Extend : 오른쪽 버튼 뗌
    Extend --> Free : 왼쪽 해제 또는 스태미나 소진
    Blocked --> Free : 왼쪽 해제 또는 스태미나 소진
    Reel --> Free : 출발점 도착 또는 왼쪽 해제
```

## 실행과 코스

Unity 6000.3.9f1에서 [SampleScene](../Assets/Scenes/SampleScene.unity)을 열고 Play를 누른다. 플레이어와 물리·실 컴포넌트, 게임 관리자, 카메라는 씬에 미리 배치되어 있다. 시작 시 나무 배경, 출발 발판, 6유닛 간격의 가지 42단, 가시 13개, 지면(`y = -258`)이 생성된다. 코스의 목표 플레이 시간은 약 5분이며 완주 시간은 아직 실측하지 않았다.

## 플레이어 모델과 입 기준점

`Caterpillar`는 2D 물리와 조작을 담당한다. 자식 `Player`는 스킨 메시 프리팹이다. [PlayerVisualAnimator](../Assets/Scripts/PlayerVisualAnimator.cs)는 지상 이동, 점프 상승, 낙하에 따라 시각 루트와 `bone_5`~`bone_11`의 자세를 바꾼다. 실이 연결되면 대기 동작을 사용하고 머리 방향(모델 로컬 `-Z`)을 실의 고정점 쪽으로 돌린다. 실이 짧아 방향을 정하기 어려운 구간에서는 직전 자세를 유지한다.

실의 화면상 끝점은 **Caterpillar → Player → Silk Emission Point (adjust to mouth)**에서 조절한다. 씬에 저장된 로컬 위치는 `(0, 0.4, -0.55)`다. 물리 고정점은 실을 시작한 순간의 플레이어 강체 위치다. 입 표면과 선의 정확한 일치는 플레이 화면에서 확인해야 한다.

## 검증 범위

- Unity 6000.3.9f1에서 패키지 임포트와 스크립트 컴파일을 확인했다. 플레이 모드에서 플레이어 착지, 장애물 13개와 지면 생성, 씬 재시작 후 재착지를 확인했다.
- 같은 씬의 플레이 모드 입력 검사에서 좌클릭 시작 요청 취소, 우클릭 중 신규 방출 억제, 우클릭 해제 후 방출 시작, 두 차례의 회수·재방출, 회수 중 좌클릭 해제를 확인했다. 길이 변화는 씬의 방출·회수 속도를 기준으로 검사했다.
