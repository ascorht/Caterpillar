# 애벌레 하강 프로토타입 설계

## 조작
- A / D: 이동. 실에 매달리면 해당 방향으로 진자 가속.
- Space: 발판에서 점프.
- 발판에 선 상태에서 마우스 왼쪽 버튼을 길게 누르면 현재 발판 위치에 실을 고정하고 아래로 방출한다. 마우스 위치는 사용하지 않는다.
- 왼쪽 버튼을 놓거나 스태미나가 모두 소진되면 실에서 떨어진다. 이때의 속도로 날아간다.
- 왼쪽 버튼을 유지한 채 오른쪽 버튼을 누르고 있는 동안 실을 빠르게 회수한다. 오른쪽 버튼을 놓으면 회수한 길이를 유지하며, 다시 누르면 회수한다. 다른 발판이 경로를 막으면 회수가 중단된다. 왼쪽 버튼을 놓거나 스태미나가 소진되면 회수 중에도 실에서 떨어진다.
- R: 다시 시작. 체력이 0이면 실패, 맨 아래 지면에 착지하면 클리어.

## 플레이어 기본 스탯
| 항목 | 기본값 | 설명 |
|---|---:|---|
| 최대 체력 / 스태미나 | 100 / 100 | 장애물과 낙하 피해로 체력이 감소 |
| 이동 속도 | 5 | 초당 유닛 |
| 점프 높이 / 중력 | 2.5 / 20 | 점프 초기 속도는 `sqrt(2 × 중력 × 높이)`로 산출 |
| 안전 착지 속도 / 피해량 | 12 / 초과 속도당 5 | 착지 시 아래 방향 속도 기준 |
| 최대 실 길이 / 방출 속도 / 회수 속도 | 18 / 4 / 12 | 유닛, 유닛/초, 유닛/초 |
| 최대 진자 각도 | 75도 | 수직 아래 방향 기준 양쪽 |
| 진자 가속 / 감쇠 / 최대 속도 | 15 / 0.15 / 12 | 입력에 의한 접선 가속, 초당 감쇠율, 속도 제한 |
| 실 유지 소모 / 지상 회복 | 8 / 15 | 스태미나/초. 회수가 실제 진행되는 동안에는 소모하지 않으며 발판에 막혀 매달려 있으면 소모 |
| 장애물 피해 / 재피해 간격 | 20 / 1초 | 장애물에 닿은 동안 적용 |

진자 가속·감쇠·최대 속도와 스태미나 소모·회복, 회수 속도를 추가했다. 실전 플레이 전 초기 조정값이며, 42단으로 구성한 코스의 약 5분 플레이 목표는 실측 및 난이도 조정이 필요하다. 공중 이동 가속은 4, 지상 가속은 40으로 하여 실 해제 직후의 속도가 즉시 사라지지 않는다.

## 클래스 다이어그램
아래는 구현과 동일한 주요 필드·속성·메서드다. Unity 이벤트 메서드도 포함한다. `PlayerStats`는 각 플레이어 인스턴스의 기본값을 보유한다.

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
 -bool beginRequested, held, retractHeld, holdLength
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
PlayerController --> PlayerStats
PlayerVisualAnimator --> PlayerController
PlayerVisualAnimator --> SilkController
PlayerController --> SilkController
SilkController --> PlayerController
Hazard --> PlayerController
GameSession --> PlayerController
GameSession --> GameState
CameraFollow --> PlayerController
PrototypeHUD --> GameSession
PrototypeHUD --> PlayerController
PrototypeHUD --> SilkController
```

## 실행 방법
Unity 6000.3.9f1에서 `Assets/Scenes/SampleScene.unity`를 열고 Play를 누른다. 플레이어, 플레이어의 물리·실 컴포넌트, 게임 관리자, 카메라는 씬에 미리 배치되어 있으며 Inspector에서 확인할 수 있다. 발판과 장애물만 플레이 시작 시 생성되고 빌드 씬에도 같은 초기화가 적용된다. 플레이어 스탯은 Caterpillar의 PlayerController에서 조정한다. 플레이어는 기존 Player 프리팹의 스킨 메시를 사용한다. PlayerVisualAnimator가 원본 본의 기준 자세를 보존하면서 연속된 본 7개와 시각 루트에 이동·점프 상승·낙하·매달림 포즈를 절차적으로 적용한다. 본 역할과 모델 정면은 실제 플레이 화면 확인 후 조정이 필요하다. 물리 충돌과 움직임은 기존 2D 물리를 사용하며 발판은 Unity 큐브로 생성한다.







## 실 시각 기준점 조정
`SampleScene`의 `Caterpillar > Player > Silk Emission Point (adjust to mouth)`를 선택해 로컬 위치를 조절한다. 화면에서 기존 +Z 기준점이 꼬리에 붙는 것을 확인해 기준점을 반대편 -Z로 옮겼다. 정확한 입 좌표는 실제 플레이 화면에서 미세 조정해야 한다. `PlayerVisualAnimator`의 `Model Length Axis`는 모델의 로컬 길이 방향과 입을 향하는 부호를 조절한다. 실이 연결된 동안 시각 모델은 대기 포즈를 유지하며 실 방향에 정렬된다. 입 기준점이 고정점에 매우 가까워 방향이 불안정할 때는 마지막 안정 자세를 유지하고, 충분히 멀어지면 점진적으로 정렬한다. 선의 끝점만 기준점으로 옮기므로 진자 물리의 고정점과 충돌체는 그대로다.


