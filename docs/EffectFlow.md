# 기물 효과의 흐름

이 문서는 기물 효과가 **어디서 시작해, 누구에게 걸리고, 어디서 실행되는지**를 코드로 따라가는 글이다.

기물의 이름·수치는 시트가 기준이고, 여기 나오는 기물은 설명을 위한 예시다.

`파일:줄`은 2026-12-21 코드 기준이다.


## 1. 한 장으로 보기

효과는 딱 **세 가지 방법**으로만 움직인다.

| 방법 | 언제 | 쉽게 말하면 | 예 |
|---|---|---|---|
| **숫자** | 기물을 놓거나 옮길 때 미리 | "너는 이제 공격력 +20%야" | 수호석, 무덤 파는 자 |
| **사건** | 대결 중 무슨 일이 일어난 뒤 | "병사가 나왔대. 그럼 빠르게 해 줄게" | 전투 식량, 구울 굴 |
| **고치기** | 쏘거나 맞거나 회복하는 바로 그 순간 | "잠깐, 그 쪽지 내가 좀 고칠게" | 쌍도끼 투기장, 속죄의 벽 |


전체 길은 이렇다.

```
기물 에셋 (WagonPartData)
 |
 +- rules     = PassiveAbility    "누구에게"  +  PassiveEffect  "무엇을"
 |    |
 |    +- 숫자    --> 스탯 주머니(StatContainer)에 들어감 --> 포탑·병사·기물이 값을 읽음
 |    |
 |    +- 고치기  --> 받는 기물의 effects 목록에 들어감 --> 쏠 때·맞을 때·회복할 때 불림
 |
 +- abilities = TriggerAbility  "언제·조건·누구에게"  +  TriggerEffect  "무엇을"
      |
      +- 사건    --> TriggerRunner가 사건 줄(DuelEventQueue)을 보다가 맞으면 실행
```


**가장 중요한 약속 하나:** 포탑과 병사는 효과가 무엇인지 모른다.

포탑은 "쏜다"고 알리고, 쪽지를 내밀고, 자기 스탯을 읽을 뿐이다. 그래서 새 효과를 만들어도 포탑 코드는 그대로다.


## 2. 클래스 그림

```
WagonPartData (기물 에셋)
 ◆-- PassiveAbility
 |     area          어느 범위에            (맞닿은, 주변 8칸, 자기, 모든 적 …)
 |     kinds, tags   어떤 기물에게
 |     per           몇 배로                (맞닿은 포탑마다 …)
 |     ◆-- PassiveEffect (부모)
 |           <-- StatPassive          숫자 하나를 더한다
 |           <-- AttackBonusPassive   조건에 맞는 공격만 세진다
 |           <-- AimPassive           노리는 대상을 바꾼다
 |           <-- AbilityPowerPassive, WideReachPassive, CopyNeighborPassive …   (PlacedPassives.cs)
 |           <-- PayWithHpPassive, SelfDestructPassive …            (AttackPassives.cs)
 |           <-- SurviveOncePassive, GuardNeighborPassive …            (HitPassives.cs)
 |
 ◆-- TriggerAbility
       trigger       어떤 사건에
       condition     무슨 조건이면
       target…       누구에게
       ◆-- TriggerEffect (부모)
             <-- StatBoostEffect, InflictStatusEffect, ChangeHpEffect, SummonEffect …


PlacedPart (마차에 놓인 기물 한 개: 자리·회전·성장)
 ◆-- AppliedPassives       걸린 규칙의 결과, 효과를 "받는" 쪽
 ◆-- PartDuelState   대결 중 상태 (IsBroken, Status, SquadBonus, Gold)


AppliedPassives
   Power, HasWideReach, Aim   효과가 바꾼 성질
   Get(종류)                  기물에만 남는 숫자를 읽는다
   effects                    걸려 있는 고치기 효과 목록


DuelEventQueue (사건 줄)
   Raise(사건)     누구나 넣는다
   TryTake()       TriggerRunner만 꺼낸다
```


### PassiveEffect의 메서드 = 효과가 끼어들 수 있는 순간

효과를 만들 때는 **필요한 순간 하나만** 채우면 된다. 나머지는 비어 있어 아무 일도 하지 않는다.

| 메서드 | 순간 | 부르는 곳 |
|---|---|---|
| `Attach` | 조립이 바뀔 때, 받는 기물에 붙을 때 | `PassiveResolver.cs:50` |
| `CollectStats` | 조립이 바뀔 때, 숫자를 모을 때 | `PassiveResolver.cs:144` |
| `CollectAbilities` | 대결이 시작될 때 | `TriggerList.cs:26` |
| `ModifyAttack` | 쏠 때 | `Turret.cs:284` · `UnitAttacker.cs:36` |
| `ModifyHit` | 맞을 때 | `Wagon.cs:243` · `Unit.cs:238` |
| `ModifyHeal` | 회복할 때 | `PartBody.cs:244` |
| `RedirectStatus` | 상태이상이 걸릴 때 | `InflictStatusEffect.cs:63` |


## 3. 시작점: 규칙은 언제, 어떻게 걸리나

기물을 놓기·옮기기·돌리기·팔기, 대결 시작, 기물이 부서지거나 되살아날 때, 능력으로 강화될 때마다 **처음부터 다시** 계산한다.

지난번에 건 것을 하나씩 푸는 대신 모두 지우고 새로 건다. 그래서 "풀기"를 빠뜨리는 버그가 생기지 않는다.


### 코드: `PassiveResolver.Refresh` (`PassiveResolver.cs:30`)

```csharp
foreach (PlacedPart part in board.Placed) part.Rules.Clear();   // ① 모두 지운다
AttachEffects(EEffectStep.Reach);                               // ② 닿는 범위부터
AttachEffects(EEffectStep.Power);                               // ③ 그다음 수치 배율
foreach (PlacedPart part in board.Placed)
    if (IsMimic(part.Data)) part.Rules.Model = FindModel(part); // ④ 따라 할 기물 찾기
AttachEffects(EEffectStep.Normal);                              // ⑤ 나머지 전부
foreach (PlacedPart part in board.Placed) RefreshPartStats(part); // ⑥ 숫자 모으기
```


**왜 순서가 있나?**

룬 새긴 판자는 "맞닿은 범위"를 8칸으로 넓힌다. 이걸 나중에 하면, 다른 기물들이 좁은 범위로 이미 계산을 끝낸 뒤다.

황금 판자는 "수치 +50%"를 준다. 이것도 나중에 하면, 이미 원래 수치로 더해진 뒤다.

그래서 **범위 → 배율 → 나머지** 순서다.


### 코드: `AttachEffects` (`PassiveResolver.cs:42`)

```csharp
foreach (PlacedPart part in board.Placed)                                             // 받는 기물마다
    foreach ((PlacedPart giver, PassiveAbility rule, WagonBoard home) in RulesOn(part))    // 그 기물에 걸리는 규칙마다
    {
        double amount = rule.GetAmount(home, giver);                 // 몇 배인지 센다
        if (amount == 0d) continue;                                  // 셀 것이 없으면 안 건다
        foreach (PassiveEffect effect in rule.Effects)
            if (effect.Step == step) effect.Attach(part, giver, amount);
    }
```

여기서 **"누가 누구에게 주나"**가 정해진다. `giver`가 주는 기물, `part`가 받는 기물이다.


### 코드: `RulesOn` (`PassiveResolver.cs:58`)

"이 기물에 지금 걸리는 규칙"을 찾는다. 두 군데를 본다.

1. **우리 마차**의 남은 기물들이 가진 규칙 중 나에게 닿는 것
2. **상대 마차**의 남은 기물들이 가진 규칙 중 범위가 `Enemies`(모든 적)인 것

부서진 기물(`IsBroken`)은 건너뛴다. 그래서 기물이 부서지면 그 기물이 주던 효과가 저절로 사라진다.


### 코드: `PassiveAbility.Affects` (`PassiveAbility.cs:33`)

"나에게 닿나?"를 정하는 곳이다. 종류·태그·등급·이름을 차례로 보고, 마지막에 자리(`IsInArea`)를 본다. 하나라도 어긋나면 걸리지 않는다.


### 코드: `Attach`가 하는 일 (`PassiveEffect.cs:28`)

```csharp
public virtual void Attach(PlacedPart receiver, PlacedPart giver, double amount)
{
    receiver.Rules.AddEffect(this, giver, giver.Rules.Power * amount);
}
```

기본은 받는 기물의 `effects` 목록에 **(효과, 준 기물, 배율)** 세 개를 묶어 넣어 두는 것이다. 아직 실행되지 않는다. 나중에 쏘거나 맞을 때 꺼내 쓴다.

성질을 바로 바꾸는 효과만 이 메서드를 새로 쓴다. 예를 들어 `AimPassive`(`PlacedPassives.cs:92`)는 `receiver.Rules.Aim |= aim;` 한 줄이다.


## 4. 방법 하나: 숫자

### 예: 수호석 "맞닿은 기물이 한 번에 받는 피해가 최대 15"

에셋에는 이렇게 적혀 있다.

```
규칙   area = 맞닿은
효과   StatPassive( DamageCap, +15, ignoresPower = true )
```


**① 모은다**: `CollectRuleStats` (`PassiveResolver.cs:141`)

걸리는 규칙을 돌며 효과마다 `CollectStats`를 부른다. `StatPassive`가 값을 계산해 목록에 넣는다.


**② 값을 계산한다**: `StatPassive.Evaluate` (`StatPassive.cs:42`)

```csharp
stat.Value * (ignoresPower ? 1d : giver.Rules.Power)   // 적힌 값 × 준 기물의 배율
           * rule.GetAmount(board, giver)        //         × 센 개수
           * (growing ? giver.Growth : 1)        //         × 놓아 둔 판 수
```

`ignoresPower`는 "배율을 곱하면 이상해지는 값"에 켠다. 피해 한도 15에 배율 1.6을 곱하면 24가 되어 오히려 나빠지기 때문이다. 인원·횟수·한도가 그렇다.


**③ 담는다**: `AppliedPassives.SetStats` (`AppliedPassives.cs:61`)

기물에 남는 숫자만 골라 `AppliedPassives`의 `stats` 주머니에 넣는다. 밖에서는 `Get`으로만 읽는다(`AppliedPassives.cs:44`).


**④ 쓴다**: `Wagon.Guard` (`Wagon.cs:257`)

```csharp
double cap = body.Part.Rules.Get(EStatType.DamageCap);
if (cap > 0d) amount = Math.Min(amount, cap);
```

요새는 "수호석"을 모른다. 자기 기물의 `DamageCap` 숫자만 읽는다.


### 숫자가 담기는 주머니는 세 개다

| 주머니 | 누가 읽나 | 무엇이 들어가나 | 채우는 곳 |
|---|---|---|---|
| `AppliedPassives.stats` | 기물 자신 | 부대 인원, 피해 한도, 반사 확률, 철갑 … | `PassiveResolver.cs:75` |
| `PartBody.Stats` | 포탑 | 공격력, 공격 속도, 사거리 … | `Turret.cs:116` |
| `Unit.Stats` | 병사 | 공격력, 체력, 흡혈, 나올 때 보호막 … | `UnitArmy.cs:225` |

어느 주머니로 갈지는 두 가지로 정해진다.

- `StatPassive`의 `receiver`: 기물이 받나, 그 기물의 병사가 받나
- `AppliedPassives.PartStats` 목록 (`AppliedPassives.cs:12`): 여기 있으면 기물에만 남는다


**켜고 끄는 것도 숫자다.** "쏘지 않음"(`HoldsFire`), "철갑"(`Piercing`), "뒷줄에서 나옴"(`SpawnsBehind`)은 0보다 크면 켜진 것으로 본다. 따로 만들 것 없이 같은 길을 쓴다.


## 5. 방법 둘: 사건

### 사건 줄(DuelEventQueue)이란

대결에 **딱 하나** 있는 줄이다. 누구나 사건을 넣고, `TriggerRunner`만 꺼낸다.

만드는 곳은 `RunnerController` (`RunnerController.cs:86`)이고, 두 마차와 대결에 같은 것을 나눠 준다(DI).


```
 넣는 쪽                              줄                    꺼내는 쪽

 포탑   "쏨"          --Raise-->
 병사   "공격함"      --Raise-->   [ 사건 · 사건 · 사건 ]  --TryTake-->  TriggerRunner
 부대   "병사 나옴"   --Raise-->                                          |
 대결   "맞음 처치"   --Raise-->                                          ▼
   ▲                                                              맞는 능력을 찾아 실행
   +------------ 효과가 또 사건을 넣을 수 있다 (연쇄) <-------------------+
```


### 넣는 곳

| 사건 | 넣는 곳 |
|---|---|
| 포탑이 쏨 `Fired` | `Turret.cs:213` |
| 병사가 공격함 `Fired` | `UnitAttacker.cs:40` |
| 병사가 나옴 `UnitSpawned` | `UnitArmy.cs:84` |
| 병사가 쓰러짐 `UnitDied` | `UnitArmy.cs:108` |
| 막사가 부대를 부름 `SquadOut` | `Barracks.cs:68` |
| 맞음·명중·치명타·처치 | `DuelController.cs:313` |
| 회복 `Restored` · 보호막 `Shielded` | `PartBody.cs:232` · `PartBody.cs:267` |
| 대결 시작 `DuelStart` | `TriggerRunner.cs:42` |


### 예: 전투 식량 "맞닿은 막사의 병사가 나오면 4초 동안 속도 ×1.5"

에셋에는 이렇게 적혀 있다.

```
능력   trigger      = UnitSpawned        병사가 나오면
       triggerArea  = 맞닿은,  막사만
       targetsUnit  = true               기물이 아니라 그 병사에게
       quiet        = true               조용히
효과   StatBoostEffect( 행동 빠르기 ×1.5, 4초 )
```


처음부터 끝까지 따라가 보자.


**① 병사가 나온다**: `UnitArmy.Spawn` (`UnitArmy.cs:58`)

```csharp
events.Raise(new DuelEvent(ETrigger.UnitSpawned, wagon.Side, unit.Part, unit.Position, unit, unit: unit));
```

부대는 전투 식량이 있는지 모른다. "이 막사에서 이 병사가 나왔다"고 줄에 넣고 끝이다.


**② 다음 프레임에 꺼낸다**: `TriggerRunner.Tick` (`TriggerRunner.cs:61`)

```csharp
Events.Advance(deltaTime);
while (Events.TryTake(out DuelEvent duelEvent, out int depth)) Handle(duelEvent, depth);
```


**③ 모든 능력에게 물어본다**: `Handle` (`TriggerRunner.cs:74`)

대결 중인 능력 하나는 `RunningTrigger` 하나다. 몇 번 셌고 몇 번 발동했는지 스스로 들고 있어, 실행기는 차례로 물어보기만 한다.

```
ReactsTo   횟수가 남았고 사건 종류·진영·범위·기물 종류가 맞나?   → 아니면 넘어감   (RunningTrigger.cs:56)
IsMet      조건이 맞나?                                          → 아니면 넘어감
TryCount   몇 번째인가? (3번마다면 3까지 쌓음)                   → 모자라면 넘어감 (RunningTrigger.cs:73)
TryFire    발동!
```

전투 식량은 `ReactsTo`에서 "사건을 일으킨 막사가 나와 맞닿아 있나?"를 통과해 발동한다.


**④ 확률과 골드를 본다**: `TryFire` (`TriggerRunner.cs:112`)

능력에 `delay`가 있으면 바로 실행하지 않고 `delayed` 목록에 넣었다가 시간이 되면 실행한다. 종자 막사의 "10초 뒤 정예"가 이 길이다.


**⑤ 누구에게 줄지 정하고 실행한다**: `Apply` (`TriggerRunner.cs:126`)

```csharp
TriggerContext context = CreateContext(ability, duelEvent, ability.FindTargets(center, duelEvent.Part));   // 받을 것을 담는다
...
foreach (TriggerEffect effect in ability.Ability.Effects) if (active) effect.Run(context);
```

`targetsUnit`이 켜져 있으면 `context.Receivers`에 **그 병사 하나**가, 꺼져 있으면 범위 안의 **기물들**이 담긴다.


**⑥ 효과가 일한다**: `StatBoostEffect.Apply` (`StatBoostEffect.cs:22`)

```csharp
foreach (IStatusTarget receiver in context.Receivers) receiver.Boosts.AddDuel(scaled, duration, this, max);
context.Wagon.WagonStats.Refresh();
```

`IStatusTarget`은 병사도 되고 기물도 된다. 그래서 같은 효과 하나로 둘 다 강화할 수 있다.

효과는 실행기(`TriggerRunner`)를 모른다. 사건을 알릴 때는 `context.Raise(...)`, 다른 능력을 베끼거나 앞당길 때는 `context.Abilities`에 부탁한다.


**⑦ 병사가 빨라진다**

`Refresh`가 병사의 스탯을 다시 건다. 병사는 평소처럼 자기 `ActionSpeed`를 읽어 움직이고 때린다.

4초가 지나면 `Unit.TickSelf` (`Unit.cs:150`)에서 강화가 빠지고, 스탯을 다시 건다.


### 한눈에 보는 순서 그림

```
UnitArmy          DuelEventQueue        TriggerRunner        StatBoostEffect        Unit
   |                  |                   |                   |               |
   |- Raise(나옴) --->|                   |                   |               |
   |                  |<-- TryTake -------|                   |               |
   |                  |--- 사건 --------->|                   |               |
   |                  |                   |- ReactsTo? 맞음   |               |
   |                  |                   |- TryFire          |               |
   |                  |                   |- Apply -- Run --->|               |
   |                  |                   |                   |- AddDuel ---->|
   |                  |                   |                   |- Refresh ---->| 스탯 다시 걸림
   |                  |                   |                   |               | 4초 뒤 풀림
```


### `quiet`(조용한 능력)은 왜 있나

능력이 발동하면 보통 "능력이 발동했다"(`Activated`)는 사건이 또 나간다. 거기에 반응하는 기물들이 있다.

병사 한 명이 나올 때마다 이 사건이 나가면 그 기물들이 지나치게 강해진다. 그래서 병사마다 일어나는 능력은 조용히 발동한다.

- 기물이 들썩이지 않는다
- `Activated` 사건을 내지 않는다
- 연쇄 대기가 없어, 한꺼번에 나온 병사 모두가 받는다


### 끝없이 이어지지 않게 막는 것

효과가 사건을 만들고, 그 사건이 또 효과를 부를 수 있다. 네 가지로 막는다.

| 장치 | 뜻 | 곳 |
|---|---|---|
| `MAX_DEPTH` | 연쇄가 8단계를 넘으면 사건을 버린다 | `DuelEventQueue.cs:8` |
| `CHAIN_DELAY` | 사건은 0.05초 뒤에 처리한다 | `DuelEventQueue.cs:9` |
| `CHAIN_COOLDOWN` | 연쇄로는 같은 능력이 0.5초에 한 번만 | `RunningTrigger.cs:12` |
| `maxTimes` | 대결마다 쓸 수 있는 횟수 (능력마다 적음) | `TriggerAbility.cs:23` |


## 6. 방법 셋: 고치기

어떤 효과는 **일이 끝난 뒤가 아니라 바로 그 순간**에 끼어들어야 한다.

"피해를 2배로"는 이미 쏜 뒤에는 늦다. "쓰러질 피해를 버틴다"도 쓰러진 뒤에는 늦다.

그래서 순간마다 **쪽지**를 하나 만들고, 걸린 효과들이 돌아가며 고치게 한다.

```
① 쪽지를 새로 쓴다         attackDraft.Begin(...)
② 효과들에게 돌린다        Part.Rules.ModifyAttack(attackDraft)     → 효과 A가 고침 → 효과 B가 고침
③ 적힌 대로 한다           attackDraft.Get(피해, 1)
```


| 쪽지 | 순간 | 효과가 적을 수 있는 것 |
|---|---|---|
| `AttackDraft` (`AttackDraft.cs:9`) | 쏠 때 | 더할 값·곱할 배율, 발 수, 행동력 할인, 대신 낼 체력, 마지막 공격인지 |
| `HitDraft` (`HitDraft.cs:4`) | 맞을 때 | 받는 피해 배율, 나눠 받을 기물, 한 번 버티는지 |
| `HealDraft` (`HitDraft.cs:28`) | 회복할 때 | 줄어들 회복, 넘치면 보호막이 되는지 |


### 예: 쌍도끼 투기장 "쓰러질 피해를 한 번 버티고, 그 뒤 피해 +100%"

**효과 클래스 하나**에 모든 내용이 들어 있다 (`HitPassives.cs:39`).

```csharp
public override void ModifyHit(HitDraft draft, PlacedPart giver, double scale)
{
    draft.Survives = true;                                          // 맞을 때: "버틴다"고 적는다
}

public override void ModifyAttack(AttackDraft draft, double scale)
{
    if (draft.HasSurvived) draft.Add(EStatType.Damage, bonus * scale);   // 쏠 때: 버틴 병사면 세게
}
```


**맞을 때**: `Unit.ApplyDamage` (`Unit.cs:234`)

```csharp
hitDraft.Begin(this);                                        // ① 쪽지를 새로 쓰고
Part.Rules.ModifyHit(hitDraft);                                    // ② 효과들이 고치고
if (!standUsed && hitDraft.Survives && amount - shield >= Hp)   // ③ 적힌 대로 한다
{
    standUsed = true;
    amount = shield + System.Math.Max(0d, Hp - 1d);     // 체력 1이 남을 만큼만 맞는다
}
```


**쏠 때**: `UnitAttacker.TryAttack` (`UnitAttacker.cs:32`)

```csharp
attackDraft.Begin(target, self.Position, self.Stats, self.Hp, self.MaxHp, attacks + 1);
attackDraft.HasSurvived = hasSurvived;            // 병사는 사실만 적는다
self.Part.Rules.ModifyAttack(attackDraft);        // 효과가 그 사실을 보고 고친다
```

병사 코드에는 "쌍도끼 투기장"이 나오지 않는다. "버텼는지"를 적고, 적힌 대로 할 뿐이다.

자폭 병사도 같다. 효과가 "마지막 공격"(`IsLast`)이라고 적으면 병사는 `IsSpent`만 켜 두고(`UnitAttacker.cs:41`), 날아가던 공격이 닿은 뒤에 쓰러진다(`Unit.cs:132`). 먼저 쓰러지면 공격도 함께 사라져 피해가 들어가지 않기 때문이다.


### 포탑이 한 발을 쏘는 순서

`Turret.Tick` (`Turret.cs:183`)

```
CanShoot       쏠 수 있나?  (부서짐·기절·HoldsFire)
   ▼
FindTarget     누구를 노리나?  (표식 → Aim → 가까운 공중군 → 가까운 적)
   ▼
PrepareShot    쪽지를 쓰고 효과들이 고친다            ← ModifyAttack이 불리는 곳
   ▼
TryPay         행동력을 낸다, 모자라면 HpCost만큼 체력으로
   ▼
Shoot          쪽지에 적힌 피해·발 수로 쏜다
   ▼
Raise(Fired)   "쐈다"고 사건 줄에 넣는다              ← 여기서 "사건"으로 이어진다
```


### 기물이 한 대 맞는 순서

`Wagon.Strike` (`Wagon.cs:239`)

```
무적인가?            맞으면 끝
   ▼
반사 (ReflectChance) 확률에 걸리면 돌려주고 끝
   ▼
회피 (Evasion)       확률에 걸리면 피하고 끝
   ▼
쪽지를 쓰고 고친다   hitDraft.Begin → ModifyHit            ← 검은 죽음, 속죄의 벽
   ▼
받는 피해 배율       hitDraft.Rate × 기물의 DamageTaken
   ▼
Guard                한도(DamageCap)로 자르고, hitDraft.Guardian이 나눠 받는다
   ▼
Absorb               보호막 → 체력 순서로 깎인다
   ▼
RaiseHit             "맞았다·명중했다·처치했다"를 사건 줄에 넣는다
```


## 7. 한 기물이 두 방법을 함께 쓰는 모습

역병 가마솥은 사건과 고치기를 함께 쓴다.

```
능력(사건)     3초마다  →  적 앞줄에 독·역병을 건다

규칙(고치기)   모든 적 기물  →  부식돼 있으면 회복 -10%
```

규칙 쪽을 보자. 범위가 `Enemies`라서 **상대 마차의** `RulesOn`이 이 규칙을 찾아 상대 기물의 `effects`에 넣는다.

상대 기물이 회복하려는 순간 `PartBody.Restore` (`PartBody.cs:239`)가 쪽지를 돌리고, `CorrodeHealCutPassive` (`HitPassives.cs:120`)이 이렇게 고친다.

```csharp
if (draft.Target.Status.Has(EStatus.Corrode)) draft.Cut += ratio;
```

가마솥이 부서지면 상대 마차가 규칙을 다시 계산하고(`DuelController.cs:401`), `IsBroken`이라 걸리지 않게 된다.


## 8. 새 기물을 만들 때

먼저 **언제**인지만 정하면 길이 나온다.

```
늘 그런가?                       → 규칙 + StatPassive          코드 없음
어떤 공격만 세지나?              → 규칙 + AttackBonusPassive    코드 없음
누구를 노리는지 바뀌나?          → 규칙 + AimPassive            코드 없음
무슨 일이 일어난 "뒤"인가?       → 능력 (사건 고르고 효과 고르기)   대부분 코드 없음
쏘거나 맞는 "그 순간"인가?       → PassiveEffect를 새로 만들어 ModifyAttack·ModifyHit 하나만 채움
```


**새 코드가 필요할 때 손대는 곳은 한 군데다.**

예를 들어 "맞을 때 10% 확률로 피해 절반"이라면 `HitPassives.cs`에 클래스 하나를 더한다.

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

포탑·병사·요새 코드는 건드리지 않는다. 기물 편집기에서 규칙의 효과로 고르면 바로 걸린다.


## 9. 무엇이 어디로 갔나 (예전 ETrait 41종)

예전에는 `ETrait`라는 이름표를 기물에 붙이고, 포탑·병사·요새 곳곳에서 `if (이름표가 있으면)`으로 확인했다. 그래서 효과 하나를 이해하려면 여러 파일을 뒤져야 했다.

지금은 이름표가 없다. 모두 세 방법 중 하나로 옮겼다.

| 예전 이름표 | 지금 | 방법 |
|---|---|---|
| UnitShield, UnitLeech, UnitRegen, Frenzy | 병사 스탯 `ShieldRate`, `Leech`, `RegenRate`, `Frenzy` | 숫자 |
| SquadSize, SpawnHaste, DamageCap, ChanceUp, QuickCount, DeathDouble, DiceAdvantage, DiceReroll | 기물 스탯 `SquadSize`, `SpawnHaste`, `DamageCap`, `ChanceBonus`, `CountCut`, `DeathDouble`, `DiceAdvantage`, `DiceReroll` | 숫자 |
| Reflect, ShieldThorns, ArmorPierce, Silenced | 기물 스탯 `ReflectChance`, `ShieldThorns`, `Piercing`, `HoldsFire` | 숫자 |
| HuntWeakest, BackRow, Hunter, Ambush, Siege, UnitGuard | `AimPassive` (+ 이동 속도, `SpawnsBehind`) | 숫자(성질) |
| PowerUp, WideReach, Mimic, ShareStatus, SellGrow | `AbilityPowerPassive`, `WideReachPassive`, `CopyNeighborPassive`, `BorrowStatusPassive`, `SellPriceGrowthPassive` (`PlacedPassives.cs`) | 숫자(성질) |
| SpawnGuard, Sprint, Veteran, Gather | 능력 "병사가 나오면 …" | 사건 |
| DreadAura | 능력 "0.5초마다 …" | 사건 |
| BloodPay, SelfDestruct, Overheat | `ModifyAttack` | 고치기 |
| DamageShare, LastStand, PoisonFrailty | `ModifyHit` | 고치기 |
| Wither, OverhealShield | `ModifyHeal` | 고치기 |
| StatusProxy | `RedirectStatus` | 고치기 |


## 10. 코드를 읽는 순서

처음 읽는다면 이 순서를 권한다. 앞의 것을 알면 뒤의 것이 쉽게 읽힌다.

1. `Rules/PassiveAbility.cs`: 누구에게 거는지
2. `Rules/PassiveEffect.cs`: 끼어들 수 있는 순간들
3. `Layout/PassiveResolver.cs`의 `Refresh`부터 `RulesOn`까지: 실제로 거는 곳
4. `Rules/HitPassives.cs`의 `SurviveOncePassive`: 고치기 예 하나
5. `Army/UnitAttacker.cs`의 `TryAttack`과 `Army/Unit.cs`의 `ApplyDamage`: 쪽지를 쓰고 따르는 곳
6. `Abilities/Runtime/DuelEventQueue.cs`: 사건 줄
7. `Abilities/Runtime/TriggerRunner.cs`의 `Handle` → `TryFire` → `Apply`: 사건을 처리하는 순서
8. `Abilities/Runtime/RunningTrigger.cs`: 능력 하나가 발동할지 정하는 곳
