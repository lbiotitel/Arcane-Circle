# 손님 창구 설계 (hoon)

기준: `docs/GameDesign.md` 손님 시스템(hoon 담당), 전리품 판매로 골드 획득. 2026-12-12 hoon 결정. 느낌은 페이퍼 플리즈(창구에서 한 명씩 처리) + 셸다이버식 판매 연출.

## 1. 규칙
- 오두막 **창구**(동쪽 벽 구멍)에 손님이 한 명씩 온다. 요청을 보고 **수락 / 거절**한다.
- **영업 시간**: 낮(기본 6~18시)에만 연다. 밤이 되면 셔터가 내려가고 손님이 오지 않는다.
  - biotite `DayNightCycle`에 낮 여부 이벤트가 없어서, 창구가 `TimeOfDay`(0~1)를 보고 자체 영업 시간으로 판단한다.
  - 낮에 열릴 때마다 **하루 손님 수(기본 5명)**로 다시 채운다. 남은 손님은 다음 날로 넘어가지 않는다.
- **다음 손님 부르기**: 손님이 떠난 뒤 창구 옆 **벨**(상점 벨 모델)을 F로 누르면 다음 손님이 온다. 응대 중·영업 종료·남은 손님 0이면 반응 없음.
- **요청 종류** (나중에 늘어남)
  - **전리품 사기**: 손님이 가진 전리품 중 한 종류를 1~5개(가진 개수 이하) 사 간다. 골드 = 전리품 기본가 × 개수.
  - **마법서 팔기**: 손님이 플레이어에게 마법서를 판다. 판매가 = 마법서 기본가 × **0.8**. 산 책은 손에 들린다.
  - 종류마다 **가중치**(기본 전리품 7 : 마법서 3)로 뽑는다. 지금 만들 수 없는 종류(예: 가진 전리품 없음)는 후보에서 빠진다.
  - 마법서 목록은 상점과 같이 스킬이 있는 마법서 전체 (`Managers.Resource.GetAll<SpellBookData>()`).
- **수락 조건**: 전리품은 요청 개수 이상 가졌을 때, 마법서는 골드가 판매가 이상일 때. 안 되면 수락 버튼이 흐려지고 거절만 가능.
- **거절**하면 손님이 떠나고 남은 손님 수는 그대로 한 명 줄어든 상태다.
- 거래 중에 밤이 되면 그 거래는 끝까지 하고 손님이 떠난 뒤 셔터를 내린다.

## 2. 연출
**손님 입장·퇴장** (`CustomerView`): 창구 옆에서 걸어 들어와 창구 앞에 선다(DOTween 이동 + 살짝 통통). 떠날 때는 반대쪽으로 걸어 나간다. 스프라이트 + Animator + biotite `SpriteBillboard`.

**대화창** (`CustomerDialog`, 월드 스페이스 TMP): 창구 위에 말풍선 판.
- 요청 문구 (예: "고블린 귀 3개를 사고 싶어요. 36G 드릴게요.")
- 수락·거절 버튼: 1인칭이라 커서 없이 **버튼을 바라보고 F** (`CustomerChoiceButton`, 상점·벨과 같은 조작). 안내 문구 "수락" / "거절", 못 하면 "전리품 부족" / "골드 부족".
- 대화창이 뜰 때 팝(스케일 0 → 1.1 → 1), 닫힐 때 줄어듦.

**전리품 판매 "촤라락"** (`LootThrowEffect`):
1. 수락하면 전리품을 먼저 한꺼번에 뺀다 (`LootContainer.TrySpend`, biotite 요청).
2. 플레이어 몸쪽(카메라 아래 0.4m 앞)에서 전리품 아이콘 빌보드가 **요청 개수만큼** 손님 손으로 하나씩 날아간다. `DOJump` 포물선, 간격은 처음 0.12초에서 점점 짧아짐(최소 0.04초).
3. 하나가 손님에게 닿을 때마다: 손님 쪽 작은 튐, 골드 숫자 증가, 짤랑 효과음(닿을 때마다 피치 조금씩 올림).
4. 골드는 닿을 때마다 나눠서 지급해 HUD 골드도 같이 오른다. 마지막 개에서 남은 몫까지 줘서 합계가 정확히 `Gold`와 같게 한다.
5. 끝나면 대화창 자리에 합계 "+36G"를 크게 펀치 스케일로 보여 주고, 0.6초 뒤 손님 퇴장.

**마법서 구매**: 골드를 빼고 카운터 위에 책을 만든 뒤 `HoldItemRequestedEvent`로 손에 들린다 (상점 `ShopTable.Deliver`와 같은 방식).

**영업 표시**: 벨 옆 작은 판에 "오늘 손님 3/5". 밤에는 셔터가 내려가며(0.8초) 판이 "영업 종료"로 바뀐다. 낮이 되면 셔터가 올라간다.

**효과음 슬롯** (비워 둠, 진짜 에셋은 사용자가 줌): 벨, 손님 입장, 전리품 던짐, 골드 짤랑, 합계, 거절, 셔터.

## 3. 구조 (`Assets/02_Scripts/hoon/Customer/`, namespace `Customer`)

**다형성 방식** (2026-12-12 결정): 요청이 자기 수락 행동을 갖고, 종류별 등장 규칙은 창구 인스펙터의 `SerializeReference` 목록(`CustomerRequestSource`)으로 둔다. 새 종류 = `XxxRequest` + `XxxRequestSource` 두 클래스를 추가하고 목록에 넣으면 끝, 기존 코드는 고치지 않는다.

```mermaid
classDiagram
    class CustomerRequest {
        <<abstract>>
        +string Text*
        +string AcceptLabel
        +string DeclineLabel
        +bool CanAccept(PlayerProgress progress)*
        +UniTask Accept(CustomerContext context)*
    }
    class LootRequest {
        +LootData Loot
        +int Count
        +double Gold
    }
    class SpellBookOffer {
        +SpellBookData Book
        +double Price
    }
    class CustomerContext {
        +PlayerProgress Progress
        +Transform Customer
        +Transform Counter
    }
    class CustomerCatalog {
        +IReadOnlyList~SpellBookData~ Books
    }
    class CustomerRequestSource {
        <<abstract, Serializable>>
        -float weight
        +CustomerRequest TryCreate(PlayerProgress, CustomerCatalog, Random)*
    }
    class LootRequestSource {
        -int maxCount
    }
    class SpellBookOfferSource {
        -double priceScale
    }
    class CustomerRequestGenerator {
        +CustomerRequest Create(PlayerProgress progress, Random random)
    }
    class CustomerQueue {
        +int Total
        +int Remaining
        +bool IsOpen
        +void SetOpen(bool open)
        +bool TryTakeNext()
    }
    class CustomerWindow {
        -List~CustomerRequestSource~ sources
        -DayNightCycle dayNight
        -float openHour
        -float closeHour
        -int customersPerDay
    }
    CustomerRequest <|-- LootRequest
    CustomerRequest <|-- SpellBookOffer
    CustomerRequestSource <|-- LootRequestSource
    CustomerRequestSource <|-- SpellBookOfferSource
    LootRequestSource ..> LootRequest : 만듦
    SpellBookOfferSource ..> SpellBookOffer : 만듦
    CustomerRequestGenerator --> CustomerRequestSource : 가중치 추첨
    CustomerRequestGenerator --> CustomerCatalog
    CustomerRequest ..> CustomerContext
    CustomerWindow --> CustomerRequestGenerator
    CustomerWindow --> CustomerQueue
    CustomerWindow ..> CustomerRequest : await Accept
```

- **완료 (EditMode 테스트 `CustomerTests` 24개 통과)**: `CustomerRequest`·`LootRequest`·`SpellBookOffer`(문구·수락 조건·`Accept`), `CustomerContext`, `CustomerCatalog`, `CustomerRequestSource`·`LootRequestSource`·`SpellBookOfferSource`, `CustomerRequestGenerator`(만들 수 있는 출처만 후보, 가중치 비율로 추첨), `CustomerQueue`.
  - `Accept`는 연출이 섞여 EditMode 테스트 대상이 아님. `LootRequest.Accept`는 지금 전리품을 빼고 골드를 한 번에 줌 (`// 임시`, 던지기 연출 붙일 때 바꿈).
  - 가진 전리품은 `PlayerProgress.Loot.Counts`(정산된 보관함)에서 읽는다.
- **창구 MonoBehaviour (12-12 완료, CottageShopTest Play 확인)**: `CustomerWindow`(흐름·영업 시간·셔터), `CustomerWindowView`+`CustomerWindowPresenter`(MVP: 대화창 문구·[팔기/사기]·[거절] 칸·표지판), `CustomerChoice`(대화창 UI 칸 + BoxCollider, 조준점으로 겨누고 F, 못 고르면 흐림·`BlockedReason` 안내), `CustomerBell`(탁상 벨 F), `CustomerActor`(무작위 외형 8종, `IsWalking`으로 걸어옴·떠남), `LootThrowEffect`(아이콘 촤라락 + 손님 머리 위 골드 숫자, 닿을 때마다 골드 몫 지급). 3D 도장은 삭제, 대화창은 손님 머리 위 말풍선.
- 손님 비율 (12-12): 전리품 5 : 마법서 5 : 도매상 1 (만들 수 있는 손님끼리 비율).
  - 전리품 손님: 가졌는지 상관없이 전체 전리품 중 1종을 `1~5개 × 1.15^지난 날 수`개 요구 (부족하면 [팔기] 막힘, 대화 중 바뀌면 다시 갱신).
  - 도매상: 30개 이상 쌓인 종류가 있을 때만, 그 종류의 20~50%를 기본가 ×0.8로 사 감 (`BulkLootRequestSource` → `BulkLootRequest`).
  - 던지기 연출: 던지는 시간 = 1초(10개 이하)~5초(10만 개 이상), 개수 10배마다 +1초. 아이콘 수 = min(개수, 시간 × 초당 40), 많으면 아이콘 하나가 여러 개분 골드를 실음. 풀 40개 미리 생성, `throwEase` InOutSine, 효과음 `sfxMinGap` 0.05초. 30만 개도 동시 비행 35개·평균 160fps.
  - 진행도는 날짜(`DayNightCycle.DaysPassed`) 기준 — biotite에 저장되는 최고 단계가 없어서.
  - 임시: 전리품 목록은 `CustomerWindow.loots`(프리팹에 15개). Loot 에셋이 Addressables `DATA` 라벨에 들어가면 `GetAll<LootData>()`로 교체.
- 남은 것: 효과음 키, 진짜 에셋, 조사(을/를) 처리, GameScene 배치(biotite와 조율).
- **`CustomerWindow`** 상태: `Closed` → (낮) `Empty` → (벨) `Arriving` → `Talking` → (수락) `await request.Accept(context)` / (거절) → `Leaving` → `Empty`. `Empty`·`Leaving` 중 밤이 되면 `Closed`.
  - 준비는 상점처럼 `Managers.Resource.LoadAsync(DATA)`를 기다린 뒤 마법서 목록으로 `CustomerCatalog`·생성기를 만든다.
  - 매 프레임 `TimeOfDay × 24`가 `[openHour, closeHour)` 안인지 보고 바뀌면 `CustomerQueue.SetOpen`, 셔터·표지판 갱신.

## 4. 씬 배치 (먼저 `CottageShopTest`에서)
- GameScene 동쪽 벽(x 5.7)의 창구 구멍과 `CustomerTest` 스프라이트는 **biotite가 넣은 것**이라 GameScene은 건드리지 않는다. 테스트 씬에서 완성한 뒤 GameScene 배치는 biotite와 조율.
- 프리팹 `03_Prefabs/Customer/CustomerWindow.prefab`: 손님 서는 자리, 입장·퇴장 지점, 대화창, 벨, 표지판, 셔터, 던지기 시작점은 런타임에 카메라 기준.
- 임시 에셋: 손님은 `MiniPrinceMan` 스프라이트(×1.9, 키 약 1.6m), 셔터는 `Wall_Prop_Door_Simple`, 벨은 기본 도형 탁상 벨(상점 Gold·Brass 재질), 도장 재질 `06_Art/Materials/Customer/`.
- 12-12 겉모습 완성 (스크립트 없음): 프리팹 원점 = 벽 안쪽 면·구멍 가운데 바닥, +Z가 바깥. 구멍 기준 1.7×2m(창턱 0.63m, GameScene과 같음).
  - 안쪽: `Counter`(상판 0.75m), `Bell`(콜라이더), `Sign`(창구 위 벽 "오늘 손님 5 / 5"), `Dialog`(손님 머리 위 말풍선 월드 캔버스, 꼬리 + 문구 + 수락·거절 칸, `UI_Px_Panel` + Galmuri11), `CounterPoint`, `ThrowEffect`.
  - `Outside`(z = 벽 두께, 프리팹 0.62): `Shutter`(구멍을 막는 판, 열림 = 위로 2.1m 올라감, 닫힘 = 위에서 내려옴), `CustomerSpot`(밖 0.35m), `EnterPoint`(-3m)·`ExitPoint`(+3m), `Customer`(미리보기용).
  - CottageShopTest (12-12 GameScene으로 새로 복사): GameScene 동쪽 벽 창구 구멍(안쪽 면 x 5.33, 가운데 z 0)에 배치, Y 90°, `Outside` z 0.62(프리팹 기본). biotite 시험용 `CustomerTest`·`MiniSkeleton_0`은 이 씬에서만 끔.

## 5. 결정 기록
- 2026-12-12: 마법서 판매가 기본가 × 0.8. 손님은 낮에만, 밤엔 창구 닫힘. 다음 손님은 벨로 부름. 수락·거절은 월드 대화창.
- 하루 손님 5명, 가중치 7:3, 전리품 최대 5개는 임시값.
- 2026-12-12: 요청 구조는 다형성 방식 (분기·데이터 주도와 비교 후 결정).

## 6. biotite 요청 (`docs/Request.md`)
- `LootContainer.TrySpend(LootData, int)` — 전리품 판매에 필요.
- (급함) `RewardPickup.cs` 커밋 누락으로 main 컴파일 에러 — 풀려야 테스트·Play 가능.

## 7. 미결
- 손님 외형 종류·대사 다양화, 요청 종류 추가(이벤트형 손님 등).
- 마법서 판매 등급 확률 (지금은 전체에서 균등).
- 하루 손님 수·`lootChance` 실제 밸런스.
