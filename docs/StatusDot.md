# 상태이상 도트 피해의 흐름

화상·독처럼 시간이 지나면서 피해를 주는 상태이상(도트)이 **어디서 쌓이고, 누가 꺼내고, 어디서 피해가 되는지**를 코드로 따라가는 글이다.

`파일:줄`은 2026-12-21 코드 기준이다. 경로는 `Assets/02_Scripts/biotite/Gameplay/` 아래다.


## 1. 왜 바꿨나

바꾸기 전에는 `StatusHolder`가 화상·독 피해를 필드 두 개(`burnPending`, `poisonPending`)에 따로 모았다.

그래서 도트를 하나 더하려면 네 곳을 같이 고쳐야 했다.

- `StatusHolder`의 필드
- `StatusHolder.Tick`의 `if (독) ... else 화상` 분기
- `Tick`의 반환 타입 `(burn, poison)`
- 피해를 받는 `PartBody`, `Unit`의 화상 한 줄·독 한 줄

게다가 `else`라서 독이 아닌 도트는 전부 **화상으로** 세어졌다.

화상과 독이 실제로 다른 점은 두 가지뿐이다.

- 피해 종류 (`EDamageKind.Burn` / `Poison`)
- 받는 피해에 곱할 스탯 (독만 `PoisonTaken`, 산성이 이 스탯을 올림)

이 두 가지를 `StatusData`(에셋)로 옮겼다. 이제 코드에는 `EStatus.Burn`·`EStatus.Poison`이라는 이름이 나오지 않는다.

새 도트를 추가할 때는 `Status_*.asset`을 만들고 `isDamageOverTime`, `damageKind`, `takenStat`만 채우면 된다.


## 2. 구조

### 바뀌기 전

```
┌──────────────────────────────┐        ┌─────────────────────────┐
│ StatusHolder                 │◆──────>│ StatusInstance          │
│ - burnPending : double       │ 1   *  │ + Tick(dt) : double     │
│ - poisonPending : double     │        └────────────┬────────────┘
│ - dotWait : float            │                     │ ──> 1
│ + Tick(dt) : (burn, poison)  │        ┌────────────▼────────────┐
└──────────────▲───────────────┘        │ StatusData              │
               │ ..> (Burn/Poison 하드코딩)│ + dealsDamage           │
     ┌─────────┴─────────┐              └─────────────────────────┘
┌────┴─────┐        ┌────┴─────┐
│ PartBody │        │ Unit     │   ← 둘 다 burn 한 줄, poison 한 줄 + PoisonTaken
└──────────┘        └──────────┘
```

### 바뀐 뒤

```
┌──────────────────────────────────────────┐        ┌──────────────────────────────┐
│ StatusHolder                             │◆──────>│ StatusInstance               │
│ - dotWait : float                        │ 1   *  │ + Pending : double           │
│ - dueDots : List<StatusInstance> (재사용) │        │ + Tick(dt) : Pending에 쌓음  │
│ + Tick(dt) : IReadOnlyList<StatusInstance>│        │ + TakePending() : double     │
└──────────────▲───────────────────────────┘        └──────────────┬───────────────┘
               │ ..> (종류 이름을 모름)                            │ ──> 1
     ┌─────────┴─────────┐                         ┌──────────────▼───────────────┐
┌────┴─────┐        ┌────┴─────┐                   │ StatusData                   │
│ PartBody │        │ Unit     │                   │ + dealsDamage                │
└──────────┘        └──────────┘                   │ + damageKind : EDamageKind   │
   foreach 도트: 양 × TakenRate → TakeDamage       │ + takenStat  : EStatType     │
                                                   │ + TakenRate(stats) : double  │
                                                   └──────────────────────────────┘
```

| 클래스 | 맡은 일 |
|---|---|
| `StatusData` | 상태이상 한 종류의 정의. 도트면 피해 종류와 곱할 스탯을 들고 있다 |
| `StatusInstance` | 대상 하나에 걸린 한 종류. 시간·겹을 재고 도트 피해를 `Pending`에 쌓는다 |
| `StatusHolder` | 대상 하나의 인스턴스 모음. 0.5초마다 피해가 쌓인 인스턴스를 골라 돌려준다 |
| `PartBody`, `Unit` | 돌려받은 인스턴스에서 피해를 꺼내 배율을 곱하고 실제로 맞는다 |


## 3. 예로 따라가기: 산성이 걸린 기물에 독 2겹

조건:

- 적 기물 A가 우리 기물 B에 **독 2겹, 겹당 초당 1** 피해를 걸었다
- B에는 **산성**도 걸려 있어서 `PoisonTaken`이 1.3이다
- 화면은 프레임마다 0.05초가 흐른다


### ① 독이 걸린다

`Wagon/Abilities/Trigger/Effects/Attack/InflictStatusEffect.cs:45`

```csharp
taker.Status.TryAdd(status, damage, context.Owner, duration, stacks)
```

거는 쪽이 피해량(`damage` = 1)과 건 기물(`context.Owner` = A)을 넘긴다.

같은 독이라도 기물마다 세기가 다르니 피해량은 데이터가 아니라 거는 쪽이 정한다.

B의 `StatusHolder`가 독 인스턴스를 만들고 `Stacks = 2`, `DamagePerSecond = 1`, `Source = A`로 적는다.


### ② 매 프레임 B가 시간을 흘린다

`Wagon/Runner/PartBody.cs:157`

```csharp
foreach (StatusInstance dot in Status.Tick(Time.deltaTime)) TakeDot(dot);
```

B의 `Update`가 `StatusHolder.Tick(0.05)`를 부르고, 돌려받은 인스턴스마다 `TakeDot`을 부른다.


### ③ 인스턴스가 피해를 쌓는다

`Wagon/Status/StatusInstance.cs:43`

```csharp
if (Data.IsDamageOverTime) Pending += DamagePerSecond * Stacks * Math.Min(deltaTime, Remaining);
```

독 에셋의 `isDamageOverTime`가 켜져 있으니 쌓는다.

한 프레임에 `1 × 2 × 0.05 = 0.1`이 `Pending`에 더해진다.

남은 시간이 0.05초보다 적으면 남은 시간만큼만 쌓는다.


### ④ StatusHolder가 0.5초를 기다린다

`Wagon/Status/StatusHolder.cs:64`

```csharp
pending += instance.Pending;
```

모든 인스턴스의 `Pending`을 더해 본다.

`Wagon/Status/StatusHolder.cs:72`

```csharp
if (pending <= 0d || (dotWait > 0f && isDotting)) return dueDots;
```

아직 0.5초(`DOT_INTERVAL`, 10줄)가 안 됐고 도트가 계속 걸려 있으면 빈 목록을 돌려준다.

도트가 다 풀렸는데 피해가 남아 있으면 기다리지 않고 바로 준다.

10프레임이 지나면 `Pending`은 `0.1 × 10 = 1.0`이 된다.


### ⑤ 피해가 쌓인 인스턴스를 골라 돌려준다

`Wagon/Status/StatusHolder.cs:73`

```csharp
foreach (StatusInstance instance in instances) if (instance.Pending > 0d) dueDots.Add(instance);
```

`dueDots`는 미리 만든 리스트 하나를 계속 쓴다. 매 프레임 새로 만들지 않으니 쓰레기(GC)가 생기지 않는다.

대신 다음 `Tick`에서 내용이 바뀌니 받은 쪽은 그 자리에서 바로 써야 한다.


### ⑥ B가 피해를 꺼내 배율을 곱한다

`Wagon/Runner/PartBody.cs:165`

```csharp
double amount = dot.TakePending() * dot.Data.TakenRate(Stats);
```

`TakePending()`(`StatusInstance.cs:50`)이 1.0을 꺼내고 `Pending`을 0으로 비운다.

`TakenRate`(`StatusData.cs:63`)는 독 에셋의 `takenStat`이 `PoisonTaken`이니 B의 스탯에서 1.3을 읽는다.

```csharp
return takenStat == EStatType.None ? 1d : stats.GetValue(takenStat);
```

화상 에셋은 `takenStat`이 `None`이라 1을 돌려준다.

`amount = 1.0 × 1.3 = 1.3`


### ⑦ 실제로 맞는다

`Wagon/Runner/PartBody.cs:166`

```csharp
if (amount > 0d && IsTargetable) TakeDamage(DamageContext.Fixed(amount, dot.Source, dot.Data.DamageKind));
```

- 건 기물: `dot.Source` = A (부수면 A가 처치한 것으로 셈)
- 피해 종류: 독 에셋의 `damageKind` = `Poison` (연출·통계)

병사도 같은 일을 `Wagon/Army/Unit.cs:294-298`에서 한다.


## 4. 지울 때

`Wagon/Status/StatusHolder.cs:90`

모두 없애는 `Clear()`는 각 인스턴스의 `TakePending()`을 불러 쌓인 피해를 버린다.

하나만 없애는 `Remove()`는 쌓인 피해를 남긴다. 바꾸기 전에도 이미 쌓인 피해는 남았다.

도트 피해로 죽어서 `Clear()`가 불려도 `dueDots`는 비우지 않는다. 반복문을 도는 중에 목록이 바뀌면 예외가 나기 때문이다. 남은 인스턴스는 이미 `Pending`이 0이라 피해 없이 지나간다.


## 5. 에셋 값

| 에셋 | `isDamageOverTime` | `damageKind` | `takenStat` |
|---|---|---|---|
| `Status_Burn.asset` | 켬 | `Burn` | `None` |
| `Status_Poison.asset` | 켬 | `Poison` | `PoisonTaken` |

나머지 16종은 `isDamageOverTime`가 꺼져 있어 두 필드를 쓰지 않는다. 인스펙터에서도 `isDamageOverTime`를 켜야 보인다.
