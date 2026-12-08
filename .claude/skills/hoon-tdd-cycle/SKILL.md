---
name: hoon-tdd-cycle
description: 입력받은 테스트 내용으로 Unity 테스트 클래스를 작성하고 Red → Green → Refactor TDD 사이클을 돌린 뒤 결과를 보여준다. hoon 스크립트를 TDD로 개발할 때 쓴다.
argument-hint: <대상 클래스/기능> : <테스트 케이스 목록> [mode=editmode|playmode]
---

입력: $ARGUMENTS

## 0. 입력 확인
- 입력이 비어 있으면 `/hoon-tdd-cycle <대상> : <테스트 케이스 목록>` 형식으로 다시 입력하라고 안내하고 끝낸다.
- 입력에서 **대상 클래스/기능**, **테스트 케이스 목록**, **모드**(기본 editmode)를 뽑는다.
- 이 스킬 호출은 **테스트 파일 작성과 대상 클래스 구현에 대한 허락**으로 본다. 단, 아래는 진행 전에 사용자에게 묻는다.
  - `Assets/02_Scripts/hoon/` 밖의 파일 수정, 패키지 설치 (`biotite/`는 절대 수정하지 않는다)
  - asmdef 새로 만들기
  - 입력에 없던 새 공개 타입·인터페이스 추가, 기존 공개 API 시그니처 변경
  - 케이스가 모호해서 기대 동작을 정할 수 없을 때

## 1. 사전 조사
- `CLAUDE.md`, `CLAUDE.local.md` 규칙을 따른다 (접근 제한자 명시, 주석 1줄, 과한 추상화 금지).
- 대상 클래스와 관련 코드를 읽는다. 대상이 없으면 새로 만들 위치를 hoon 폴더 구조에 맞게 정한다 (예: `hoon/Stage/`).
- 테스트 인프라 확인 (없으면 사용자 확인 후 biotite asmdef와 같은 형식으로 만든다):
  - 런타임 asmdef: `Assets/02_Scripts/hoon/Hoon.asmdef` (biotite 코드를 쓰면 `Biotite` 참조)
  - EditMode 테스트: `Assets/02_Scripts/hoon/Tests/EditMode/Hoon.Tests.EditMode.asmdef`
  - PlayMode 테스트: `Assets/02_Scripts/hoon/Tests/PlayMode/Hoon.Tests.PlayMode.asmdef`
  - 대상이 UniTask·Addressables 등을 쓰면 런타임/테스트 asmdef 양쪽에 참조가 있는지 확인한다.
- 새 폴더는 `AssetDatabase.CreateFolder`로 만든다.

## 2. 테스트 클래스 작성
- 위치: `Tests/<Mode>/<대상>Tests.cs`, namespace `<대상 namespace>.Tests`, 클래스 바로 위에 1줄 한글 주석.
- **모든 테스트 메서드 바로 위에 어떤 테스트인지 한글 주석 1줄**을 쓴다 (`[Test]` 등 속성보다 위).
- 메서드 이름: `대상메서드_조건_결과` (PascalCase). 접근 제한자를 모두 명시한다.
- 테스트 케이스 하나당 메서드 하나. 값만 다르면 `[TestCase]`로 묶는다.
- 비동기(UniTask) 테스트는 `[UnityTest]` + `UniTask.ToCoroutine(async () => { ... })`.
- 테스트용 가짜 객체는 테스트 파일 안의 `private class`로 둔다.

## 3. Red
- 재컴파일 후 테스트를 실행해 **실패를 확인한다**. 실패 이유(컴파일 에러 / 어떤 assert)를 기록한다.
- 처음부터 전부 통과하면 그렇게 기록하고 구현은 바꾸지 않은 채 4단계를 건너뛴다.

## 4. Green
- 테스트를 통과할 **최소한의 구현**만 한다. 테스트를 고쳐서 통과시키지 않는다.
- 3번 시도해도 통과하지 못하면 멈추고 실패 내용과 원인 추정을 보고한다.

## 5. Refactor
- 중복·이름·불필요한 코드를 정리하고 다시 실행해 전부 통과하는지 확인한다. 없으면 생략했다고 적는다.

## 6. 결과 보고
- 단계별 요약: Red 실패 이유 → Green 통과 → Refactor 내용
- 결과 표: | 테스트 | 설명 (한글 주석) | 결과 |
- 바뀐 파일 목록, 사용자가 정해야 할 동작이 있으면 짧게.

## Unity CLI 명령
모든 명령에 `--project-path "C:\Users\hoon3\OneDrive\문서\Arcane-Circle"`을 붙이고 Bash로 실행한다.

```bash
P="C:\Users\hoon3\OneDrive\문서\Arcane-Circle"
# 재컴파일 + 완료 대기
unity command script recompile --project-path "$P" >/dev/null
for i in $(seq 1 30); do s=$(unity command script recompile_status --project-path "$P" 2>&1); echo "$s" | grep -qiE "completed|up_to_date" && break; sleep 3; done; echo "$s"
unity status --until-ready --project-path "$P"

# EditMode 테스트
unity command test run --project-path "$P" --mode editor --filter Hoon.Tests.EditMode --filter-type Assembly

# PlayMode 테스트 (비동기 시작 후 결과 조회)
unity command test run --project-path "$P" --mode playmode --filter Hoon.Tests.PlayMode --filter-type Assembly --async-tests true
unity command test status --project-path "$P" --detail full
```
- C# 실행이 필요하면 `unity command script eval --file <임시 .cs>`를 쓴다 (PowerShell 인라인 따옴표 깨짐 방지).
