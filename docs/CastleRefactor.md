# 효과·성 코드에서 고칠 곳

리팩토링할 때 볼 목록이다. 2026-12-31 코드(커밋 전 변경 포함)로 확인했고, 아직 아무것도 고치지 않았다.

경로는 따로 적지 않으면 `Assets/02_Scripts/biotite/Gameplay/Castle/` 아래다. 줄 번호는 코드가 바뀌면 어긋나니, 고치기 전에 다시 확인한다.


## 1. 추천 순서

| 순서 | 번호 | 까닭 |
|---|---|---|
| 1 | 1 · 7 | 툴팁과 주석이라 위험이 작다 |
| 2 | 2 | 같은 확인을 먼저 모아야 3이 쉽다 |
| 3 | 3 | 에셋 값을 옮겨야 해서 따로 한다 |
| 4 | 4 | 계산 시점이 바뀌니 단독으로 한다 |
| 5 | 5 | hoon과 먼저 맞춘다 |
| 나중 | 6 | 세는 방법을 새로 더할 때 한다 |
| 정한 뒤 | 8 | 모형을 다시 쓸지 먼저 정한다 |


## 2. 설명과 다르게 동작하는 것

### [x] 1. 골드 툴팁이 "매 판"으로만 나온다 (높음 · 작음)

- 위치: `UI/Run/Piece/PartTooltipText.cs:75`
- 문제: 2판마다 주는 기물과 이긴 대결에서만 주는 기물도 "매 판"으로 나온다.
  - 2판마다: `CoinChest`, `ContrabandCrate`, `SupplyCart`
  - 이긴 대결만: `MobileVault`, `TreasureVault`
- 고침 (2027-01-01): 주는 때를 쓰는 `EquipmentText.GoldWhen`을 만들어 툴팁 소제목에 쓴다.


## 3. 구조

### [ ] 2. "이 기물이 대상인가"가 여러 번 적혀 있다 (중간 · 작음)

- 문제: `PartFilter.Matches`와 `IsInArea`를 묶은 확인이 4개 파일에 되풀이된다.
  - `Abilities/Trigger/Runtime/TriggerInstance.cs:78,212,214,247`
  - `Layout/PieceLinks.cs:76,77,93,94,112`
  - `UI/Run/Piece/PartTooltipText.cs:398,399`
  - `Editor/EnemyCastle/EnemyCastleBuilder.cs:191,192`
- 고치기: `TriggerAbility`에 묻는 메서드 2개(사건을 일으킬 기물인지, 효과를 받을 기물인지)를 둔다.
- 주의: `PieceLinks.cs:76,77`은 범위가 별 칸인지만 본다. 뜻이 다르니 그대로 합치지 않는다.

### [ ] 3. 누가 받는지가 bool 3개로 나뉘어 있다 (중간 · 중간)

- 위치: `Abilities/Trigger/Data/TriggerAbility.cs:46-48`
- 문제: `isSingleTarget`과 `isSourceTargeted`는 기물을 고르는 방법이고, `isUnitTargeted`는 기물 대신 병사가 받는지다. 서로 다른 두 가지가 나란히 있다.
- 고치기: 기물을 고르는 방법만 enum 하나로 바꾸고 `isUnitTargeted`는 남긴다. 에셋 값은 Editor에서 옮긴다.
- 주의: `ArenaTrainingYard`는 `isSourceTargeted`와 `isUnitTargeted`를 함께 켠다. 셋을 enum 하나로 합치면 이 기물이 깨진다.

| 플래그 | 켜 둔 기물 |
|---|---|
| `isSingleTarget` | `EngineerBarracks`, `RepeaterTurret`, `SpringWinder` |
| `isSourceTargeted` | `ArenaTrainingYard`, `OiledBowstring` |
| `isUnitTargeted` | 67개 |

### [ ] 4. 강화 하나마다 성 전체를 다시 계산한다 (중간 · 중간)

- 위치: `Runner/CastleCombatStats.cs:39`
- 문제: 강화가 바뀔 때마다 패시브, 성벽, 모든 포탑과 병사를 다시 계산한다. 기물 10개를 강화하는 효과는 10번 계산한다.
- 고치기: 효과 하나가 끝날 때 한 번만 계산한다.
- 주의: 다음 효과가 바뀐 값을 바로 읽으니 프레임 끝까지 미루지 않는다. 고치기 전후의 시간을 잰다.

### [ ] 5. 골드와 판매가가 예외로 남아 있다 (중간 · 중간)

- 위치: `Data/PieceData.cs:32-34`, `Gameplay/Run/Shop/RunShop.cs:136`
- 문제: 골드 필드 3개는 기물 7개만 쓰는데 모든 기물이 들고 있다. 판매가는 `SellPriceGrowthPassiveEffect`인지 직접 묻는다.
- 고치기: 골드는 패시브 효과로, 판매가는 효과의 메서드로 옮긴다.
- 골드 기물: `Cargo`, `CoinChest`, `ContrabandCrate`, `GoldenDragonHoard`, `MobileVault`, `SupplyCart`, `TreasureVault`
- 주의: `hoon/Sim/BoardEval.cs:217`과 `ScoreBotTests.cs:71`이 골드 값을 읽는다. 고치기 전에 hoon에게 요청한다.

### [ ] 6. 세는 방법 하나를 더하기 어렵다 (중간 · 중간)

- 위치: `Abilities/Passive/Data/CountMultiplier.cs`, `EAmountSource.cs`
- 문제: 하나를 더할 때 enum, 세기, 문구, 별을 세는지, 대결 전용인지, 인스펙터 표시까지 따로 고친다.
- 고치기: 별을 세는지와 대결 전용인지를 한 표로 모은다.


## 4. 지우기와 정리

### [ ] 7. 옛말 주석 9줄 (낮음 · 작음)

- "이웃 보너스" → "받은 패시브": `Army/Unit.cs:166`, `Data/EquipmentText.cs:213`, `Runner/IPartAction.cs:25`, `Turret/Turret.cs:121,129`, `Types/ENeighborArea.cs:5`, `UI/Run/Piece/PartTooltipText.cs:38`, `UI/Tooltip/PartTooltipUI.cs:7`
- "성 성장분" 빼기: `Army/Unit.cs:166` (성이 병사를 키우는 값은 없어졌다)
- "성질(배율·범위·조준·능력)"에서 범위 빼기: `Abilities/Passive/Effects/PlacedPassiveEffects.cs:8`

### [ ] 8. 게임에서 쓰지 않는 모형 241개 (낮음 · 중간)

- 위치: `Assets/03_Prefabs/Castle`의 `Common` 134개, `Fortress` 103개, `Chassis` 3개(`Lantern`·`Rail`·`Wheel`), `Human` 1개(`PaladinOath`)
- 찾은 방법: 씬·프리팹·ScriptableObject의 GUID 참조와 코드의 경로 문자열을 봤다.
- 정할 것: 새 기물에 다시 쓸 모형인지.
- 주의: 복셀 원본(`Assets/04_Data/Voxel`)이 남으면 다시 구울 때 또 생긴다. 원본·메시·프리팹을 함께 지운다.
- `Common/TrainingDummy`는 Piece Editor가 경로로 읽으니 지우지 않는다. `Chassis/Deck`은 판자를 없앨 때 지웠다 (2027-01-01).


## 5. 리팩토링이 끝난 뒤

- `EffectFlow.md`를 다시 쓴다. 기물이 맞고 부서지던 옛 구조를 설명하고, 없어진 `Wagon*` 파일을 가리킨다.
- hoon이 `RunSave`에서 토지 확장권을 빼면 `Layout/CastleLayout.cs`의 `LandTickets`, `AddLandTicket`, `TryExpand`와 `Restore`의 `landTickets` 매개변수를 지운다.
