# 단계 대상 설계 (hoon)

기준: `docs/GameDesign.md` 4장·10장·13장. 수치는 원본 기준이며 바뀌면 이 문서도 고친다.

## 1. 범위
파괴의 방 정면에 대상을 하나씩 생성하고, 피해를 받아 부서지면 재생성한다. 처치 수에 따라 체력이 오르고, 10회 파괴 후 보스가 나오며, 보스를 잡으면 다음 단계가 해금된다. 약점 지점과 희귀(황금) 대상도 여기서 다룬다.

## 2. 데이터 (ScriptableObject, id 기반)
**`StageData`**
| 필드 | 기본값 / 설명 |
|---|---|
| `id`, `displayName`, `sizeText` | 식별·표시 |
| `targetPrefab` | 대상 프리팹 (절차 생성은 나중에) |
| `baseHp` | `10 × 15^순번` |
| `hpGrowthPerKill` | 0.08 |
| `essenceMul` | 정수 배율 |
| `goldPerKill` | `1.5^순번` |
| `economyScale` | `1.6^순번` (상점 가격) |

**`StageDatabase`**: `StageData` 목록. 순서 = 단계 순번. 추가·삭제·재정렬 가능, 저장은 id로 참조.

공통 수치(보스·희귀·약점 배율)는 단계마다 다를 필요가 생기기 전까지 한 곳(`StageDatabase` 또는 상수)에 둔다.

## 3. 규칙
- **체력**: `baseHp × (1 + hpGrowthPerKill × 그 단계 처치 수)`
- **재생성**: 파괴 0.7초 뒤 같은 단계 대상 생성
- **보상**: 정수 `최대 체력 × 0.5 × (1 + 0.5 × 순번) × 정수 배율`, 골드 `goldPerKill`
- **보스**: 최고 단계에서 10회 파괴 시 등장. 크기 ×1.5, 체력 ×12, 30초 제한. 처치 → 다음 단계 해금, 보상 ×20 + 슬롯 티켓 1장. 실패 → B로 재도전
- **희귀(황금)**: 4% 확률, 체력 ×3, 보상 ×15, 15초 제한, 골드 + 슬롯 티켓 1장
- **약점 지점**: 3~5초마다 2.5초 표시. 클릭 시 약점 폭발(주문력 × 16) + 최대 마나 30% 회복. 자동 스킬은 노리지 않음
- **단계 변경**: Q/E로 해금된 단계 사이 이동

## 4. 런타임 구성 (안)
`Assets/02_Scripts/hoon/Stage/`
| 클래스 | 역할 |
|---|---|
| `StageData`, `StageDatabase` | SO 데이터 |
| `StageProgress` | 순수 클래스: 현재 단계, 해금 단계, 단계별 처치 수, 체력·보상 계산 (EditMode 테스트 대상) |
| `DestructibleTarget` | MonoBehaviour: 체력, 피해 받기, 파괴 이벤트 |
| `TargetSpawner` | 대상 생성·0.7초 재생성, 희귀·보스 판정과 제한 시간 |
| `WeakPoint` | 약점 표시 주기, 클릭 판정 |

계산 로직은 `StageProgress`에 모아 `/hoon-tdd-cycle`로 먼저 만들고, MonoBehaviour는 얇게 둔다.

## 5. biotite 코드 연동
| 필요 | 사용할 것 | 상태 |
|---|---|---|
| 정수·골드 지급 | `Managers.Player.Currency.Add(ECurrencyType, double)` | 있음 |
| 슬롯 티켓 지급 | `ECurrencyType`에 티켓 추가 필요 | **biotite 요청** |
| 피해량 (주문력 등) | `StatContainer` | 있음 |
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
