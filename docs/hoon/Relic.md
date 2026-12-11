# 유물 설계 (hoon)

기준: `docs/GameDesign.md` 9장 (유물 진열장·상점·슬롯머신)을 2026-12-11 hoon 결정으로 바꿈. 강화·장착·슬롯 확장은 **없음**.

## 1. 규칙
- 유물은 **한 번 얻으면 영구**. 얻는 즉시 효과가 적용되고 오두막 진열장에 나타난다. 같은 유물은 다시 얻지 않는다 (후보에서 빠짐).
- 등급: 노말 · 레어 · 유니크 · 레전드 (`EItemGrade`, 13장 아이템 등급).
- **획득처** (유물마다 여러 개 가능, 예시이며 늘어날 수 있음)
  - 확률형: 항아리 합성, 슬롯머신, 상점 진열 — 그 시설이 동작할 때 유물마다 정한 확률로 굴림
  - 이벤트형: 특정 단계 보스 처치 (`BossDefeatedEvent.Id`), 나중에 처치 수·보유 골드 등
- **효과** (예시이며 늘어날 수 있음): 플레이어 스탯(주문력·골드 획득 등), 프리즘 적 확률(`PrismChance`), 보스 추가 시간, 항아리 성공 확률 등.

## 2. 연출
**획득 팝업** (`RelicAcquirePopup`): 배경 어둡게 → "새 유물 획득!" 배너 → 뒤에서 도는 빛살 + 가운데 3D 모델 팝인·자전 → 이름(등급 색)·효과 설명 → 0.8초 뒤 "F 확인". F로 닫음. 여러 개면 대기열로 하나씩.
- F를 누른 프레임에 닫으면 같은 F가 상호작용으로 다시 들어가므로 `LateUpdate`에서 닫는다.
- 트윈은 unscaled time.

**진열장** (`RelicCabinet`): 데이터베이스 순서대로 받침대에 유물 모델. 없는 유물은 **빈 받침대** (상호작용 없음).
**살펴보기** (`RelicInspectUI`): 받침대에서 F → 그 유물만 화면 가운데 크게, 마우스 드래그로 회전 (세로 ±60°), 옆에 이름·등급·효과. F·Esc로 닫음.
- 두 창 모두 `RelicPreviewStage`(전용 레이어·카메라·조명 → RenderTexture)로 모델을 보여 준다.

## 3. 구조 (`Assets/02_Scripts/hoon/Relic/`, namespace `Relics`, UI는 `Relics.UI`)
```
RelicData : ItemData (SO)                RelicDatabase (SO) — 진열 순서 = 목록 순서, Addressables Data/RelicDatabase
 ├ [SerializeReference] List<RelicEffect>   RelicEffect (abstract): Apply(StatContainer, source) / Describe
 │                                           └ StatEffect (EStatType, EStatModType, value)
 └ [SerializeReference] List<RelicSource>   RelicSource (abstract, 표시용)
                                             ├ ChanceSource (ERelicSource, chance)
                                             └ EventSource (abstract): Matches(evt)
                                                └ BossSource (bossId)
 인스펙터 ⋮ 메뉴: "효과 추가/스탯", "획득처 추가/시설 확률", "획득처 추가/보스 처치"

HoonManagers (hoon/Core, 전역 루트) ─ Relics: RelicCollection (순수, TDD)
 RelicCollection: All, Owned, OnAcquired, Acquire, Has, TryRoll(ERelicSource, roll), LoadOwned(ids)
   TryRoll: 미보유 후보의 확률을 차례로 쌓아 roll이 든 구간의 유물 (합 넘으면 꽝)
 RelicGranter: EventManager 구독 → EventSource.Matches → Acquire (HoonManagers가 생성)
 RelicController (씬): RelicEffectApplier(플레이어 찾으면 전부 적용, 획득 시 적용) + RelicAcquirePresenter
 RelicCabinet ─ RelicDisplay(IInteractable, 빈 받침대는 판정 꺼짐) → RelicInspectUI
 RelicModel: 모델 생성·크기 맞춤 (진열장·미리보기 공용)
 RelicPreviewStage: y -5000 전용 카메라 → RenderTexture (cameraType = Preview: RetroFilter가 알파를 덮지 않게)
 MagicPot → Relics.Acquire(Relics.TryRoll(Pot, roll)) 한 줄. 상점·슬롯머신은 아직
 RelicTestAltar: 테스트용, F로 아직 없는 유물 순서대로 지급
 RelicConsoleCommands (F1 콘솔, RelicController가 등록): Add Relic <id> · Add All Relics · Remove Relic <id> · Remove All Relics
   지우기는 RelicCollection.Remove → OnRemoved → 효과 해제·받침대 비움 (디버그용)
```

### 확장 규칙 (중복 줄이기)
1. 확률형 획득처 추가 = `ERelicSource` 값 하나 + 시설에서 `TryRoll` 한 줄. 굴림·후보·중복 제외는 `RelicCollection`에만.
2. 이벤트형 획득처 추가 = `EventSource` 하위 클래스 하나. 구독은 `RelicGranter` 한 곳.
3. 효과 추가: 수치형은 `StatEffect`에 스탯 고르기 (스탯이 없으면 biotite에 `EStatType` 요청), 그 밖의 효과는 `RelicEffect` 하위 클래스 하나.
4. 얻은 뒤 처리(효과·팝업·진열장·저장)는 모두 `OnAcquired` 구독. 획득처는 연출을 모른다.
5. 설명 문구는 `RelicEffect.Describe()`·`RelicSource.Describe()`에서 만든다.
6. 효과 source는 유물 SO. 유물은 영구라 떼는 일은 없고, 플레이어가 새로 생기면 가진 유물 전부 다시 적용.

## 4. 결정 기록
- **효과 = 다형성 클래스** (`SerializeReference`, 결정 1의 C안). 지금은 `StatEffect`만 만들고 나머지는 필요할 때.
- **보관 = `HoonManagers`** (결정 2의 C안). `[RuntimeInitializeOnLoadMethod]`로 hoon이 스스로 만든다. biotite는 Hoon 어셈블리를 참조할 수 없어 `PlayerProgress.Relics`는 불가.
  - **변경 가능**: 팀원이 VContainer 도입을 제안함 (아직 안 씀). 도입하면 `HoonManagers` 대신 LifetimeScope에 `RelicCollection`을 등록하고 생성자 주입으로 바꾼다. 그래서 `RelicCollection`·Presenter는 `HoonManagers`를 직접 부르지 않고 생성자로 받게 짠다.
- 유물 목록은 `RelicDatabase` SO 하나를 Addressables `Data/RelicDatabase`(라벨 `Data`)로 둔다 (진열 순서가 필요해서 `GetAll` 대신).
- 저장은 가진 유물 id 목록 (저장 시스템 만들 때).

## 5. biotite 요청
- `EStatType`에 보스 추가 시간, 합성 성공 확률 보너스 추가 + `EnemySpawner`가 보스 제한 시간에 더하기
- 플레이어 생성 이벤트 (`PlayerSpawnedEvent`) — 전까지 `FindFirstObjectByType<Player>()`

## 6. 임시 에셋 (교체 예정)
AI 생성 에셋은 쓰지 않는다. 진짜 에셋은 사용자가 준다. 지금 임시본:
- 유물 모델 `03_Prefabs/Relic/Models/`: 해골 촛대·약병 세트·버섯 촛불 (WitchPotionShopPack FBX), 마력 보주·대마법사의 왕관 (기본 도형, 재질 `06_Art/Materials/Relic/`). 교체는 `RelicData.prefab`만 바꾸면 됨
- 진열장 `03_Prefabs/Relic/RelicCabinet.prefab`: 기본 도형 + 상점 나무 재질, 3단 × 4칸 = 12 받침대
- 빛살 `10_UI/Relic/RelicRays.png`: 스크립트로 그린 텍스처
- UI 프리팹 `03_Prefabs/Relic/UI/` (Addressables `UI/RelicAcquirePopup`, `UI/RelicInspectUI`): 단색 패널

## 7. 시험용 유물 5종 (수치·획득처 임시)
| 유물 | 등급 | 효과 | 획득처 |
|---|---|---|---|
| 해골 촛대 | 노말 | 주문력 +20% | 항아리 5% |
| 약병 세트 | 노말 | 정수 획득 +30% | 상점 5%, 항아리 3% |
| 버섯 촛불 | 레어 | 프리즘 대상 확률 +2%p | 슬롯머신 3% |
| 마력 보주 | 유니크 | 전 속성 +40%, 크리티컬 확률 +5%p | 항아리 1% |
| 대마법사의 왕관 | 레전드 | 피해 ×1.5 | `breakable_stage10` 보스 |
