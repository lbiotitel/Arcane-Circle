# 요청사항

biotite ↔ hoon 서로에게 남기는 작업 요청. 처리한 요청은 `완료`로 옮긴다.

## 작성 양식

```
### [요청자 → 대상] 제목 (YYYY-MM-DD)
- 내용:
- 관련 파일:
```

## 대기

### [biotite → hoon] EStatType.SpellPower → Attack 이름 변경 (2026-12-11)
- 내용: 주문력(`SpellPower`)을 공격력(`Attack`)으로 바꿨다 (번호 6 그대로라 에셋 값은 유지). 지금은 `[Obsolete] SpellPower = Attack` 별칭을 남겨 hoon 코드가 컴파일되지만 경고가 난다. `EStatType.SpellPower`를 `EStatType.Attack`으로, 표시 이름 "주문력"을 "공격력"으로 바꿔 주면 별칭을 지운다. 참고로 적 데이터(`EnemyData`)의 `baseHp`는 `statBlock`의 `MaxHp`로 옮겼다 (`BaseHp` 프로퍼티는 그대로 쓸 수 있음)
- 관련 파일: `hoon/Relic/RelicData.cs`, `hoon/Relic/StatEffect.cs`, `hoon/Tests/EditMode/StatEffectTests.cs`

### [biotite → hoon] 마나 폐지에 따른 스탯 정리 (2026-12-12)
- 내용: 전투 개편으로 마나를 없앴다 (기획서 14장 "마나 폐지"). `EStatType`의 `Mana`·`MaxMana`·`ManaRegen`·`ManaCostMultiplier`에 `[Obsolete]`를 붙여 두어 hoon 코드는 컴파일되지만 경고가 난다. `StatEffect`의 표시 이름에서 마나 3종을 빼고, 마나 스탯을 쓰는 유물이 있으면 다른 스탯으로 바꿔 주면 enum에서 지운다. 또 `CooldownAcceleration`(쿨타임 가속)은 이름은 그대로지만 의미가 "평타 1회당 스킬 충전량"으로 바뀌었고, 새 스탯 `AttackSpeed`(공격 속도, 25번)가 생겼다. 필요하면 표시 이름에 "공격 속도"를 추가해 달라
- 관련 파일: `hoon/Relic/StatEffect.cs`, 유물 데이터 에셋

### [biotite → hoon] 전리품을 손님 판매에 연결 (2026-12-12)
- 내용: 몬스터 부산물 전리품을 만들었다 (기획서 14장 "전리품 드롭"). `LootData : ItemData`라서 id·이름·등급·설명·가격(`Price`)을 그대로 쓰고, `Icon`(PixelIcons16 칸)이 더 있다. 흡수한 전리품은 `Managers.Player.Loot`(`LootContainer`)에 쌓인다: `Counts`(얻은 순서대로 전리품별 개수), `Get(loot)`, `Add(loot, amount)`, 변경 이벤트 `OnLootChanged(loot, old, new)`. 손님에게 팔 때 개수를 줄일 `TrySpend` 같은 메서드가 필요하면 원하는 형태를 알려 주면 biotite가 추가한다. 에셋은 `05_ScriptableObjects/Loot`에 15종이 있고, 오른쪽 위 HUD에 가진 전리품 목록(`LootListUI`)이 보인다
- 관련 파일: `biotite/Gameplay/Items/LootData.cs`, `biotite/Gameplay/Items/LootContainer.cs`, `05_ScriptableObjects/Loot/`

## 완료
