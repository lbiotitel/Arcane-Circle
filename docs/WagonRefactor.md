# Wagon 코드에서 고칠 곳

나중에 고치려고 적어 둔 목록이다. 아직 아무것도 고치지 않았다.

2026-12-26, 커밋 `7608edd7` 기준으로 `Assets/02_Scripts/biotite/Gameplay/Wagon`의 스크립트 112개를 읽고 정리했다. 프리팹 746개는 참조와 빠진 스크립트만 검사했다. 플레이로 재현해 보지는 않았다.

경로는 따로 적지 않으면 `Gameplay/Wagon/` 아래다. 줄 번호는 코드가 바뀌면 어긋나니, 고치기 전에 다시 확인한다.

- **확정**: 코드와 에셋을 끝까지 따라가 확인했다.
- **의심**: 의도한 규칙인지 정해야 한다.


## 1. 추천 순서

| 묶음 | 번호 | 까닭 |
|---|---|---|
| 1 | 1 · 2 · 3 · 8 (정하면 4도) | 설명과 다른 동작, 숨은 규칙 |
| 2 | 11 · 12 · 14 | 지우기와 주석이라 위험이 작다 |
| 3 | 6 · 10 | 에셋 값을 옮겨야 해서 따로 한다 |
| 4 | 5 | 계산 시점이 바뀌니 단독으로 한다 |
| 나중 | 7 · 9 · 13 | 그 부분에 새 기능을 넣을 때 한다 |
| 정한 뒤 | 15 | 모형을 다시 쓸지 먼저 정한다 |


## 2. 설명과 다르게 동작하는 것

### [ ] 1. 골드 툴팁이 "매 판"으로만 나온다 (높음 · 확정 · 작음)

- 위치: `UI/Run/Piece/PartTooltipText.cs:73`
- 문제: 동전 상자(`CoinChest`)·밀수 상자(`ContrabandCrate`)·보급 수레(`SupplyCart`)는 2판마다 골드를 주는데 툴팁에는 "매 판"으로 나온다.
- 고치기: 몇 판마다인지까지 쓰는 `EquipmentText.GoldLine`을 쓴다.

### [ ] 2. 상태이상을 대신 받지 않는 경우가 있다 (높음 · 확정 · 중간)

- 위치: `SpreadPoisonEffect.cs:25`, `UnitEffects.cs:86`, `Runner/WagonController.cs:234`
- 문제: 짚 방벽은 별 칸 기물이 받을 상태이상을 대신 받는다. 이 확인이 `InflictStatusEffect`에만 있어서 검은 죽음이 옮기는 독, 공포의 군주의 공포, 부서지면 옮겨 가는 표식은 대신 받지 않는다.
- 고치기: 상태이상을 거는 길을 하나로 합친다.
- 주의: 공포는 상태이상을 걸었다는 사건을 일부러 내지 않는다. 합칠 때 그대로 지킨다.

### [ ] 3. 속죄의 벽 2개가 겹치면 하나가 다 받는다 (중간 · 확정 · 작음)

- 위치: `HitPassiveEffects.cs:21`, `Runner/Wagon.cs`의 `Guard`
- 문제: 지키는 기물은 처음 것 하나만 적고 비율은 모두 더한다. 두 벽이 같은 기물을 지키면 먼저 걸린 벽이 피해 100%를 혼자 받는다.
- 고치기: 지키는 기물마다 자기 몫을 따로 적는다.

### [ ] 4. 허수아비를 무시하는 공격이 있다 (중간 · 의심 · 작음)

- 위치: `Turret/Turret.cs:369`, `Army/UnitTargeting.cs:110`
- 문제: 허수아비는 "적의 처음 10번 공격을 자기에게 끌어온다"고 한다. 하지만 조준 기물(가장 약한 기물·뒷줄), 표식이 걸린 기물을 노리는 포탑, 공중군을 노리는 포탑은 허수아비를 거치지 않는다.
- 정할 것: 이것이 의도한 규칙인지.
- 추천: 조준 기물도 허수아비를 먼저 때린다. 설명에 예외가 없고, 노말 기물이라 단순한 편이 좋다.


## 3. 구조

### [ ] 5. 강화 하나마다 마차 전체를 다시 계산한다 (중간 · 확정 · 중간)

- 위치: `Runner/WagonCombatStats.cs:44`
- 문제: 기물 10개를 강화하는 효과가 나오면 전체 계산을 10번 한다. 기물 25개 배치에서 패시브 계산만 한 번에 0.64ms였다 (Editor에서 잼, 포탑·병사 계산은 뺀 값).
- 고치기: 효과 하나가 끝날 때 한 번만 계산한다.
- 주의: 다음 효과가 바뀐 값을 바로 읽으니 프레임 끝까지 미루지 않는다.

### [ ] 6. 뜻이 겹치지 않는 bool이 나뉘어 있다 (중간 · 확정 · 중간)

- 위치: `Abilities/Trigger/Data/TriggerAbility.cs:28-39`
- 문제: 누가 받는지가 bool 3개, 횟수를 누구마다 세는지가 bool 2개다. 함께 켜면 뜻이 없고, 함께 켠 기물도 없다.
- 고치기: enum 2개로 바꾸고 에셋 값을 Editor에서 옮긴다. 테스트(`TriggerRunnerTests`)가 필드 이름을 글자로 쓰니 함께 고친다.

켜 둔 기물:

| 플래그 | 기물 |
|---|---|
| `isSingleTarget` | `EngineerBarracks`, `RepeaterTurret`, `SpringWinder` |
| `isSourceTargeted` | `HolyWaterBowl`, `RevivalAltar` |
| `isUnitTargeted` | `ArenaTrainingYard`, `BattleRation`, `GhoulDen`, `MarchRations`, `ShadowCabin`, `SquireBarracks`, `UndyingTomb` |
| `isLimitPerPart` | `TyrantHeart` |
| `isLimitPerUnit` | `IronCavalry` |

### [ ] 7. 골드와 판매가가 예외로 남아 있다 (중간 · 확정 · 중간)

- 위치: `Data/WagonPartData.cs:34-36`, `Gameplay/Run/Shop/RunShop.cs:132`
- 문제: 골드 필드 3개는 기물 7개만 쓰는데 모든 기물이 들고 있다. 판매가는 `SellPriceGrowthPassiveEffect`인지 직접 묻는다.
- 고치기: 골드는 패시브 효과로, 판매가는 효과의 메서드로 옮긴다.
- 골드 기물: `Cargo`, `CoinChest`, `ContrabandCrate`, `GoldenDragonHoard`, `MobileVault`, `SupplyCart`, `TreasureVault`
- 주의: `hoon/Sim/BoardEval.cs:217`과 `ScoreBotTests.cs`가 골드 필드를 읽는다. 고치기 전에 hoon에게 요청한다.

### [ ] 8. 약한 병사만 나오는 자리가 다르다 (중간 · 확정 · 작음)

- 위치: `SummonEffect.cs:33`
- 문제: 병사 세기가 1보다 작으면 사건이 일어난 자리에서 나온다. 수치가 자리를 정하는 숨은 규칙이고, 거인 족장의 막사(0.35) 하나가 쓴다.
- 고치기: `ESummonMode`에 "사건 자리"를 더하고 그 기물에 정해 준다. enum은 번호로 저장되니 맨 뒤에 더한다.

### [ ] 9. 세는 방법 하나를 더하기 어렵다 (중간 · 확정 · 중간)

- 위치: `Abilities/Passive/Data/CountMultiplier.cs`, `EAmountSource.cs`
- 문제: 하나를 더할 때 enum, 세기, 문구, 별을 세는지, 대결 전용인지, 인스펙터 표시까지 5곳 넘게 고친다.
- 고치기: 별을 세는지와 대결 전용인지를 한 표로 모은다.

### [ ] 10. "이 기물이 대상인가"가 여러 번 적혀 있다 (중간 · 확정 · 작음)

- 위치: `Layout/PieceLinks.cs:76-112`, `RunningTrigger.cs:57,195`, `UI/Run/Piece/PartTooltipText.cs:314`, `Editor/EnemyWagon/EnemyWagonBuilder.cs:226`
- 고치기: `TriggerAbility`에 묻는 메서드 2개(사건을 일으킬 기물인지, 효과를 받을 기물인지)를 둔다.

### [ ] 13. 요새 조립이 3곳에 있다 (낮음 · 확정 · 중간)

- 위치: `Fortress/FortressBuilder.cs`, `Fortress/FortressModel.cs`, `Visual/MerchantWagon.cs`
- 문제: 몸통, 앞뒤 장식, 다리를 다는 코드가 겹친다.
- 고치기: 겹치는 조립만 한 메서드로 합친다.


## 4. 지우기와 정리

### [ ] 11. 다음 대결로 가져갈 보호막 (낮음 · 확정 · 작음)

- 위치: `PlacedPart.KeptShield`, `DuelTeam.BeginDuel`, `PartSnapshot.keptShield`, `WagonLayout.TryRestore`의 매개변수
- 문제: 값을 채우는 곳이 없다. 저장된 배치 98개도 모두 0이다.
- 고치기: 지우고 `EnemyMatcherTests`의 확인 2줄도 뺀다.

### [ ] 12. 쓰지 않는 플래그와 메서드 (낮음 · 확정 · 작음)

- `ShieldEffect.isSourceTargeted`: 켠 기물이 없고, 같은 일을 `TriggerAbility`가 한다.
- `StatusHolder.SourceOf`: 테스트만 부른다.

### [ ] 14. 옛말과 오타 주석 (낮음 · 확정 · 작음)

- "성" → "타워": `ETrigger.cs:7`, `ActNowEffect.cs:6`, `SacrificeCheapestEffect.cs:15`, `PartBody.cs:144`
- 조사 오타 "특성와", "특성면": `TriggerList.cs:14,76`, `RunningTrigger.cs:16,33`
- "성질(배율·범위·조준·능력)"에서 범위 빼기: `PlacedPassiveEffects.cs:8`
- "이웃 보너스" → "받은 패시브": `Unit.cs:123`, `EquipmentText.cs:215`, `IPartAction.cs:29`, `WagonController.cs:215,238,249`, `Turret.cs:124,133`, `ENeighborArea.cs:5`

### [ ] 15. 게임에서 쓰지 않는 모형 139개 (낮음 · 확정 · 작음)

- 위치: `Assets/03_Prefabs/Wagon`의 `Common` 135개, `Chassis` 3개(`Lantern`·`Rail`·`Wheel`), `Human` 1개(`PaladinOath`)
- 정할 것: 새 기물에 다시 쓸 모형인지.
- 주의: 확인한 몇 개는 복셀 원본(`Assets/04_Data/Voxel`)이 남아 있다. 프리팹만 지우면 다시 구울 때 생기니 원본·메시·프리팹을 함께 지운다.
- `Chassis/Deck`은 Piece Editor가 경로로 읽으니 지우지 않는다.


## 5. 바뀌는 구조

### 2번: 상태이상 거는 길

```
[전]
InflictStatusEffect ──> 대신 받기 확인 ──> StatusHolder.TryAdd
SpreadPoisonEffect  ─────────────────────> StatusHolder.TryAdd
InflictFearEffect   ─────────────────────> StatusHolder.TryAdd
WagonController     ─────────────────────> StatusHolder.TryAdd

[후]
InflictStatusEffect ──┐
SpreadPoisonEffect  ──┤
InflictFearEffect   ──┼──> 상태이상 걸기(한 곳) ──> StatusHolder.TryAdd
WagonController     ──┘     대신 받기 · 살아 있는지 확인
```

### 6·7번: 데이터

```
[전]                               [후]
TriggerAbility                     TriggerAbility
 - isSingleTarget                   - targetPick : 모두/무작위 하나/
 - isSourceTargeted                               사건 기물/사건 병사
 - isUnitTargeted
 - isLimitPerPart                   - limitPer   : 전체/기물마다/병사마다
 - isLimitPerUnit

WagonPartData                      WagonPartData
 - roundGold                        ◆── PassiveEffect
 - isGoldIntactOnly                        △
 - goldEvery                               └─ 골드 주는 효과 (7개만)
```


## 6. 함께 넣을 테스트

지금 테스트가 없는 곳이다. 2~4번을 고칠 때 함께 넣는다.

- 병사의 대상 고르기 (`UnitTargeting`)
- 기물 찾기와 도발 (`PartLineup`, `TauntEffect`)
- 독 옮기기 (`SpreadPoisonEffect`)
