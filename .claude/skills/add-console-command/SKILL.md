---
name: add-console-command
description: 사용자가 적은 내용으로 ConsoleSystem에 새 디버그 콘솔 명령어를 추가하고 플레이 모드에서 실행해 확인한다.
argument-hint: <명령어 설명 (예: "Set Level 숫자 - 플레이어 레벨을 바꾼다")>
disable-model-invocation: true
---

추가할 명령어: $ARGUMENTS

1. 내용이 비어 있으면 아무것도 하지 말고 `/add-console-command <명령어 설명>` 형식으로 다시 입력하라고 안내한 뒤 끝낸다.
2. `Assets/02_Scripts/biotite/Core/Console/ConsoleCommands.cs`와 `ConsoleSystem.cs`를 읽고 기존 명령어 패턴을 확인한다.
   - 명령어는 `ConsoleCommands.Register`에서 `console.Register("<이름>", "<사용법>", <메서드>)` 한 줄로 등록한다.
   - 실행 메서드는 `private static string <이름>(string[] args)`: 인자를 검증하고 결과 메시지를 반환한다. 잘못된 인자는 예외 대신 사용법 문자열을 반환한다.
   - 이름은 여러 단어 가능, 대소문자 무시, 입력 앞부분과 가장 길게 일치하는 명령이 실행되고 나머지 단어가 `args`가 된다.
3. 설명에서 명령어 이름, 인자, 동작을 정리한다. 이미 같은 이름이 있거나, 동작에 필요한 API(예: `Managers.Currency`)가 없거나, 설명이 모호하면 추측하지 말고 사용자에게 묻는다.
4. **작성 전에 승인받는다** (`CLAUDE.local.md` 규칙): 추가할 `Register` 줄과 실행 메서드 전체 코드를 보여주고 승인을 받은 뒤 쓴다.
   - `ConsoleCommands.cs`에만 추가한다. 다른 파일을 고쳐야 하면(새 API 필요 등) 그 내용도 함께 보여주고 승인받는다. `Assets/02_Scripts/hoon/`은 절대 수정하지 않는다.
   - 코딩 규칙: 접근 제한자 명시, 모든 메서드에 1줄 XML 서머리(`<summary>`, `<param>`, `<returns>`), 상수는 UPPER_SNAKE_CASE, 숫자 파싱은 `CultureInfo.InvariantCulture`.
5. 컴파일한다:
   - `unity command --project-path "C:\Dev\Arcane Circle" script recompile`
   - `unity command --project-path "C:\Dev\Arcane Circle" --result-only script recompile_status`를 `completed`/`up_to_date`가 될 때까지 확인하고, `failed`면 에러를 고친다.
6. 플레이 모드에서 확인한다 (`--file`로 넘기는 .cs는 스크래치패드에 만든다):
   - Bootstrap 씬을 열고 `EditorApplication.isPlaying = true`.
   - Editor가 포커스가 없으면 프레임이 멈추므로 `EditorApplication.isPaused = true; EditorApplication.Step();`로 몇 프레임 진행한다.
   - `Object.FindFirstObjectByType<ConsoleSystem>().Execute("<명령 줄>")`을 정상 인자와 잘못된 인자로 각각 실행해 결과 메시지와 실제 상태 변화를 확인한다.
   - 플레이 모드를 끄고 원래 열려 있던 씬을 다시 연다.
7. 결과를 짧게 보고한다: 추가한 명령어와 사용법, 테스트한 입력과 결과. 실패한 단계가 있으면 그대로 알린다.
