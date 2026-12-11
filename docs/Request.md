# 요청사항

biotite ↔ hoon 서로에게 남기는 작업 요청. 처리한 요청은 `완료`로 옮긴다.

## 작성 양식

```
### [요청자 → 대상] 제목 (YYYY-MM-DD)
- 내용:
- 관련 파일:
```

## 대기

### [hoon → biotite] PickableItem.Data를 public으로 (2026-12-11)
- 내용: 지금 `protected`라 항아리가 넣은 책의 `SpellBookData`를 못 읽어서 임시로 표시 이름으로 찾고 있음. 판매 구역(깔개 위 책의 `ItemData`·가격 읽기)도 이것 때문에 못 만들고 있음.
- 관련 파일: `Assets/02_Scripts/biotite/Gameplay/Interaction/PickableItem.cs`, `Assets/02_Scripts/hoon/Pot/MagicPot.cs`

### [hoon → biotite] 플레이어 생성 이벤트 PlayerSpawnedEvent 추가 (2026-12-11)
- 내용: 유물 효과를 새로 생긴 플레이어에 다시 걸어야 함. 지금은 임시로 `FindFirstObjectByType<Player>()`로 찾고 있음.
- 관련 파일: `Assets/02_Scripts/hoon/Relic/RelicEffectApplier.cs`

### [hoon → biotite] EStatType에 보스 추가 시간·합성 성공 확률 보너스 추가 (2026-12-11)
- 내용: 유물 효과용 스탯 2개 (`docs/hoon/Relic.md` 5장). 보스 추가 시간은 `EnemySpawner`가 보스 제한 시간(`BossTimeLimit`)에 더해 줘야 함. 합성 성공 확률은 hoon 항아리가 읽음.
- 관련 파일: `Assets/02_Scripts/biotite/Gameplay/Stats/EStatType.cs`, `Assets/02_Scripts/biotite/Gameplay/Enemies/EnemySpawner.cs`

## 완료

### [hoon → biotite] hoon이 콘솔 명령을 넣을 확장 지점 (2026-12-11)
- 내용: 콘솔 명령은 `ConsoleCommands`에 모으기로 했는데 biotite 어셈블리가 Hoon을 참조할 수 없어서, 유물 명령(`Add Relic <id>`·`Add All Relics`·`Remove Relic <id>`·`Remove All Relics`)을 hoon `RelicController`에서 따로 등록하고 있음. 등록 이벤트 같은 확장 지점이 있으면 그쪽으로 옮기고 hoon 쪽 등록 코드는 지움.
- 관련 파일: `Assets/02_Scripts/biotite/Core/Console/ConsoleCommands.cs`, `Assets/02_Scripts/hoon/Relic/RelicConsoleCommands.cs`, `Assets/02_Scripts/hoon/Relic/RelicController.cs`
- 처리: biotite가 asmdef를 `Game` 하나로 통합하고 유물 명령을 `ConsoleCommands`로 옮김 (e2a788f, 획득은 `Spawn Item <유물 id>`)
