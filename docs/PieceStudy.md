# 기물 구조 작게 보기

실제 기물 코드에서 뼈대만 남긴 연습용 코드다. `Assets/02_Scripts/biotite/Editor/Study/`에 있고 게임 빌드에는 들어가지 않는다.

메뉴 `Tools/공부/기물 구조`를 누르면 아래 예가 콘솔에 찍힌다.

## 한 문장으로

포탑 하나 = 자리표(`PlacedPart`) + 몸(`PartBody`) + 하는 일(`Turret`)

연습용 자리표에는 쪽지 두 장이 붙어 있다. 걸린 효과(`PartRules`)와 지금 상태(`PartDuelState`)다.

실제 게임에서는 걸린 효과를 자리표에 붙이지 않는다. 은행(`EffectBank`)이 기물마다 통장(`EffectAccount`)을 하나씩 보관하고, 필요할 때 꺼내 본다.

## 클래스 그림

```
연습용
Turret ──> PartBody ──> PlacedPart ◆──> PartRules         피해 한도
 쏜다       맞는다        이름, 자리  ◆──> PartDuelState     부서졌나

실제
Turret ──> PartBody ──> PlacedPart ◆──> PartDuelState     부서졌나
               |
               └──────> EffectBank ◆──> EffectAccount     피해 한도 (기물마다 하나)
```

## 예: 수호석 옆 포탑이 두 번 맞는다

| 순서 | 일어난 일 | 체력 | 한도 | 부서짐 |
|---|---|---|---|---|
| 1 | 시작, 수호석이 한도 15를 걸어 줌 | 30 | 15 | 아니오 |
| 2 | 피해 40을 맞음, 15로 잘림 | 15 | 15 | 아니오 |
| 3 | 수호석이 부서져 한도가 사라지고 또 40을 맞음 | 0 | 0 | 예 |
| 4 | 우리 포탑이 쏘려 함 | 0 | 0 | 부서져서 못 쏨 |

## 핵심 코드

맞을 때 (`PartBody.cs:20`)

```csharp
double cap = Part.Rules.DamageCap;              // 쪽지 1을 읽는다
if (cap > 0d) damage = Math.Min(damage, cap);   // 한도로 자른다
Hp = Math.Max(0d, Hp - damage);                 // 몸의 체력을 깎는다
if (Hp <= 0d) Part.Duel.IsBroken = true;        // 쪽지 2에 적는다
```

쏠 때 (`Turret.cs:20`)

```csharp
if (body.Part.Duel.IsBroken) return false;      // 쪽지 2를 읽는다
enemy.Hit(DAMAGE);
```

## 왜 나눴나

- 자리표는 판이 바뀌어도 남는다. 몸은 화면에 세울 때 만든다.
- 걸린 효과는 조립이 바뀌거나 기물이 부서질 때 다시 계산한다. 상태는 맞을 때 바뀐다.
- 막사는 `Turret` 자리에 `Barracks`를 끼우면 된다. 벽은 그 자리가 비어 있다.

## 실제 코드와 다른 점

| 연습용 | 실제 |
|---|---|
| `PartBody.Hit`이 한도를 본다 | `Wagon.Strike`(`Wagon.cs:261`)와 `Wagon.Guard`(`Wagon.cs:279`)가 보고, 몸은 `Absorb`로 깎기만 한다 |
| 자리표의 쪽지 `Part.Rules.DamageCap` | 은행의 통장 `body.EffectAccount.Get(EStatType.DamageCap)` |
| 한도를 손으로 15, 0으로 바꾼다 | `EffectBank.RefreshPassives`(`EffectBank.cs:63`)가 계산한다 |
| `Turret`을 바로 만든다 | 몸이 `IPartAction`으로 포탑이나 막사를 든다 |

뺀 것: 막사, 상태이상, 강화, 사건, 행동력. 실제 효과의 흐름은 `EffectFlow.md`에 있다.
