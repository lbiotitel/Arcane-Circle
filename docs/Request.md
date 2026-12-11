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

## 완료
