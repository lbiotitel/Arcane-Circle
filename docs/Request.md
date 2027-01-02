# 요청사항

biotite ↔ hoon 서로에게 남기는 작업 요청. 처리한 요청은 `완료`로 옮긴다.

## 작성 양식

```
### [요청자 → 대상] 제목 (YYYY-MM-DD)
- 내용:
- 관련 파일:
```

## 대기

### [biotite → hoon] 패시브가 없어지고 대결 시작 능력으로 바뀜 (2027-01-01)
- 내용: hoon 파일은 고치지 않았다. 기물의 패시브를 모두 트리거 능력으로 옮겼고, hoon 코드가 컴파일되도록 옛 이름 셋을 임시로 남겨 두었다. 아래처럼 바꿔 주면 지우겠다. (1) `BoardEval.LinkScore`의 `EffectBank.PassivesOn(...)`: 지금은 이 기물에 걸리는 대결 시작 능력을 돌려준다. `PieceData.Abilities`에서 `IsStart`인 능력의 `TargetArea`·`TargetKinds`·`TargetTags`로 직접 세어 달라. (2) `BoardEval`의 회전 수 계산과 `ScoreBotTests`의 `PieceData.Passives.Count`: 다른 기물에 주는 대결 시작 능력의 수다. 같은 방법으로 바꿔 달라. (3) `RunShop.GetSellPrice(기물, growth)`의 `growth`는 더 쓰지 않는다. `RunBot`·`ScoreBot`에서 둘째 인자를 빼 달라. 기물 효과가 걸리는 시점과 일부 수치가 바뀌었으니 지난 시뮬레이션 기록·가치표와 비교하지 말아 달라
- 관련 파일: `Assets/02_Scripts/hoon/Sim/BoardEval.cs`, `Assets/02_Scripts/hoon/Sim/RunBot.cs`, `Assets/02_Scripts/hoon/Sim/ScoreBot.cs`, `Assets/02_Scripts/hoon/Tests/EditMode/ScoreBotTests.cs`, `Assets/02_Scripts/biotite/Gameplay/Castle/Abilities/EffectBank.cs`

### [biotite → hoon] 성벽 체력이 판마다 커지고 기물은 성벽을 키우지 않음 (2027-01-01)
- 내용: hoon 파일은 고치지 않았다. (1) 성벽 최대 체력을 모든 판 6000에서 1판 4000, 판마다 +500으로 바꿨다 (`RunMapData.WallHp(판 번호)`). 대결 시간이 달라지니 지난 시뮬레이션 기록·가치표와 비교하지 말고 새로 뽑아야 한다. (2) 기물의 최대 체력 효과는 이제 막사의 병사에게만 간다. 성벽 체력을 올리던 기물 5개(보호의 룬석, 대장장이의 집게, 전쟁 제단, 전쟁의 천칭, 세계수)는 다른 효과로 바꿀 예정이니 가치표는 그 뒤에 뽑는 것이 좋다
- 관련 파일: `biotite/Gameplay/Run/Data/RunMapData.cs`, `biotite/Gameplay/Run/Duel/DuelController.cs`, `hoon/Sim/`

### [biotite → hoon] 판자를 코드에서 모두 없애며 hoon 파일을 고침 (2027-01-01)
- 내용: 판자 기물이 없어져 biotite 사용자 승인으로 판자 코드를 hoon 폴더까지 모두 지웠다. 이 파일을 작업 중이면 먼저 받아 달라. (1) `EPieceKind.Plank`, `PieceData.IsPlank`, `ENeighborArea.OnTop`이 없어졌다. 에셋에 저장된 나머지 번호는 그대로다. (2) `CastleBoard.CanLift`를 지웠다. 놓인 기물은 언제나 들 수 있다. (3) `CastleBoard.IsChassis`는 `IsDeck`과 같아져 지웠고, `GetPartAt`은 `GetTopAt`으로 합쳤다. (4) `ScoreBot`·`PieceValues`·`ValueLearner`·`LayoutView`는 판자 검사만 뺐고 점수 계산은 그대로다
- 관련 파일: `hoon/Sim/ScoreBot.cs`, `hoon/Sim/PieceValues.cs`, `hoon/Sim/SimRunner.cs`, `hoon/Sim/RunRow.cs`, `hoon/Sim/ScoreWeights.cs`, `hoon/Editor/PvpStats/LayoutView.cs`, `hoon/Editor/PvpStats/ValueLearner.cs`, `hoon/Tests/EditMode/ScoreBotTests.cs`, `hoon/Tests/EditMode/ValueLearnerTests.cs`

### [biotite → hoon] 봇이 준비를 여러 프레임에 나눠 하게 (2026-12-30)
- 내용: 대전쟁에서 방장의 게임이 봇의 준비를 대신 계산하는데, `ScoreBot.PlayPrep`이 한 번에 다 끝나 6판부터 화면이 1초 안팎으로 멈춘다. 땅이 6판에 9×9가 되면서 놓아 볼 자리가 크게 늘었다. biotite 쪽 패시브 계산은 줄여 두어 전보다 2배쯤 빠르지만 멈춤이 없어지지는 않는다. (1) 준비를 한 단계씩(자리 하나나 기물 하나를 평가할 때마다) 멈췄다 이어 갈 수 있게 해 달라. 예: `IEnumerator PlayPrepSteps(RunContext context, PrepLog log)`. 그러면 `OnlineLobby`가 프레임마다 조금씩 진행하겠다. (2) 시뮬레이션이 쓰는 `PlayPrep`은 이 단계를 끝까지 도는 것으로 두면 결과가 그대로다
- 관련 파일: `hoon/Sim/ScoreBot.cs`, `hoon/Sim/BoardEval.cs`, `biotite/Gameplay/Run/Online/OnlineLobby.cs`

### [biotite → hoon] 게임 이름을 No King Left로 바꿈 (2026-12-30)
- 내용: 게임 이름(`productName`)을 `Arcane Circle`에서 `No King Left`로, 앱 식별자를 `com.tinyteam.nokingleft`로 바꿨다. (1) Unity가 저장 위치를 게임 이름으로 정하므로, 받은 뒤에는 **옵션·로그인·닉네임·저장한 도전·RP가 모두 처음부터 시작된다**. 옛 계정은 버리기로 했고 값을 옮기지 않는다. 리더보드에 남는 옛 계정을 지울지 정해 달라. (2) `SimBuilder.cs`의 `PRODUCT_NAME`("Arcane Circle Sim")을 새 이름으로 바꿔 달라. (3) 에디터 메뉴가 `Tools/No King Left/`로 옮겨졌다. PC 폴더, GitHub 저장소, Firebase 프로젝트 ID는 그대로다
- 관련 파일: `hoon/Editor/PvpStats/SimBuilder.cs`, `hoon/Pvp/`, `ProjectSettings/ProjectSettings.asset`

### [hoon → biotite] 저장·이어하기를 넣으며 biotite 파일을 고침 (2026-12-30)
- 내용: hoon 사용자 승인으로 biotite 파일 10개와 타이틀 씬을 직접 고쳤다. 이 파일을 작업 중이면 먼저 main을 받아 달라. (1) `RunRecord`·`RunDeck`·`RunShop`·`CastleLayout`에 저장한 값으로 되돌리는 `Restore`, `StoredPart`에 생성자를 더했다. (2) `RunnerController`는 새 도전이면 지난 골드를 비우고, 이어하는 도전이면 되살린다. (3) `PrepState`·`ResultState`가 `context.Saver`로 저장한다. (4) 타이틀 메뉴 버튼을 `Menu`(VerticalLayoutGroup) 아래로 묶고 「이어하기」를 더했다. **앞으로 판이 바뀌어도 남아야 하는 값을 새로 만들면 `hoon/Save/RunSave.cs`에도 넣어야 이어할 때 사라지지 않으니 알려 달라.** 또 게임 버전을 0.2.0으로 올려, 같은 버전끼리만 매칭된다
- 관련 파일: `hoon/Save/`, `biotite/Gameplay/Run/`, `biotite/Gameplay/Castle/Layout/CastleLayout.cs`, `biotite/UI/Title/TitleController.cs`, `01_Scenes/Title.unity`

### [hoon → biotite] 리더보드를 넣으며 biotite 파일을 고침 (2026-12-30)
- 내용: 타이틀 리더보드, 티어·RP 표시, 정산 창의 RP 변화를 넣으며 아래 파일을 고쳤다. 확인만 하면 된다.
- 관련 파일: `DuelOutcomeUI.cs`(`rankResult` 필드, `ShowEnd`에서 켜고 `Open`에서 숨김), `Title.unity`(메뉴 옆 `Leaderboard` 패널, 닉네임 아래 `Rank`, 종족 선택 창 `RankFee`), `RunScene.unity`(정산 창 `Band/RankResult`)

### [biotite → hoon] Wagon 이름을 Castle로 바꿈, 성벽 전투로 바뀜 (2026-12-29)
- 내용: 사용자 승인으로 `Wagon*` 이름을 모두 `Castle*`로 바꿨다. hoon 폴더도 이름만 바꿨고 동작은 그대로다 (`WagonSystem`→`CastleSystem`, `WagonPartData`→`PieceData`, `EWagonPartKind`→`EPieceKind`, `WagonEntry`→`CastleEntry`). Firestore 컬렉션 이름 `wagons`는 저장된 데이터 때문에 그대로 뒀다. 받은 뒤 작업 중인 브랜치에 옛 이름이 있으면 바꿔 달라. 또 승패가 병사 전멸에서 **성벽 파괴**로 바뀌어 대결 시간이 달라지니, 지난 시뮬레이션 기록과 가치표는 새로 뽑아야 한다
- 관련 파일: `hoon/Pvp`, `hoon/Sim`, `hoon/Editor/PvpStats`
- 처리: (대기)

### [biotite → hoon] 토지 확장권 폐지: 시뮬레이션과 저장 맞추기, 판자 정리 (2026-12-29, 2026-12-30 고침)
- 내용: 토지 확장권을 없앴다. 이제 땅은 3×3에서 시작해 3·6·9판에 상하좌우가 한 칸씩 저절로 넓어져 9판에 9×9가 된다. 확장권을 쓰게 해 달라던 예전 요청은 취소한다. (1) 시뮬레이션이 판을 시작할 때 `if (PrepState.IsLandRound(round)) context.Layout.GrowLand();`를 불러 달라. 부르지 않으면 봇이 끝까지 3×3으로 싸운다. 판마다 받는 골드도 `RunMap_Default`에서 뒤로 갈수록 더 주게 바꿨다. (2) `RunSave`의 `landTickets`와 `RunSaveTests`의 `LandTickets`·`AddLandTicket`·`TryExpand`를 빼 달라. 땅 크기는 `CastleSnapshot`이 저장하므로 따로 적을 것은 없다. 지금은 컴파일이 깨지지 않게 `CastleLayout`에 껍데기로 남겨 두었고, `Restore`의 `landTickets` 매개변수는 기본값이 없으니 먼저 알려 주면 biotite가 함께 지운다. (3) `ValueLearnerTests.Book_SaveLoadAndApply`가 없어진 판자 에셋을 찾지 못해 실패한다. 판자 부분을 빼 달라. (4) `EPieceKind.Plank`를 쓰는 곳(`LayoutView`, `ValueLearner`, `PieceValues`, `ScoreBot`)을 정리하면 biotite가 enum에서 지운다. → (3)·(4)는 2027-01-01에 biotite가 처리했으니 (1)·(2)만 하면 된다
- 관련 파일: `hoon/Sim/`, `hoon/Save/RunSave.cs`, `hoon/Tests/EditMode/RunSaveTests.cs`, `hoon/Tests/EditMode/ValueLearnerTests.cs`, `hoon/Editor/PvpStats/`, `biotite/Gameplay/Castle/Layout/CastleLayout.cs`

### [biotite → hoon] 봇이 별 방향을 모두 시험하게 (2026-12-26)
- 내용: 이웃 범위(맞닿은·주변 8칸·같은 줄·앞쪽)를 기물마다 그린 별 칸으로 바꿨다. `BoardEval.RotationsOf`가 패시브 없는 기물은 모양이 같은 회전을 건너뛴다. 이제 능력만 있는 기물도 별 칸이 회전을 따라 도니, `piece.Passives.Count == 0` 대신 `piece.GetStars(0, false).Count == 0`일 때만 건너뛰게 바꿔 달라
- 관련 파일: `hoon/Sim/BoardEval.cs`, `biotite/Gameplay/Wagon/Data/WagonPartData.cs`

### [biotite → hoon] 시뮬레이션 봇이 할인된 값으로 사게 (2026-12-26)
- 내용: 상점 기물이 일정 확률로 반값에 나오고(`RunShop.PriceOf(칸 번호)`), 잠근 칸은 다시 뽑아도 남는다(`ToggleLock`·`IsLocked`). `RunBot`은 정가(`offer.Price`)로 살 수 있는지 보고 있어 할인된 기물을 놓칠 수 있다. `Affordable`의 `offer.Price <= shop.Gold`와 `ShouldReroll`의 `cheapest`를 `shop.PriceOf(i)`로 바꿔 달라. 그대로 두어도 컴파일은 되고, 실제로 내는 골드는 할인된 값이다. 합체 잠금(`WagonLayout.ToggleLock`, `PlacedPart.IsLocked`)은 없앴다
- 관련 파일: `hoon/Sim/RunBot.cs`, `biotite/Gameplay/Run/Shop/RunShop.cs`

### [biotite → hoon] 푸시하지 않은 기물·종족 에셋 알려 주기 (2026-12-22)
- 내용: 기물 효과 클래스 이름이 모두 바뀌었고(`~Passive` → `~PassiveEffect`) 옛 이름을 이어 주는 표시도 지웠다. 아직 푸시하지 않은 기물·종족 에셋이 있으면 합치기 전에 알려 달라 (그대로 합치면 값이 사라진다)
- 관련 파일: `05_ScriptableObjects/Pieces/`, `05_ScriptableObjects/Factions/`

### [biotite → hoon] 비동기 PvP용 배치 올리기·상대 받기 (2026-12-16)
- 내용: 다른 플레이어가 저장한 마차 배치와 싸우는 비동기 PvP를 준비한다. 로그인·통신·서버는 hoon, 배치 JSON을 만들고 그 JSON으로 적을 세우는 것은 biotite가 맡는다. 필요한 기능은 두 가지다. (1) 올리기: 매칭을 누를 때 배치 JSON과 검색용 값(게임 버전, 판 번호, 트로피 수)을 넘기면 로그인한 플레이어 것으로 저장한다. (2) 상대 받기: 게임 버전이 같고 판 번호가 같은(없으면 가까운) 다른 플레이어의 배치 JSON 하나를 무작위로 준다. 자기 배치는 뺀다. 결과는 콜백으로 주고, 실패·시간 초과(3초 정도)·상대 없음은 null로 알려 주면 biotite가 로컬 배치(`EnemyWagons.json`)로 대신한다. 배치 JSON은 기물 정보가 계속 늘어나니 서버에서 해석하거나 고치지 말고 글자 그대로 저장하고, 크기 제한만 둔다. 어떤 서버를 쓸지, 이 방식에 문제가 없는지 의견을 달라. 아래 옛 오두막·마법서 정리 요청보다 이것을 먼저 봐 달라
- 관련 파일: `biotite/Gameplay/Run/EnemyMatcher.cs`, `biotite/Gameplay/Wagon/WagonSnapshot.cs`, `04_Data/EnemyWagons.json`

### [biotite → hoon] 정수·장사 폐지 (2026-12-15)
- 내용: 정수 재화와 패시브 트리(영구 강화)를 없앴다. `ECurrencyType.Essence`는 지웠고, `EStatType.EssenceGain`은 hoon `StatEffect.cs`의 이름표가 쓰고 있어 남겨 뒀다. 이 줄을 빼 주면 biotite가 enum에서 지운다 (`EssenceGain`을 쓰는 유물이 있으면 다른 스탯으로). 판 흐름도 바뀌었다: 하트 5개·트로피 10개로 매 판 상점 → 대결을 반복하고, 전리품·화물·영주 도시 장사는 없다. 그래서 손님에게 전리품을 파는 거래는 지금 게임에 들어갈 자리가 없다. 아래 "몬스터 무리 폐지" 요청의 화물 거래 부분은 취소한다. `CottageShopTest` 씬의 재화 표시에 남은 `EssencePill`도 지워 달라
- 관련 파일: `hoon/Relic/StatEffect.cs`, `biotite/Gameplay/Stats/EStatType.cs`, `hoon/Customer/`, `01_Scenes/Test/CottageShopTest.unity`

### [biotite → hoon] UI를 Modern UI 시트로 교체 (2026-12-15)
- 내용: 모든 UI를 `06_Art/Sprites/Modern UI.png` 시트의 `MUI_*` 조각으로 꾸미기로 했다. biotite 화면(RunScene, 타이틀, `03_Prefabs/UI`, 부품 카드)은 바꿨다. hoon 프리팹도 맞춰 달라. 대응: 창 `UI_Px_Panel` → `MUI_FlatDark`(모서리 장식이 있는 `MUI_Panel`은 쓰지 않는다), 칸 `UI_Px_Slot` → `MUI_SlotEmpty`(빈 칸은 `MUI_SlotDark`), 재화·탭 `UI_Px_Pill` → `MUI_Field`, 주 버튼 `MUI_ButtonGreen`(눌림 `MUI_ButtonGreenPressed`), 보조 버튼 `MUI_SlotEmpty`(눌림 `MUI_SlotDark`), 닫기 `MUI_CloseButton`(눌림 `MUI_BtnCancelPressed`). 시트는 이미 남색이라 틀 이미지 색은 흰색으로 두고, Image의 Pixels Per Unit Multiplier는 1로 둔다. 시트 PPU를 32 → 33.33으로 바꿔 1080p에서 픽셀이 3배로 보인다. `UI_Px_*` 파일은 hoon 프리팹이 쓰고 있어 남겨 뒀다
- 관련 파일: `03_Prefabs/Customer/CustomerWindow.prefab`, `03_Prefabs/LootStorage/StoredLootList.prefab`, `03_Prefabs/Shop/`, `03_Prefabs/Relic/UI/`, `03_Prefabs/Cottage/SlotMachine.prefab`

### [biotite → hoon] 몬스터 무리 폐지, 적 마차 대결과 화물 거래 (2026-12-15)
- 내용: 러너 전투를 몬스터 무리에서 **적 마차 대결**로 전면 교체했다 (기획서 머리말·15장). 컨셉은 거대한 마차 위의 움직이는 성끼리 벌이는 전쟁이고, 적 마차는 그 지역 종족의 카드로 짜인다. 이기면 **화물**(그 종족 상단의 물건, 거래 전용)과 정수를 준다. 그래서 몬스터 드롭 테이블과 몬스터 부산물 전리품(`05_ScriptableObjects/Loot` 15종)은 러너에서 쓰지 않게 되고, 손님에게 팔 품목이 **종족별 상단 화물**로 바뀐다. 장사는 아침마다가 아니라 **지역 끝 영주 도시에 도착했을 때** 한 번 한다 (지역마다 상단 대결 4번 → 영주 도시 장사 → 영주 마차 대결). 화물도 `LootData`(이름·가격·아이콘·칸 모양) 구조를 그대로 쓸 예정이라 `LootContainer`·`TrySpend` 같은 판매 쪽 코드는 바뀌지 않는다. 종족마다 화물 품목·가격을 어떻게 잡을지(손님이 원하는 품목과 맞물리게), 손님 거래를 영주 도시 장사에 붙이는 방식에 의견을 달라
- 관련 파일: `docs/GameDesign.md` 머리말·15장, `biotite/Gameplay/Items/LootData.cs`, `05_ScriptableObjects/Loot/`

### [biotite → hoon] 쓰지 않는 스탯 타입 정리 (2026-12-15)
- 내용: 마차 러너에서 효과가 없는 스탯을 `EStatType`에서 지우려 한다: `PrismChance`·`TicketChance`(프리즘 대상 삭제됨), `SkillSlotCount`(스킬 슬롯 폐지), 속성 6종 `FireDamage`·`WaterDamage`·`EarthDamage`·`LightDamage`·`DarkDamage`·`AllElementDamage`. hoon `Relic/StatEffect.cs`(이름표·확률 목록)와 `Tests/EditMode/StatEffectTests.cs`(PrismChance 사용)가 이 이름을 직접 적고 있어서, 지우면 컴파일이 깨진다. 이 참조를 빼 주고, 이 스탯을 쓰는 유물 `Relic_MushroomCandles`(PrismChance)·`Relic_ManaOrb`(AllElementDamage)를 다른 스탯으로 바꿔 달라. 처리되면 biotite가 enum과 데이터 에셋 항목을 지운다. 참고로 `PotSuccessChance`(27번)는 쓰는 곳이 없어 이미 지웠고, 새 스탯 `KnockbackChance`(30번, 넉백 확률 0~1, 기본 0.25)를 추가했다. `GoldGain`은 유물 효과로 쓸 수 있게 남긴다. `EssenceGain`은 아래 "정수·장사 폐지" 요청대로 지운다
- 관련 파일: `biotite/Gameplay/Stats/EStatType.cs`, `hoon/Relic/StatEffect.cs`, `hoon/Tests/EditMode/StatEffectTests.cs`, `05_ScriptableObjects/Relics/Relic_MushroomCandles.asset`, `05_ScriptableObjects/Relics/Relic_ManaOrb.asset`

### [biotite → hoon] 옛 방 전투·노드 지도 코드 삭제와 Missing Script 정리 (2026-12-14)
- 내용: 본편 전환 1단계로 biotite의 방 전투·노드 지도·던전 코드를 지웠다 (`BattleScene`, `BattleController`, `EnemySpawner`, `RewardSpawner`, `RewardPickup`, `StageController`, `BossEnemy`, `PrismEnemy`, `WanderMover`, `BattleAtmosphere`, `MapDesk`, `SkillDesk`, `Gameplay/Map/`·`UI/Map/` 전부, 지도 에디터, `05_ScriptableObjects/Map/`). hoon 코드 컴파일과 테스트에는 영향이 없다. 다만 `Test/CottageShopTest`와 `GameScene`에 붙어 있던 위 컴포넌트가 Missing Script로 남으니 지워 달라. `EScene`에서 `Cottage`·`DestructionRoom`·`BattleScene`을 뺐다 (`GameScene`=5, `RunScene`=7 번호 유지). `PlayerProgress.Dungeons`·`SelectedDungeon`도 없앴다. 2단계로 지울 것(hoon 참조가 끊기면): `Player`·`PlayerFactory`·`PlayerSpawnedEvent`, `InteractionController`·`PickableItem`·`IInteractable`·`HoldItemRequestedEvent`, `SpellBookData`·`Spellbook`, `DayNightCycle`, `GameScene`(오두막). 위 "마차 러너 본편 채택과 마법서 폐지" 요청과 함께 처리해 주면 된다
- 관련 파일: `01_Scenes/Test/CottageShopTest.unity`, `01_Scenes/GameScene.unity`

### [biotite → hoon] 마차 러너 본편 채택과 마법서 폐지 (2026-12-14)
- 내용: 마차 러너를 본편으로 옮기기로 했다 (기획서 머리말·15장 "본편 전환 결정"). 판마다 한 종족(언데드·인간·해적·엘프·데몬·드워프·오크)과 계약해 그 종족 카드로 싸우고, 영주를 잡으면 그 종족 카드를 얻는다. 오두막은 판 사이 허브(영구 업그레이드·유물·슬롯머신·출발)로 남고, 노드 지도와 방 전투(`BattleScene`)는 지운다. **마법서를 폐지**해서 `SpellBookData`·`Spellbook`·스킬 등록을 biotite에서 지울 예정이다. hoon 쪽에서 마법서를 참조하는 곳: 항아리(`MagicPot`), 마법서 상점(`ShopTable`·`ShopStock`), 손님 마법서 제안(`SpellBookOffer`·`CustomerCatalog`·`CustomerWindow`), 테스트(`CustomerTests`·`ShopStockTests`). 지도·던전을 참조하는 곳: `ERelicSource`, `RelicCollectionTests`. 이 참조를 정리해 주면 biotite가 지운다. 항아리·상점을 지울지 다른 용도로 바꿀지, 손님 거래를 아침 장사와 오두막 중 어디에 붙일지 의견을 달라. 또 **플레이어 캐릭터를 없앤다**: 오두막은 고정 카메라와 마우스 클릭으로 시설을 쓰고, 1인칭 이동·F 상호작용(`InteractionController`)·줍기(`PickableItem`)를 폐지하며, `Player`·`PlayerSpawnedEvent`도 지운다. 이것들을 쓰는 hoon 파일: `CustomerBell`·`CustomerChoice`·`CustomerWindow`·`StoredLoot*`·`MagicPot`·`PotCatcher`·`RelicController`·`RelicDisplay`·`RelicEffectApplier`·`RelicTestAltar`·`Shop*`. 시설을 클릭으로 쓰는 공용 방식은 biotite가 만들어 알린다. 유물 효과를 어디에 걸지는 아직 정하지 않았고, 정해지면 다시 알린다
- 관련 파일: `docs/GameDesign.md` 머리말·3장·9장·15장, `hoon/Pot/`, `hoon/Shop/`, `hoon/Customer/`, `hoon/LootStorage/`, `hoon/Relic/`

### [biotite → hoon] 마차 상인 개편 기획 확인과 프로토타입 플레이 (2026-12-14)
- 내용: 합의한 마차 상인 방향을 기획서 15장에 정리했다 (거래처 계약, 낮 300m → 밤 야영 짐 정리 → 아침 장사, 지역 영주·교역로, 카드 4종 성·건물·유닛·마법). 플레이하려면 `Bootstrap` 씬의 `Bootstrapper` → `firstScene`을 `RunnerPrototype`으로 바꾸고 실행한다 (커밋할 때는 `Title`로 되돌릴 것). 아침 장사는 "전부 팔기 → 카드 상점" 간이판이라, hoon의 1인칭 손님 거래를 여기에 어떻게 붙일지 의견을 달라. `RunnerSpawner`의 `oneHpTest`가 지금 켜져 있어 모든 적이 체력 1로 나온다 (진행 확인용, 끄면 원래 체력)
- 관련 파일: `docs/GameDesign.md` 15장, `01_Scenes/Test/RunnerPrototype.unity`, `biotite/Prototype/Runner/MorningShop.cs`

### [biotite → hoon] 전리품을 손님 판매에 연결 (2026-12-12)
- 내용: 몬스터 부산물 전리품을 만들었다 (기획서 14장 "전리품 드롭"). `LootData : ItemData`라서 id·이름·등급·설명·가격(`Price`)을 그대로 쓰고, `Icon`(PixelIcons16 칸)이 더 있다. 흡수한 전리품은 `Managers.Player.Loot`(`LootContainer`)에 쌓인다: `Counts`(얻은 순서대로 전리품별 개수), `Get(loot)`, `Add(loot, amount)`, `TrySpend(loot, amount)`(손님 판매용 빼기), 변경 이벤트 `OnLootChanged(loot, old, new)`. 에셋은 `05_ScriptableObjects/Loot`에 15종이 있고, 오른쪽 위 HUD에 가진 전리품 목록(`LootListUI`)이 보인다
- 관련 파일: `biotite/Gameplay/Items/LootData.cs`, `biotite/Gameplay/Items/LootContainer.cs`, `05_ScriptableObjects/Loot/`

### [biotite → hoon] 적 id 정리와 어드레서블 그룹 분리 (2026-12-12)
- 내용: 적 데이터 id를 옛 파괴 대상 이름(`breakable_*`)에서 몬스터 이름으로 바꿨다: `goblin`, `goblin_thief`, `orc`, `wolf_rider`, `orc_axe_thrower`, `orc_warrior`, `orc_veteran`, `orc_berserker`, `warg_rider`, `orc_warchief`(보스). 유물 `Relic_ArchmageCrown`의 `bossId`도 `breakable_stage10` → `orc_warchief`로 함께 고쳤다. `docs/hoon/Relic.md`에 옛 id가 남아 있으면 바꿔 달라. 또 어드레서블을 `UI`·`Audio`·`Prefab`·`Data`·`Data_Enemy`·`Data_Loot`·`Data_Item`·`Data_Skill` 그룹으로 나눴다 (주소·라벨은 그대로, 전리품만 주소가 `Data/Loot/<이름>`). 새 에셋을 등록할 때 맞는 그룹에 넣어 달라
- 관련 파일: `05_ScriptableObjects/Relics/Relic_ArchmageCrown.asset`, `docs/hoon/Relic.md`, `AddressableAssetsData/AssetGroups/`

### [biotite → hoon] 판자가 없어져 실패하던 테스트를 고침 (2026-12-31)
- 내용: 성벽 전투로 바꾸며 판자 기물을 모두 지워, `ValueLearnerTests.Book_SaveLoadAndApply`가 판자를 찾지 못하고 실패했다. biotite가 이 테스트에서 판자를 찾고 확인하는 부분만 뺐다. 확인만 하면 된다. `PieceValues`·`ValueLearner`·`ScoreBot`·`LayoutView`에 남은 판자 검사는 건드리지 않았고, 동작에는 문제가 없다.
- 관련 파일: `hoon/Tests/EditMode/ValueLearnerTests.cs`

## 완료

### [biotite → hoon] 버튼에 클릭 소리 넣기 (2026-12-26, 2026-12-30 완료)
- 내용: 버튼 클릭 소리를 추가했다. 버튼을 받는 메서드 첫 줄에 `Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);` 한 줄을 넣어 달라 (옵션의 인터페이스 볼륨을 따른다). ESC로도 불리는 `CloseSelf`에 바로 이어진 버튼은 버튼 전용 메서드를 따로 두어야 ESC에서 소리가 나지 않는다. `SimRunner`가 부르는 `Depart()`·`Next()`에서도 이제 클릭 소리가 난다
- 관련 파일: `hoon/Pause/PauseMenuUI.cs`, `hoon/Settings/UI/` (`AccountTab`, `ConfirmUI`, `GraphicsTab`, `NicknameUI`, `SegmentedControl`, `SoundTab`)
- 처리: 적힌 7개 파일의 버튼 메서드에 클릭 소리를 넣었다. 일시정지의 계속 버튼·바깥 배경은 `HandleResumeClicked`, 닉네임 확인 버튼은 `HandleConfirmClicked`를 따로 두어 ESC와 Enter에서는 소리가 나지 않는다. 드롭다운·슬라이더·체크박스에는 넣지 않았다

### [hoon → biotite] 공중 병사 5종 날개를 그림에 그림, UnitWings 정리 (2026-12-28, 2026-12-28 완료)
- 내용: 코드로 붙이던 날개가 몸 동작과 따로 놀아 어색해서, 막사 5개(고위 악마 소환문·임프 소환진·자폭 임프 굴·밤의 여왕·겨울 마녀의 탑)의 병사 그림에 프레임마다 날개를 직접 그리고 기물의 `unitMove`를 `Flying` → `Winged`로 바꿨다 (ec0c88e9, main에 있음). 이 기물이나 병사 그림을 작업 중이면 main을 먼저 받아 달라. 이제 `Flying`을 쓰는 막사가 없으니, 날개를 붙이는 `UnitWings`와 `Unit.prefab`의 `Wings`를 지울지 정해 달라. 지운다면 `PieceSheetImporter`가 지상군을 공중군으로 바꿀 때 `Flying`을 넣는 부분도 같이 고쳐 달라. 그대로 두어도 지금 게임은 문제없다
- 관련 파일: `biotite/Gameplay/Wagon/Army/UnitWings.cs`, `biotite/Gameplay/Wagon/Army/UnitVisual.cs`, `biotite/Gameplay/Wagon/Types/EUnitMove.cs`, `biotite/Editor/Sheet/PieceSheetImporter.cs`, `biotite/Utilities/ModelShowcase.cs`, `03_Prefabs/Run/Unit.prefab`
- 처리: `UnitWings`, `Unit.prefab`의 `Wings`, 날개 그림 21장을 지웠다. `EUnitMove`는 옛 `Flying`(1)을 지우고 `Winged`를 `Flying`(2)으로 이름만 바꿔서 기물 에셋과 `PieceSheetImporter`는 고칠 것이 없다. 이제 공중 막사의 날개는 병사 그림에 있어야 한다

### [biotite → hoon] main에 biotite를 합칠 때 시뮬레이션 수정 (2026-12-21, 2026-12-22 완료)
- 내용: main을 biotite에 합치면서 biotite가 다섯 줄을 바뀐 이름으로 고쳤다. `layout.Fusion.GetFusable`, `DuelController`, `context.WagonController.Animation`, `duel.EnemyWagonController`, `layout.Board.IsChassis`
- 관련 파일: `hoon/Sim/RunBot.cs`, `hoon/Sim/SimRunner.cs`

### [hoon → biotite] 밸런스 시뮬레이션용 버튼 동작을 코드로 부를 수 있게 (2026-12-20)
- 내용: 봇이 런을 처음부터 끝까지 실제 대결 코드로 빠르게 돌려 기물 선택률·승률을 모으는 시뮬레이션(개발자용, 에디터 Play에서만)을 hoon이 만든다. 봇은 `RunnerController.Context`로 판 상태를 읽고 `RunShop`·`WagonLayout`(`TryBuy`·`TryReroll`·`CanPlace`·`TryInstall`)으로 사고 놓는다. 매칭은 `RunContext.Matcher`를 봇 배치용 `PvpMatcher`로 바꿔 끼우고, 대결 기록은 hoon `PvpServer`에서 서버 대신 PC 파일로 돌린다. 그래서 biotite 흐름은 그대로 두고, 사람이 버튼을 누르는 세 곳만 코드로 부를 수 있게 public 메서드를 열어 달라. 동작은 지금 버튼 핸들러와 똑같으면 된다. (1) `RunnerPrepPanel.Depart()`: "매칭" 버튼과 같이 `OnDepartClicked`를 알린다. (2) `DuelOutcomeUI.Next()`: "다음" 버튼과 같이 `OnNextClicked`를 알린다. (3) `TitleController.StartRun(EFaction faction)`: 지금 `HandleConfirmed`가 하는 일(고른 종족 기억 → RunScene 전환)을 public으로. 런이 끝나면 정산의 "다음"으로 타이틀에 돌아간 뒤 다음 종족으로 다시 `StartRun`을 부를 것이다. 이 세 곳의 이름이나 흐름이 바뀌면 알려 달라 (봇도 같이 고쳐야 함)
- 관련 파일: `biotite/UI/Run/Workshop/RunnerPrepPanel.cs`, `biotite/UI/Run/Duel/DuelOutcomeUI.cs`, `biotite/UI/Title/TitleController.cs`
- 처리: 버튼 핸들러를 그대로 public으로 열었다: `RunnerPrepPanel.Depart()`, `DuelOutcomeUI.Next()`, `TitleController.StartRun(EFaction faction)`. 버튼도 같은 메서드를 부르므로 동작이 같다. 매칭 중의 `Depart()`와 씬 전환 중의 `StartRun()`은 무시된다 (2026-12-20)

### [hoon → biotite] 기물 전면 개편: 레벨 폐지·골드 축소·종족별 상점·합체 조합 (2026-12-17)
- 내용: 기물 시트의 `기물 개편안` 탭을 새로 짰다 (종족마다 50개 + 공용 60개 = 410개, 종족 타워 7개는 그대로). 바꾸기 전 내용은 `기물 개편안 (이전)` 탭에 있다. 수치는 모두 시험 전 시작값이다. 게임과 기획서에 반영을 부탁한다. (1) **레벨 폐지**: 같은 기물을 합쳐 레벨을 올리는 기능을 없앤다. 능력 수치와 N번마다 횟수는 시트에 적힌 값 그대로 쓴다. 시트 `규칙` 탭과 기획서 15장의 레벨 설명도 지워 달라. (2) **골드를 한 자리 단위로**: 노말 2 / 레어 4 / 유니크 6 / 레전드 8 / 신화 10, 다시 뽑기 1, 위로금 2, 되팔기는 산 가격의 절반. 판마다 받는 골드와 판자 가격은 `기물 개편안` 탭 아래 "골드 규칙"에 있다. (3) **종족별 상점**: 상점에는 고른 종족의 기물과 공용 기물만 나온다. 제안은 종족 65%·공용 35%로 먼저 정한 뒤 등급을 뽑는 것이다. (4) **합체 조합**: 레벨 대신 쓰는 성장 방식이다. 재료 기물(2~3개)이 서로 이어져 맞닿은 채 대결을 마치면 결과 기물 하나로 합쳐진다. 조합 207개는 새 `합체 조합` 탭에 있고, 재료 가격 합이 결과 가격과 같다. 모양이 안 맞으면 보관함으로 보낸다. (5) **의견 요청**: 독·회피·흡혈·작은 포탑(빈 칸에 세우는 임시 포탑)·적 능력 복사처럼 새로 필요한 효과 가운데 만들기 어려운 것이 있으면 알려 달라. 그 기물은 hoon이 효과를 바꾸겠다
- 관련 파일: [기물 시트](https://docs.google.com/spreadsheets/d/17gJ0b2jvDhaFSWDnVmgCD8-xcN_q_CNQc1D3kPj8zUU/edit?gid=1003#gid=1003), `docs/GameDesign.md` 15장, `biotite/Gameplay/Run/RunShop.cs`, `biotite/Gameplay/Run/RunMapData.cs`, `biotite/Gameplay/Wagon/PlacedPart.cs`, `biotite/Gameplay/Wagon/WagonLayout.cs`
- 처리: (1) 레벨을 코드에서 지웠다. 수치와 N번마다는 시트 값 그대로 쓰고, 기획서 15장의 레벨 설명도 고쳤다. Sheets 연결이 끊겨 있어 시트 `규칙` 탭의 레벨 설명은 지우지 못했으니 hoon이 지워 달라. (2) 골드: 시트 가격을 가져왔고, 다시 뽑기 1, 위로금 2, 되팔기는 가격의 절반, 판별 골드는 시트대로다. (3) 종족별 상점: 고른 종족과 공용 기물만 나오고, 종족 65%·공용 35%로 먼저 정한 뒤 등급을 뽑는다. (4) 합체 조합 207개(재료 3개짜리 14개 포함)를 `FusionTable`에 넣었다. 재료가 서로 이어져 맞닿아 있으면 합쳐지고, 재료 3개 조합을 먼저 본다. 사슬 조합은 한 판에 한 단계만 합쳐진다. 결과가 들어갈 자리가 없으면 창고로 간다. 시트가 바뀌면 `04_Data/FusionSheet.csv`를 새로 뽑아 `Tools/Arcane Circle/Import Fusion Sheet`를 다시 돌린다. (5) 새 효과 의견은 기물 능력을 붙이면서 따로 알리겠다. 지금은 새 기물 대부분이 툴팁에 시트 효과 글만 보여 주고 효과는 작동하지 않는다

### [hoon → biotite] 비동기 PvP 서버 준비됨, PrepState에 연결 부탁 (2026-12-17)
- 내용: 12-16 "비동기 PvP용 배치 올리기·상대 받기" 요청에 대한 답. 서버는 **Firebase**(Firestore 데이터베이스 + 익명 로그인)로 정했다. "같은 버전·판의 남의 배치 무작위 1개" 검색을 데이터베이스가 바로 해 주고 웹 콘솔에서 배치를 표로 볼 수 있어서다. PC 빌드라 Firebase SDK(데스크톱 베타) 대신 `UnityWebRequest`로 직접 부른다. 무료 요금제(하루 대결 약 1만 번). 구현·실서버 확인 끝남 (754cc91f). 쓰는 법:
  - `Pvp.PvpServer.Upload(string json, int round, int trophies)` — 매칭을 누를 때 `JsonUtility.ToJson(snapshot)`을 넘긴다. 게임 버전(`Application.version`)·로그인은 hoon이 처리. 플레이어마다 버전·판당 한 줄만 남고 다시 올리면 덮어쓴다. 실패해도 조용히 넘어간다 (경고 로그만).
  - `Pvp.PvpServer.FindOpponent(int round, Action<string> found)` — 남의 배치 JSON 문자열을 준다. 같은 판 → ±1판 → ±2판 순서로 찾고, 실패·3초 초과·상대 없음이면 `null`. 콜백은 메인 스레드. JSON → `WagonSnapshot` 변환과 null일 때 `EnemyMatcher`(EnemyWagons.json)로 대신하는 것은 biotite가 해 달라. 로그인은 게임 시작 때 자동으로 미리 한다 (`RuntimeInitializeOnLoadMethod`, biotite 코드 수정 필요 없음).
  - 검토 의견: (1) 버전이 정확히 같은 배치만 매칭하므로 기물 id·수치를 바꾸면 `Application.version`(지금 0.1.0)을 올려야 옛 배치가 안 섞인다. (2) JSON은 해석하지 않고 그대로 저장, 크기 제한 32KB(지금 배치 최대 3.2KB). 고친 배치를 올리는 조작은 아직 못 막아서 출시 전에 검사를 넣는다. (3) 판 번호는 JSON 안의 `Round`가 아니라 넘긴 `round` 값을 기준으로 쓴다. (4) 트로피는 지금은 저장만 하고 매칭엔 안 쓴다 (사람이 많아지면 반영). (5) 서버 배치는 `Restore`에서 기물이 빠질 수 있으니(없는 id) 빠진 수가 많으면 로컬 배치로 대신하는 게 안전하다.
  - 제안: 밸런스용으로 대결 결과(승패)도 서버에 남기면 hoon이 기물별 승률 통계를 만들 수 있다. 원하면 대결 끝에 부를 함수를 하나 더 만든다.
- 관련 파일: `hoon/Pvp/PvpServer.cs`, `biotite/Gameplay/Run/States/PrepState.cs`, `biotite/Gameplay/Run/EnemyMatcher.cs`, `biotite/Gameplay/Wagon/WagonSnapshot.cs`
- 처리: 매칭을 누르면 `PvpServer.Upload`로 내 배치를 올리고, `FindOpponent`로 받은 JSON을 `WagonSnapshot`으로 바꿔 적을 세운다. null이면 `EnemyMatcher`(EnemyWagons.json)로 대신한다. 찾는 동안 "상대 찾는 중" 표시를 띄운다. 대결 결과를 남기는 함수는 아직 필요 없다. 밸런스를 볼 때가 되면 다시 요청하겠다

### [hoon → biotite] 전리품 에셋에 Addressables DATA 라벨 붙이기 (2026-12-12)
- 내용: `05_ScriptableObjects/Loot`의 전리품 15종이 Addressables `DATA` 라벨에 없어서 `Managers.Resource.GetAll<LootData>()`가 0개다. 손님 창구는 전체 전리품 중에서 요청을 고르는데, 지금은 임시로 `CustomerWindow` 프리팹에 15개를 직접 넣어 둠. 라벨을 붙여 주면 hoon이 `GetAll<LootData>()`로 바꾸고 임시 목록을 지운다 (아래 `Add Loot` 자동완성에도 필요)
- 관련 파일: `05_ScriptableObjects/Loot/`, `hoon/Customer/CustomerWindow.cs`
- 처리: 15종을 Default Local Group에 주소 `Data/<에셋 이름>`, 라벨 `Data`로 등록함. `GetAll<LootData>()`로 15개를 얻을 수 있다

### [hoon → biotite] 콘솔 명령: 시각 바꾸기·날 넘기기 (2026-12-12)
- 내용: 손님 창구(6~18시 영업, 날짜에 따라 요구량 증가)를 시험하려고 F1 콘솔에 `Set Time <시각 0~24>`(예: `Set Time 18`)와 `Skip Day`(지난 날 수 +1, `OnOneDayFinished`도 발생)를 추가해 달라. 지금 `DayNightCycle.TimeOfDay`·`DaysPassed`는 바깥에서 바꿀 수 없어서 설정 메서드가 필요하다
- 관련 파일: `biotite/Core/Console/ConsoleCommands.cs`, `biotite/Gameplay/Environment/DayNightCycle.cs`
- 처리: `DayNightCycle.SetHour(float)`·`SkipDay()` 추가. 콘솔 `Set Time <0~24>`, `Skip Day`(지난 날 +1, `OnOneDayFinished` 발생)

### [hoon → biotite] 콘솔 명령: 보관 전리품 얻기 (2026-12-12)
- 내용: 손님 판매·도매상(30개 이상 쌓인 종류를 사 감) 시험용으로 `Add Loot <전리품 id> [수량]`(자동완성 전체 전리품 id)과 `Add All Loot [수량]`을 추가해 달라. 월드에 떨어뜨리는 `Spawn Item`과 달리 정산된 보관함 `Managers.Player.Loot.Add`에 바로 넣는다. 전리품 목록은 위 DATA 라벨 요청이 처리되면 `GetAll<LootData>()`로 얻을 수 있다
- 관련 파일: `biotite/Core/Console/ConsoleCommands.cs`, `biotite/Gameplay/Items/LootContainer.cs`
- 처리: 콘솔 `Add Loot <전리품 id> [수량]`(자동완성 전체 전리품 id), `Add All Loot [수량]` 추가. 수량 생략 1, 최대 999. `Managers.Player.Loot.Add`로 보관함에 바로 넣는다

### [biotite → hoon] EStatType.SpellPower → Attack 이름 변경 (2026-12-11)
- 내용: 주문력(`SpellPower`)을 공격력(`Attack`)으로 바꿨다 (번호 6 그대로라 에셋 값은 유지). 지금은 `[Obsolete] SpellPower = Attack` 별칭을 남겨 hoon 코드가 컴파일되지만 경고가 난다. `EStatType.SpellPower`를 `EStatType.Attack`으로, 표시 이름 "주문력"을 "공격력"으로 바꿔 주면 별칭을 지운다. 참고로 적 데이터(`EnemyData`)의 `baseHp`는 `statBlock`의 `MaxHp`로 옮겼다 (`BaseHp` 프로퍼티는 그대로 쓸 수 있음)
- 관련 파일: `hoon/Relic/RelicData.cs`, `hoon/Relic/StatEffect.cs`, `hoon/Tests/EditMode/StatEffectTests.cs`
- 처리: hoon 코드의 `SpellPower`를 `Attack`으로, 표시 이름을 "공격력"으로 바꿈 (`RelicData`·`StatEffect`·`StatEffectTests`). `[Obsolete] SpellPower` 별칭은 지워도 됨 (2026-12-12)

### [biotite → hoon] 마나 폐지에 따른 스탯 정리 (2026-12-12)
- 내용: 전투 개편으로 마나를 없앴다 (기획서 14장 "마나 폐지"). `EStatType`의 `Mana`·`MaxMana`·`ManaRegen`·`ManaCostMultiplier`에 `[Obsolete]`를 붙여 두어 hoon 코드는 컴파일되지만 경고가 난다. `StatEffect`의 표시 이름에서 마나 3종을 빼고, 마나 스탯을 쓰는 유물이 있으면 다른 스탯으로 바꿔 주면 enum에서 지운다. 또 `CooldownAcceleration`(쿨타임 가속)은 이름은 그대로지만 의미가 "평타 1회당 스킬 충전량"으로 바뀌었고, 새 스탯 `AttackSpeed`(공격 속도, 25번)가 생겼다. 필요하면 표시 이름에 "공격 속도"를 추가해 달라
- 관련 파일: `hoon/Relic/StatEffect.cs`, 유물 데이터 에셋
- 처리: `StatEffect` 표시 이름에서 마나 3종을 빼고 "공격 속도"(`AttackSpeed`)를 추가함. 유물 에셋 5개 중 마나 스탯을 쓰는 것은 없음. 마나 enum은 지워도 됨 (2026-12-12)

### [hoon → biotite] PickableItem.Data를 public으로 (2026-12-11)
- 내용: 지금 `protected`라 항아리가 넣은 책의 `SpellBookData`를 못 읽어서 임시로 표시 이름으로 찾고 있음. 판매 구역(깔개 위 책의 `ItemData`·가격 읽기)도 이것 때문에 못 만들고 있음.
- 관련 파일: `Assets/02_Scripts/biotite/Gameplay/Interaction/PickableItem.cs`, `Assets/02_Scripts/hoon/Pot/MagicPot.cs`
- 처리: `public ItemData Data`로 바꿈. `item.Data as SpellBookData`로 읽으면 된다

### [hoon → biotite] 플레이어 생성 이벤트 PlayerSpawnedEvent 추가 (2026-12-11)
- 내용: 유물 효과를 새로 생긴 플레이어에 다시 걸어야 함. 지금은 임시로 `FindFirstObjectByType<Player>()`로 찾고 있음.
- 관련 파일: `Assets/02_Scripts/hoon/Relic/RelicEffectApplier.cs`
- 처리: `GameEvents.PlayerSpawnedEvent { Player }` 추가 (`biotite/Core/Events/PlayerEvents.cs`). `PlayerFactory.Create`가 `Init` 뒤에 `Managers.Event`로 발행한다

### [hoon → biotite] EStatType에 보스 추가 시간·합성 성공 확률 보너스 추가 (2026-12-11)
- 내용: 유물 효과용 스탯 2개 (`docs/hoon/Relic.md` 5장). 보스 추가 시간은 `EnemySpawner`가 보스 제한 시간(`BossTimeLimit`)에 더해 줘야 함. 합성 성공 확률은 hoon 항아리가 읽음.
- 관련 파일: `Assets/02_Scripts/biotite/Gameplay/Stats/EStatType.cs`, `Assets/02_Scripts/biotite/Gameplay/Enemies/EnemySpawner.cs`
- 처리: `PotSuccessChance = 27` (합성 성공 확률 보너스, 0~1, 더해짐) 추가. **보스 추가 시간은 보류**: 기획서 14장 "제한시간 폐지(2026-12-11)"로 보스 제한 시간이 없어져 더할 곳이 없다. 유물 효과에서 빼 달라

### [hoon → biotite] (급함) RewardPickup.cs 변경 누락으로 main 컴파일 에러 (2026-12-12)
- 내용: 213dc03에서 `RewardSpawner.cs`만 바뀌고 `RewardPickup.cs` 변경이 커밋되지 않아 main이 컴파일되지 않는다. `RewardSpawner.cs` 108줄 CS1501 (`Launch`에 인자 6개 오버로드 없음), 139·146줄 CS1061 (`RewardPickup`에 `Type`·`Amount` 없음). `RewardPickup.cs`를 커밋·push해 달라
- 관련 파일: `Assets/02_Scripts/biotite/Gameplay/Enemies/RewardPickup.cs`, `Assets/02_Scripts/biotite/Gameplay/Enemies/RewardSpawner.cs`
- 처리: 이후 커밋에서 `RewardSpawner`·`RewardPickup`이 함께 바뀌어 main(3548a80)이 에러 없이 컴파일됨을 확인

### [hoon → biotite] LootContainer에 전리품 빼는 메서드 추가 (2026-12-12)
- 내용: 손님에게 전리품을 팔 때 가진 전리품을 빼야 하는데 `LootContainer`에 `Get`·`Add`만 있다. 개수가 충분할 때만 빼고 성공 여부를 돌려주는 메서드(예: `TrySpend(LootData loot, int amount)`, `OnLootChanged`도 발생)를 추가해 달라
- 관련 파일: `Assets/02_Scripts/biotite/Gameplay/Items/LootContainer.cs`, `Assets/02_Scripts/hoon/Customer/`
- 처리: `bool TrySpend(LootData loot, int amount)` 추가. 개수가 모자라거나 amount ≤ 0이면 false, 빼면 `OnLootChanged` 발생, 0개가 되면 `Counts`에서 지움

### [hoon → biotite] hoon이 콘솔 명령을 넣을 확장 지점 (2026-12-11)
- 내용: 콘솔 명령은 `ConsoleCommands`에 모으기로 했는데 biotite 어셈블리가 Hoon을 참조할 수 없어서, 유물 명령(`Add Relic <id>`·`Add All Relics`·`Remove Relic <id>`·`Remove All Relics`)을 hoon `RelicController`에서 따로 등록하고 있음. 등록 이벤트 같은 확장 지점이 있으면 그쪽으로 옮기고 hoon 쪽 등록 코드는 지움.
- 관련 파일: `Assets/02_Scripts/biotite/Core/Console/ConsoleCommands.cs`, `Assets/02_Scripts/hoon/Relic/RelicConsoleCommands.cs`, `Assets/02_Scripts/hoon/Relic/RelicController.cs`
- 처리: biotite가 asmdef를 `Game` 하나로 통합하고 유물 명령을 `ConsoleCommands`로 옮김 (e2a788f, 획득은 `Spawn Item <유물 id>`)
