# 단계 대상 설계 (hoon)

기준: `docs/아케인 서클 (가제) 기획서.md` 4.3·4.4·4.7·4.12절 (요약본 `docs/GameDesign.md`). 수치는 기획서 기준이며 바뀌면 이 문서도 고친다.

## 1. 범위
파괴의 방 정면에 대상을 하나씩 생성하고, 피해를 받아 부서지면 재생성한다. 처치 수에 따라 체력이 오르고, 최고 단계에서 정해진 횟수를 파괴하면 보스가 나오며, 보스를 잡으면 다음 단계가 해금된다. 약점 지점과 희귀(황금) 대상도 여기서 다룬다.

## 2. 데이터 (ScriptableObject, id 기반)
**`StageData`**
| 필드 | 기본값 / 설명 |
|---|---|
| `id`, `displayName`, `sizeText` | 식별·표시. 저장은 `id`로 참조 |
| `targetPrefab` | 대상 프리팹 (절차 생성은 나중에) |
| `baseHp` | `10 × 15^순번` |
| `hpGrowthPerKill` | 0.08 |
| `essenceMul` | 정수 배율 |
| `goldPerKill` | `1.5^순번` |
| `economyScale` | `1.6^순번` (상점 가격·슬롯머신 골드 배율) |
| `killsToBoss`, `bossHpMul`, `bossTime`, `bossReward` | 보스 수치. 0이면 공용 기본값 |
| `rareChance`, `rareHpMul`, `rareReward` | 희귀 수치. 0이면 공용 기본값 |

**`StageDatabase`**: `StageData` 목록. 순서 = 단계 순번. 추가·삭제·재정렬은 이 목록만 고친다.

**`GameBalance`** (공용 설정 SO): 보스·희귀 기본값.
| 필드 | 기본값 |
|---|---|
| `killsToBoss` | 10 |
| `bossHpMul` / `bossTime` / `bossReward` | ×12 / 30초 / ×20 |
| `rareChance` / `rareHpMul` / `rareReward` | 4% / ×3 / ×15 |
| `rareTime` | 15초 |
| `bossSizeMul` | ×1.5 |

## 3. 규칙
- **체력**: `baseHp × (1 + hpGrowthPerKill × 그 단계 처치 수)`. 희귀는 `× rareHpMul`, 보스는 `× bossHpMul`
- **재생성**: 파괴 0.7초 뒤 같은 단계 대상 생성
- **정수**: `일반 최대 체력 × 0.5 × (1 + 0.5 × 순번) × essenceMul`. 희귀·보스는 이 값에 `rareReward`·`bossReward`를 곱한다 (희귀·보스 체력으로 계산하지 않음)
- **골드**: `goldPerKill`. 희귀·보스는 `× rareReward`·`× bossReward`
- **보스**: 최고 단계에서 `killsToBoss`회 파괴 시 등장. 크기 ×1.5, 제한 시간 `bossTime + 보스 추가 시간(플레이어 스탯)`
  - 처치: 다음 단계 해금 후 **자동 이동**, 그 단계 처치 수는 **유지**, 슬롯 티켓 1장
  - 실패: 자동 재등장 없음, B로 재도전
  - 최고 단계가 아니면 처치 수와 관계없이 보스가 나오지 않는다
- **희귀(황금)**: 확률 `rareChance + 특별 대상 출현 확률(플레이어 스탯)`, 15초 제한, 처치 시 슬롯 티켓 1장
- **약점 지점**: 3~5초마다 2.5초 표시. 클릭 시 약점 폭발(주문력 × 16) + 최대 마나 30% 회복. 자동 스킬은 노리지 않음
- **단계 변경**: 파괴의 방에서 Q/E로 해금된 단계 사이 이동, 오두막 이동 마법진에서 해금한 단계를 골라 입장
- **해금 조건**: 이전 단계 보스 처치 (기획서의 `unlockCondition`은 다른 조건이 생길 때 추가)
- **저장**: 단계별 처치 수는 `id → 처치 수` 사전, 해금은 해금한 단계 `id` 목록. DB에 없는 id는 무시하고 새 단계는 처치 0

## 4. 런타임 구성 (안)
`Assets/02_Scripts/hoon/Stage/`
| 클래스 | 역할 |
|---|---|
| `StageData`, `StageDatabase`, `GameBalance` | SO 데이터 |
| `StageProgress` | 순수 클래스: 현재 단계, 해금 단계, 단계별 처치 수, 체력·보상 계산, 보스 등장·희귀 판정 (EditMode 테스트 대상). 플레이어 스탯 보정값은 인자로 받는다 |
| `DestructibleTarget` | MonoBehaviour, `IDamageable`·`ITargetable` 구현: 체력, 피해 받기, 파괴 이벤트 (biotite `TrainingDummy` 참고) |
| `TargetSpawner` | 대상 생성·0.7초 재생성, 희귀·보스 제한 시간 |
| `WeakPoint` | 약점 표시 주기, 클릭 판정 |

계산 로직은 `StageProgress`에 모아 `/hoon-tdd-cycle`로 먼저 만들고, MonoBehaviour는 얇게 둔다.

## 5. biotite 코드 연동
| 필요 | 사용할 것 | 상태 |
|---|---|---|
| 정수·골드 지급 | `Managers.Player.Currency.Add(ECurrencyType, double)` | 있음 |
| 슬롯 티켓 지급 | `ECurrencyType`에 티켓 추가 필요 | **biotite 요청** |
| 희귀 확률·보스 시간 보정 | `EStatType`에 특별 대상 출현 확률·보스 추가 시간 추가 필요 | **biotite 요청** |
| 피해 받기·계산 | `Combat.IDamageable.TakeDamage(DamageContext)`, `DamageCalculator` | 있음 |
| 스킬이 대상을 찾기 | `Combat.ITargetable.TargetPoint`, `TargetRadar` | 있음 |
| 피해 숫자 | `DamageTextSpawner` | 있음 |
| 이벤트 (파괴, 보스 등장·실패, 해금) | `Managers.Event.Publish<T>(struct)` | 있음 |
| 클릭 입력 | `InputController.OnUse` | 있음 |
| Q/E/B/R 입력 | `InputController`에 이벤트 추가 필요 | **biotite 요청** |
| 오두막 ↔ 파괴의 방 | `BattleZone` | 있음 |

## 6. 미결 사항
- 단계 이름·구성 (8단계 외 추가 단계)
- 단계 체력 배율(15배)과 노드 비용 균형
- 큰 수 표현 (double 한계 이후)
- 약점 폭발 피해를 스탯으로 둘지
- 대상 모델: 프리팹 vs 노이즈 기반 절차 생성 (원본은 절차 생성)
- 정수 보상 배율 해석: 일반 보상 × 배율로 정함. 프로토타입 담당에게 확인되면 고친다
