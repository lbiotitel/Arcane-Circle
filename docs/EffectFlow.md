# 기물 효과의 흐름

이 문서는 기물 효과가 **어디서 시작해, 어디에 보관되고, 언제 쓰이는지**를 코드로 따라가는 글이다.

기물의 이름·수치는 시트가 기준이고, 여기 나오는 기물은 설명을 위한 예시다.

`파일:줄`은 2026-12-22 코드 기준이다. 경로는 `Assets/02_Scripts/biotite/Gameplay/` 아래다.


## 1. 한 장으로 보기

효과는 **은행(`EffectBank`) 한곳**에 모인다. 기물은 효과를 들고 있지 않다.

놓인 기물마다 은행에 **통장(`EffectAccount`)** 이 하나씩 있고, 필요할 때 자기 통장을 꺼내 본다.

```
      스탯 효과 (PassiveAbility)                사건 효과 (TriggerAbility)
      "늘 그렇다"                               "무슨 일이 일어나면"

      기물을 놓거나, 부서지거나,                 사건 줄(DuelEventQueue)에서
      강화가 바뀔 때마다                         사건을 꺼낼 때마다
                |                                         |
                v                                         v
      EffectBank.RefreshPassives                TriggerRunner.Handle
      통장을 비우고 다시 채운다                  맞는 능력을 찾아 실행한다
                |                                         |
                |                                         |  강화 효과면
                v                                         v
      +---------------------------------------------------------------+
      |  EffectBank (은행, 게임에 하나)                                 |
      |                                                               |
      |    포탑의 통장      걸린 효과 [ ... ]     쌓인 강화 [ ... ]       |
      |    막사의 통장      걸린 효과 [ ... ]     쌓인 강화 [ ... ]       |
      |    적 포탑의 통장   걸린 효과 [ ... ]     쌓인 강화 [ ... ]       |
      +---------------------------------------------------------------+
                                    |
                                    v
                    쏠 때, 맞을 때, 회복할 때 꺼내 쓴다
                         (Turret, Wagon, Unit, PartBody)
```


**두 칸의 차이가 가장 중요하다.**

| 통장의 칸 | 누가 넣나 | 언제 사라지나 |
|---|---|---|
| 걸린 효과 | 은행이 배치를 보고 | **다시 계산할 때마다** 비우고 새로 채운다. 준 기물이 부서지면 바로 사라진다 |
| 쌓인 강화 (`PartBoosts`) | 사건 효과가 | 정한 시간이 지나거나 대결이 끝날 때. 준 기물이 부서져도 **남는다** |


### 무엇이 어디에 저장되나

은행은 통장들을 모아 둔 곳이고, 실제 내용은 전부 통장 안에 있다. 강화도 통장 안의 한 칸(`PartBoosts`)이다.

`PartBoosts`는 얼마나 오래 가는지에 따라 다시 둘로 나뉜다.

- `duel`: 이번 대결에만. 시간이 지나거나 대결이 끝나면 사라진다
- `run`: 판이 끝날 때까지. 기물을 창고로 내리거나 합체해도 따라간다

통장에 녹이지 않고 `PartBoosts`를 따로 둔 이유는 두 가지다.

- **지우는 때가 다르다.** 다시 계산할 때 걸린 효과는 모두 비우지만, 강화는 그대로 둬야 한다
- **병사와 마차도 쓴다.** 이 둘은 통장이 없지만 강화는 받는다

| 얻은 것 | 저장되는 곳 |
|---|---|
| 기물의 스탯 강화 | 은행에 있는 그 기물의 통장 `EffectAccount.PartBoosts` |
| 병사 한 명의 스탯 강화 | 그 병사 `Unit.Boosts` |
| 마차 전체의 스탯 강화 | `WagonCombatStats.Boosts` |
| 체력, 보호막 | 기물의 몸 `PartBody` |
| 화상·독·무적 같은 상태이상 | `PartDuelState.Status` |
| 늘어난 부대 인원, 번 골드 | `PartDuelState` |


**약속 하나:** 포탑과 병사는 효과가 무엇인지 모른다.

포탑은 통장에서 숫자를 읽고, "쐈다"고 알릴 뿐이다. 그래서 새 효과를 만들어도 포탑 코드는 그대로다.


## 2. 클래스 그림

```
RunnerController ..> EffectBank                게임에 하나 만들어 두 마차가 함께 쓴다


EffectBank (은행)
 ◆── accounts : Dictionary<PlacedPart, EffectAccount>      놓인 기물마다 통장 하나
 ◆── rivals   : Dictionary<WagonBoard, WagonBoard>         누가 누구와 싸우는지
      Of(기물)                  통장을 꺼낸다
      Open(기물), Close(기물)   통장을 열고 없앤다
      RefreshPassives(바닥판)   걸린 효과를 다시 계산한다


EffectAccount (통장)
 ◆── effects                   걸린 효과와 그것을 준 기물, 배율
 ◆── stats                     기물에만 남는 숫자 (피해 한도, 부대 인원 …)
 ◆── PartBoosts                사건으로 쌓인 강화
      Power, HasWideReach, Aim, Mimicked     효과가 바꾼 성질
      Get(종류)                              숫자를 읽는다
      ModifyAttack, ModifyHit, ModifyHeal    걸린 효과들이 쪽지를 고치게 한다


WagonBoard ──> EffectBank      기물을 올리면 Open, 내리면 Close
PlacedPart                     자리, 회전, 성장, 대결 중 상태만 든다 (효과는 모른다)
PartBody   ──> EffectBank      EffectAccount => EffectBank.Of(Part)
Unit       ──> EffectBank      EffectAccount => effectBank.Of(Part)   (자기를 내보낸 막사의 통장)


WagonPartData (기물 에셋)
 ◆── PassiveAbility            누구에게 (범위, 종류, 태그)
 |     ◆── PassiveEffect       무엇을: StatPassive, AttackBonusPassive, AimPassive …
 ◆── TriggerAbility            언제, 무슨 조건이면, 누구에게
       ◆── TriggerEffect       무엇을: StatBoostEffect, ShieldEffect, SummonEffect …


DuelEventQueue (사건 줄)
      Raise(사건)   누구나 넣는다
      TryTake()     TriggerRunner만 꺼낸다
```


### PassiveEffect의 메서드 = 효과가 끼어들 수 있는 순간

효과를 만들 때는 **필요한 순간 하나만** 채우면 된다. 나머지는 비어 있어 아무 일도 하지 않는다.

| 메서드 | 순간 | 부르는 곳 |
|---|---|---|
| `Attach` | 다시 계산할 때, 통장에 붙을 때 | `EffectBank.cs:96` |
| `CollectStats` | 다시 계산할 때, 숫자를 모을 때 | `EffectBank.cs:224` |
| `CollectAbilities` | 대결이 시작될 때 | `TriggerList.cs:27` |
| `ModifyAttack` | 쏠 때 | `Turret.cs:249` · `UnitAttacker.cs:36` |
| `ModifyHit` | 맞을 때 | `Wagon.cs:279` · `Unit.cs:272` |
| `ModifyHeal` | 회복할 때 | `PartBody.cs:270` |
| `RedirectStatus` | 상태이상이 걸릴 때 | `InflictStatusEffect.cs:72` |


## 3. 은행은 언제 채워지나

### 통장을 열고 닫는다

기물을 바닥판에 올리면 통장이 열리고, 내리면 없어진다. `WagonBoard.cs:36`

```csharp
internal void Add(PlacedPart part)
{
    placed.Add(part);
    EffectBank.Open(part);
}
```

지난 적의 통장은 새 적을 세울 때 한꺼번에 지운다. `DuelController.cs:246`


### 걸린 효과를 다시 계산한다

기물을 놓기·옮기기·팔기, 대결 시작과 끝, 기물이 부서지거나 되살아날 때, 강화가 붙거나 끝날 때마다 **처음부터 다시** 계산한다.

지난번에 건 것을 하나씩 푸는 대신 모두 지우고 새로 건다. 그래서 "풀기"를 빠뜨리는 버그가 생기지 않는다.

`EffectBank.cs:73`

```csharp
public void RefreshPassives(WagonBoard board)
{
    foreach (PlacedPart part in board.Placed) Of(part).ClearPassives();
    AttachEffects(board, EEffectStep.Reach);
    AttachEffects(board, EEffectStep.Power);
    foreach (PlacedPart part in board.Placed) if (IsMimic(part.Data)) Of(part).Mimicked = FindMimicked(board, part);
    AttachEffects(board, EEffectStep.Normal);
    foreach (PlacedPart part in board.Placed) RefreshPartStats(board, part);
}
```

`ClearPassives`는 걸린 효과만 비운다. 쌓인 강화(`PartBoosts`)는 건드리지 않는다.


**왜 순서가 있나?**

"맞닿은 범위를 넓힌다"를 나중에 하면, 다른 기물들이 좁은 범위로 이미 계산을 끝낸 뒤다.

"수치 +50%"를 나중에 하면, 이미 원래 수치로 더해진 뒤다.

그래서 **범위(Reach) → 배율(Power) → 따라 하기 → 나머지(Normal)** 순서다.


### 누가 누구에게 주는지 찾는다

`EffectBank.cs:123`의 `PassivesOn`이 "이 기물에 지금 걸리는 패시브"를 찾는다. 두 군데를 본다.

1. **우리 바닥판**의 남은 기물이 가진 패시브 중 나에게 닿는 것
2. **상대 바닥판**(`RivalOf`)의 남은 기물이 가진 패시브 중 범위가 `Enemies`(모든 적)인 것

부서진 기물은 건너뛴다.

```csharp
if (giver.PartDuelState.IsBroken) continue;
```

이 한 줄 때문에, 기물이 부서지면 그 기물이 주던 효과가 저절로 사라진다.


## 4. 예시 하나: 스탯 효과

**수호석**: "맞닿은 기물이 한 번에 받는 피해가 최대 15"


### 그림

```
   [미리]  수호석을 놓는다
              |
              v
   WagonBoard.Add ──────────> EffectBank.Open          수호석의 통장이 열린다
              |
              v
   WagonLayout.NotifyChanged ─> EffectBank.RefreshPassives
                                       |
                                       |  포탑이 수호석과 맞닿아 있나?  예
                                       v
                              포탑의 통장에  DamageCap = 15


   [맞는 순간]  적이 포탑을 피해 40으로 때린다
              |
              v
   Wagon.HandlePartHit ─> Wagon.Strike ─> Wagon.Guard
                                              |
                                              |  통장에서 DamageCap을 꺼낸다 = 15
                                              v
                                       min(40, 15) = 15 만 깎인다
```


### ① 에셋에 적힌 것

```
PassiveAbility   area = 맞닿은 (Adjacent)
StatPassive      stat = DamageCap +15,  isPowerIgnored = 켬
```

`isPowerIgnored`는 "배율을 곱하면 이상해지는 값"에 켠다. 한도 15에 배율 1.6을 곱하면 24가 되어 오히려 나빠지기 때문이다.


### ② 숫자를 모은다

은행이 포탑에 걸리는 패시브를 돌며 숫자를 모아 통장에 넣는다. `EffectBank.cs:104`

```csharp
EffectAccount account = Of(part);
buffer.Clear();
account.AppendOwnStats(buffer);
buffer.RemoveAll(stat => stat.Type == EStatType.MaxHp);
GetReceivedBonuses(board, part, buffer);
account.PartBoosts.AppendTo(buffer);
account.SetStats(buffer);
```

값 하나는 이렇게 정해진다. `StatPassive.cs:59`

```
적힌 값  ×  준 기물의 배율(Power)  ×  센 개수  ×  놓아 둔 판 수(성장형만)
```


### ③ 맞을 때 꺼내 쓴다

`Wagon.cs:293`

```csharp
double cap = body.EffectAccount.Get(EStatType.DamageCap);
if (cap > 0d) amount = Math.Min(amount, cap);
```

마차는 "수호석"을 모른다. 맞은 기물의 통장에서 `DamageCap` 숫자만 읽는다.


### ④ 수호석이 부서지면

`WagonController.cs:218`에서 `CombatStats.Refresh()`가 은행에 다시 계산하라고 시킨다.

수호석이 `IsBroken`이라 건너뛰어지고, 포탑의 `DamageCap`은 0이 된다.


### 실제로 재 본 값

| 순간 | 포탑의 `DamageCap` | 때린 피해 | 깎인 체력 |
|---|---|---|---|
| 수호석이 있을 때 | 15 | 40 | **15** |
| 수호석이 부서진 바로 그 프레임 | 0 | | |
| 그 뒤 | 0 | 18 | **18** |


### 숫자를 꺼내 쓰는 곳은 세 군데다

| 어디에 담기나 | 누가 읽나 | 무엇이 들어가나 | 채우는 곳 |
|---|---|---|---|
| 통장의 `stats` | 기물 자신 | 부대 인원, 피해 한도, 반사 확률, 철갑 … | `EffectAccount.cs:80` |
| `Turret.Stats` | 포탑 | 공격력, 피해, 공격 속도, 사거리 … | `Turret.cs:136` |
| `Unit.Stats` | 병사 | 공격력, 체력, 흡혈 … | `Barracks.cs:75` |

어느 쪽인지는 `StatRoute`(`StatRoute.cs:7`)가 정한다. `PieceStats` 목록에 있으면 통장에만 남는다.

"쏘지 않음"(`HoldsFire`), "철갑"(`Piercing`)처럼 켜고 끄는 것도 숫자다. 0보다 크면 켜진 것으로 본다.


## 5. 예시 둘: 사건 효과

**전투 식량**: "맞닿은 막사의 병사가 나오면 4초 동안 속도 ×1.5"


### 그림

```
   막사가 병사를 내보낸다
        |
        v
   UnitArmy.Join ── Raise(UnitSpawned) ──>  [ 사건 줄 DuelEventQueue ]
                                                      |
                                                      |  0.05초 뒤
                                                      v
                                             TriggerRunner.Handle
                                                      |
             모든 능력에게 묻는다                       |
        +---------------------------------------------+
        |
        |-- 대장간      "10초마다"인데?                 아니오, 넘어간다
        |-- 불꽃 제단   "기물이 부서지면"인데?          아니오, 넘어간다
        +-- 전투 식량   "맞닿은 막사의 병사가 나오면"   맞다!
                              |
                              v
                      StatBoostEffect.Apply
                              |
                              v
                    그 병사의 PartBoosts에  "행동 빠르기 ×1.5, 4초"
                              |
                              |  OnChanged
                              v
                    UnitArmy.RefreshStats ─> 병사의 스탯을 다시 건다
```


### ① 에셋에 적힌 것

```
TriggerAbility    trigger = UnitSpawned    triggerArea = 맞닿은    triggerKinds = 막사
                  isUnitTargeted = 켬      기물이 아니라 그 병사에게
                  isQuiet = 켬             조용히
StatBoostEffect   stat = ActionSpeed ×1.5,  duration = 4
```


### ② 부대가 사건을 넣는다

`UnitArmy.cs:123`

```csharp
duelEventQueue.Raise(new DuelEvent(ETrigger.UnitSpawned, wagon.Side, unit.Part, unit.Position, unit, unit: unit));
```

부대는 전투 식량이 있는지 모른다. "이 막사에서 이 병사가 나왔다"고 줄에 넣고 끝이다.


### ③ 실행기가 꺼내 모든 능력에게 묻는다

`TriggerRunner.cs:80`

```csharp
RunningTrigger runningTrigger = triggerList[i];
if (!runningTrigger.ReactsTo(duelEvent) || !runningTrigger.Ability.Condition.IsMet(CreateContext(runningTrigger, duelEvent, null))) continue;
double amount = runningTrigger.Ability.IsAmountBased ? duelEvent.Amount : GetTimes(duelEvent);
if (runningTrigger.TryCount(amount, depth > 0, Clock)) TryFire(runningTrigger, duelEvent, depth);
```

```
ReactsTo    사건 종류, 우리 편인지, 기물 종류, 범위가 맞나?     아니면 넘어감
IsMet       조건이 맞나?                                        아니면 넘어감
TryCount    몇 번째인가? ("3번마다"면 3까지 쌓는다)             모자라면 넘어감
TryFire     발동!
```


### ④ 효과가 일한다

`StatBoostEffect.cs:21`

```csharp
StatModifier scaled = new StatModifier(stat.Type, stat.ModType, stat.Value * context.Scale);
if (isWholeRun) foreach (PartBody body in context.Targets) body.Boosts.AddRun(scaled);
else foreach (IStatusTarget receiver in context.Receivers) receiver.Boosts.AddDuel(scaled, duration, this, max);
```

`IStatusTarget`은 기물도 되고 병사도 된다. 같은 효과 하나로 둘 다 강화한다.

- 받는 쪽이 **기물**이면 `Boosts`는 은행에 있는 그 기물의 통장 안이다
- 받는 쪽이 **병사**면 `Boosts`는 병사가 직접 든다. 은행은 놓인 기물의 것만 보관하고, 병사는 쓰러지면 강화도 함께 사라지기 때문이다


### ⑤ 스스로 다시 계산된다

강화가 붙거나 끝나면 `PartBoosts.OnChanged`가 불리고, 듣고 있던 쪽이 스탯을 다시 건다.

효과가 "다시 계산해라"라고 따로 부를 필요가 없다. 4초가 지나 강화가 빠질 때도 같은 길이다.


### 실제로 재 본 값

| 시각 | 그 병사의 행동 빠르기 |
|---|---|
| 0.13초, 병사가 나옴 | 1.0 |
| 0.19초, 사건이 처리됨 | **1.5** |


### 사건을 넣는 곳

| 사건 | 넣는 곳 |
|---|---|
| 포탑이 쏨 `Fired` | `Turret.cs:196` |
| 병사가 공격함 `Fired` | `UnitAttacker.cs:40` |
| 병사가 나옴 `UnitSpawned` | `UnitArmy.cs:129` |
| 병사가 쓰러짐 `UnitDied` | `UnitArmy.cs:156` |
| 막사가 부대를 부름 `SquadOut` | `Barracks.cs:119` |
| 맞음·명중·치명타·처치 | `DuelController.cs:368` |
| 기물이 부서짐 `Broken` | `WagonController.cs:223` |
| 회복 `Restored` · 보호막 `Shielded` | `PartBody.cs:258` · `PartBody.cs:297` |
| 대결 시작 `DuelStart` | `TriggerRunner.cs:44` |


### 조용한 능력(`isQuiet`)은 왜 있나

능력이 발동하면 보통 "능력이 발동했다"(`Activated`)는 사건이 또 나간다. 거기에 반응하는 기물들이 있다.

병사 한 명이 나올 때마다 이 사건이 나가면 그 기물들이 지나치게 강해진다. 그래서 병사마다 일어나는 능력은 조용히 발동한다. 기물이 들썩이지 않고, `Activated`도 내지 않고, 한꺼번에 나온 병사 모두가 받는다.


### 끝없이 이어지지 않게 막는 것

효과가 사건을 만들고, 그 사건이 또 효과를 부를 수 있다. 네 가지로 막는다.

| 장치 | 뜻 | 곳 |
|---|---|---|
| `MAX_DEPTH` | 연쇄가 8단계를 넘으면 사건을 버린다 | `DuelEventQueue.cs:8` |
| `CHAIN_DELAY` | 사건은 0.05초 뒤에 처리한다 | `DuelEventQueue.cs:9` |
| `CHAIN_COOLDOWN` | 연쇄로는 같은 능력이 0.5초에 한 번만 | `RunningTrigger.cs:12` |
| `maxTimes` | 대결마다 쓸 수 있는 횟수 (능력마다 적음) | `TriggerAbility.cs:24` |


## 6. 예시 셋: 스탯 + 사건

**불꽃 제단**은 기물 하나가 두 가지를 다 가졌다.

- 스탯: "모든 포탑: 피해 +40%"
- 사건: "우리 기물이 부서지면, 모든 포탑 공격력 +15%"


### 그림

두 길이 **같은 포탑의 통장**에서 만난다.

```
                             불꽃 제단
                   +------------+------------+
                   |                         |
          스탯 "모든 포탑                사건 "기물이 부서지면
            피해 +40%"                    모든 포탑 공격력 +15%"
                   |                         |
   [배치가 바뀔 때마다]                [수호석이 부서졌다!]
                   |                         |
                   |                  WagonController.HandlePartBroken
                   |                         |  Raise(Broken)
                   |                         v
                   |                  TriggerRunner.Handle ─> Apply
                   |                         |
                   v                         v
     EffectBank.RefreshPassives       StatBoostEffect.Apply
                   |                         |
                   v                         v
     +--------------------------------------------------------+
     |  은행에 있는 포탑의 통장                                  |
     |                                                        |
     |    걸린 효과:  피해 +40%        쌓인 강화:  공격력 +15%   |
     |    (제단이 부서지면 사라짐)      (대결이 끝날 때까지 남음)  |
     +--------------------------------------------------------+
                                |
                                v
                     Turret.RefreshStats
                     둘을 합쳐 포탑 스탯에 건다
```


### ① 두 길이 합쳐지는 코드

`Turret.cs:136`

```csharp
bonuses.Clear();
if (!Part.Data.IsTower) body.EffectAccount.AppendOwnStats(bonuses);
body.Boosts.AppendTo(bonuses);
body.EffectBank.GetReceivedBonuses(layout.Board, Part, bonuses);
```

| 줄 | 가져오는 것 | 이 예시에서 |
|---|---|---|
| `AppendOwnStats` | 포탑 자기 스탯 | 공격력 2 |
| `Boosts.AppendTo` | **사건**으로 쌓인 강화 | 공격력 +15% |
| `GetReceivedBonuses` | 다른 기물이 주는 **스탯** 효과 | 피해 +40% |

포탑은 어느 것이 스탯에서 왔고 어느 것이 사건에서 왔는지 모른다. 모아서 자기 스탯에 걸 뿐이다.


### ② 다시 계산하게 만드는 코드

강화가 바뀌면 여기로 온다. `WagonCombatStats.cs:44`

```csharp
layout.EffectBank.RefreshPassives(layout.Board);
wagon.RefreshPartHp();
```

그다음 `RefreshActions`가 포탑·막사·병사에게 스탯을 다시 걸라고 시킨다.


### 순서 그림

```
WagonController     DuelEventQueue     TriggerRunner     StatBoostEffect     EffectBank(통장)     Turret
      |                   |                  |                  |                  |                |
  수호석 부서짐             |                  |                  |                  |                |
      |── Refresh ─────────────────────────────────────────────────────────────>|                |
      |                   |                  |                  |     걸린 효과를 다시 계산           |
      |── Raise(Broken) ->|                  |                  |                  |                |
      |                   |    0.05초         |                  |                  |                |
      |                   |<── TryTake ──────|                  |                  |                |
      |                   |                  |── Apply ───────->|                  |                |
      |                   |                  |                  |── AddDuel ─────->|                |
      |                   |                  |                  |                  |  공격력 +15%     |
      |<── OnChanged ──────────────────────────────────────────────────────────────|                |
      |── Refresh ─> RefreshActions ────────────────────────────────────────────────────────────->|
      |                   |                  |                  |                  |<── 꺼내 합침 ───|
```


### 실제로 재 본 값

포탑 하나를 지켜봤다. 공격력 × 피해가 한 발의 세기다.

| 순간 | 공격력 (사건) | 피해 (스탯) | 한 발의 세기 |
|---|---|---|---|
| 대결 시작 | 2.0 | **1.4** | 2.80 |
| 수호석이 부서지고 0.3초 뒤 | **2.3** | 1.4 | 3.22 |
| 제단이 부서진 바로 그 프레임 | 2.3 | **1.0** | 2.30 |
| 제단이 부서지고 0.3초 뒤 | **2.6** | 1.0 | 2.60 |

여기서 두 가지 성격이 그대로 보인다.

- **스탯**은 제단이 부서지자마자 사라졌다 (1.4 → 1.0). 다시 계산할 때 부서진 기물을 건너뛰기 때문이다.
- **사건**으로 쌓인 강화는 제단이 없어도 남았다 (2.3 그대로). 통장의 다른 칸에 있기 때문이다.

마지막 줄에서 공격력이 또 오른 것은, 제단이 **자기가 부서진 사건**에도 한 번 반응해서다. 부서진 기물은 다른 사건에는 반응하지 않는다. `RunningTrigger.cs:50`


## 7. 스탯의 특별한 모습: 순간 고치기

어떤 효과는 숫자를 미리 걸어 둘 수 없다. **쏘거나 맞는 바로 그 순간**에 끼어들어야 한다.

"상태이상에 걸린 적에게만 피해 +40%"는 누구를 쏘는지 알아야 하고, "쓰러질 피해를 버틴다"는 쓰러진 뒤에는 늦다.

이런 효과도 **스탯과 똑같이 은행이 통장에 넣어 둔다.** 다른 점은 숫자가 아니라 효과 자체를 넣어 뒀다가, 그 순간에 꺼내 부른다는 것이다.

```
① 쪽지를 새로 쓴다         hitDraft.Reset(body)
② 통장의 효과들에게 돌린다   body.EffectAccount.ModifyHit(hitDraft)     효과 A가 고침 → 효과 B가 고침
③ 적힌 대로 한다           hitDraft.Rate 를 피해에 곱한다
```

| 쪽지 | 순간 | 효과가 적을 수 있는 것 |
|---|---|---|
| `AttackDraft` (`AttackDraft.cs:9`) | 쏠 때 | 더할 값, 곱할 배율, 발 수, 행동력 할인, 대신 낼 체력, 마지막 공격인지 |
| `HitDraft` (`HitDraft.cs:4`) | 맞을 때 | 받는 피해 배율, 나눠 받을 기물, 한 번 버티는지 |
| `HealDraft` (`HitDraft.cs:28`) | 회복할 때 | 줄어들 회복, 넘치면 보호막이 되는지 |


### 예: 쌍도끼 투기장 "쓰러질 피해를 한 번 버티고, 그 뒤 피해가 는다"

**효과 클래스 하나**에 모든 내용이 들어 있다. `HitPassives.cs:36`

```csharp
public override void ModifyHit(HitDraft draft, PlacedPart giver, double scale)
{
    draft.IsSurviving = true;
}

public override void ModifyAttack(AttackDraft draft, double scale)
{
    if (draft.HasSurvived) draft.Add(EStatType.Damage, bonus * scale);
}
```

**맞을 때** 병사가 쪽지를 보고 따른다. `Unit.cs:268`

```csharp
hitDraft.Reset(this);
EffectAccount.ModifyHit(hitDraft);
double shield = Stats.GetValue(EStatType.Shield);
if (!isStandUsed && hitDraft.IsSurviving && amount - shield >= Hp)
```

**쏠 때** 병사는 "버텼다"는 사실만 적고, 효과가 그것을 보고 고친다. `UnitAttacker.cs:32`

```csharp
attackDraft.Reset(target, self.Position, self.Stats, self.Hp, self.MaxHp, attacks + 1);
attackDraft.HasSurvived = hasSurvived;
self.EffectAccount.ModifyAttack(attackDraft);
```

병사 코드에는 "쌍도끼 투기장"이 나오지 않는다.


### 포탑이 한 발을 쏘는 순서

`Turret.cs:165`

```
CanShoot       쏠 수 있나?  (부서짐, 기절, HoldsFire)
   v
FindTarget     누구를 노리나?  (통장의 Aim도 본다)
   v
PrepareShot    쪽지를 쓰고 통장의 효과들이 고친다      <- ModifyAttack
   v
TryPay         행동력을 낸다, 모자라면 HpCost만큼 체력으로
   v
Shoot          쪽지에 적힌 피해와 발 수로 쏜다
   v
Raise(Fired)   "쐈다"고 사건 줄에 넣는다               <- 여기서 사건 효과로 이어진다
```


### 기물이 한 대 맞는 순서

`Wagon.cs:246`

```
무적인가?            맞으면 끝
   v
반사 ReflectChance   통장에서 꺼낸 확률에 걸리면 돌려주고 끝
   v
회피 Evasion         통장에서 꺼낸 확률에 걸리면 피하고 끝
   v
쪽지를 쓰고 고친다   hitDraft.Reset -> ModifyHit
   v
받는 피해 배율       hitDraft.Rate × 기물의 DamageTaken
   v
Guard                통장의 DamageCap으로 자르고, 대신 받을 기물이 있으면 나눈다
   v
체력을 깎는다        보호막 -> 체력 순서
   v
사건을 넣는다        "맞았다, 명중했다, 처치했다"        <- 여기서 사건 효과로 이어진다
```


## 8. 새 기물을 만들 때

먼저 **언제**인지만 정하면 길이 나온다.

```
늘 그런가?                       -> 패시브 + StatPassive           코드 없음
어떤 공격만 세지나?              -> 패시브 + AttackBonusPassive     코드 없음
누구를 노리는지 바뀌나?          -> 패시브 + AimPassive             코드 없음
무슨 일이 일어난 "뒤"인가?       -> 능력 (사건 고르고 효과 고르기)   대부분 코드 없음
쏘거나 맞는 "그 순간"인가?       -> PassiveEffect를 새로 만들어 ModifyAttack이나 ModifyHit 하나만 채움
```

**새 코드가 필요할 때 손대는 곳은 한 군데다.**

예를 들어 "맞을 때 10% 확률로 피해 절반"이라면 `HitPassives.cs`에 클래스 하나를 더한다. (아래는 예시라 실제 코드에는 없다)

```csharp
[Serializable]
public class LuckyGuardPassive : PassiveEffect
{
    [SerializeField] private float chance = 0.1f;

    public override void ModifyHit(HitDraft draft, PlacedPart giver, double scale)
    {
        if (Random.value < chance) draft.Rate *= 0.5d;
    }

    public override string Describe(double scale) => $"{chance * 100f:0}% 확률로 피해 절반";
}
```

은행·포탑·병사·마차 코드는 건드리지 않는다. 기물 편집기에서 패시브의 효과로 고르면 바로 걸린다.


## 9. 무엇이 어디로 갔나 (예전 ETrait 41종)

예전에는 `ETrait`라는 이름표를 기물에 붙이고, 포탑·병사·요새 곳곳에서 `if (이름표가 있으면)`으로 확인했다. 그래서 효과 하나를 이해하려면 여러 파일을 뒤져야 했다.

지금은 이름표가 없다. 모두 스탯, 사건, 순간 고치기 중 하나로 옮겼다.

| 예전 이름표 | 지금 | 방법 |
|---|---|---|
| UnitShield, UnitLeech, UnitRegen, Frenzy | 병사 스탯 `ShieldRate`, `Leech`, `RegenRate`, `Frenzy` | 스탯 |
| SquadSize, SpawnHaste, DamageCap, ChanceUp, QuickCount, DeathDouble, DiceAdvantage, DiceReroll | 기물 스탯 `SquadSize`, `SpawnHaste`, `DamageCap`, `ChanceBonus`, `CountCut`, `DeathDouble`, `DiceAdvantage`, `DiceReroll` | 스탯 |
| Reflect, ShieldThorns, ArmorPierce, Silenced | 기물 스탯 `ReflectChance`, `ShieldThorns`, `Piercing`, `HoldsFire` | 스탯 |
| HuntWeakest, BackRow, Hunter, Ambush, Siege, UnitGuard | `AimPassive` (+ 이동 속도, `SpawnsBehind`) | 스탯(성질) |
| PowerUp, WideReach, Mimic, ShareStatus, SellGrow | `AbilityPowerPassive`, `WideReachPassive`, `CopyNeighborPassive`, `BorrowStatusPassive`, `SellPriceGrowthPassive` (`PlacedPassives.cs`) | 스탯(성질) |
| SpawnGuard, Sprint, Veteran, Gather | 능력 "병사가 나오면 …" | 사건 |
| DreadAura | 능력 "0.5초마다 …" | 사건 |
| BloodPay, SelfDestruct, Overheat | `ModifyAttack` | 순간 고치기 |
| DamageShare, LastStand, PoisonFrailty | `ModifyHit` | 순간 고치기 |
| Wither, OverhealShield | `ModifyHeal` | 순간 고치기 |
| StatusProxy | `RedirectStatus` | 순간 고치기 |


## 10. 코드를 읽는 순서

처음 읽는다면 이 순서를 권한다. 앞의 것을 알면 뒤의 것이 쉽게 읽힌다. 모두 `Wagon/` 아래다.

1. `Abilities/EffectAccount.cs`: 통장에 무엇이 들어 있는지
2. `Abilities/EffectBank.cs`의 `RefreshPassives`부터 `PassivesOn`까지: 통장을 채우는 곳
3. `Turret/Turret.cs`의 `CollectBonuses`: 스탯과 사건이 합쳐지는 곳
4. `Runner/Wagon.cs`의 `HandlePartHit`부터 `Guard`까지: 맞을 때 꺼내 쓰는 곳
5. `Abilities/Trigger/Runtime/DuelEventQueue.cs`: 사건 줄
6. `Abilities/Trigger/Runtime/TriggerRunner.cs`의 `Handle` → `TryFire` → `Apply`: 사건을 처리하는 순서
7. `Abilities/Trigger/Effects/Support/StatBoostEffect.cs`: 사건이 강화를 넣는 곳
8. `Abilities/Passive/Effects/HitPassives.cs`의 `SurviveOncePassive`: 순간 고치기 예 하나
