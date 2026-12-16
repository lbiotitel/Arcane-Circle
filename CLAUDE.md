# Arcane Circle

Unity 6 (6000.3.18f1) / URP 17.3 / Input System 1.19 프로젝트.

## Unity Editor 조작

- 씬·프리팹·에셋은 **실행 중인 Editor를 Unity CLI로 조작**한다. `.unity` / `.prefab` / `.asset` YAML을 직접 편집하지 않는다.
- 이 머신에는 다른 프로젝트의 Editor(`C:\Dev\Unity CLI`)도 떠 있을 수 있으므로 **모든 명령에 `--project-path "C:\Dev\Arcane Circle"`을 붙인다.**
- 작업 전 상태 확인: `unity status --project-path "C:\Dev\Arcane Circle"` → `ready`인지 확인.
- C# 실행: `unity command script eval --project-path "C:\Dev\Arcane Circle" --file <path.cs>`
  - Windows PowerShell 5.1에서는 따옴표가 든 인라인 코드가 깨지므로 **`--file`로 .cs 파일을 넘긴다.**
- 폴더·에셋 생성/이동/이름 변경은 `AssetDatabase`(CreateFolder / MoveAsset / RenameAsset)로 해서 `.meta`와 GUID를 유지한다.
- 컴파일 에러로 Editor가 Safe Mode면 CLI가 연결되지 않는다. `unity status`로 에러를 확인하고 소스를 고친다.

## 폴더 구조 (`Assets/`)

| 폴더 | 용도 |
|---|---|
| `01_Scenes` | 씬 파일 |
| `02_Scripts` | 런타임 스크립트 — 작업자별 `biotite`, `hoon` 폴더로 나뉨 |
| `03_Prefabs` | 프리팹 |
| `04_Data` | 원본 데이터 (JSON, CSV 등 테이블/밸런스 수치) |
| `05_ScriptableObjects` | ScriptableObject 에셋 |
| `06_Art` | `Materials`, `Models`, `Shaders`, `Sprites`, `Textures` |
| `07_Animations` | 애니메이션 클립, Animator Controller |
| `08_VFX` | 파티클, VFX |
| `09_Audio` | `Music`, `SFX` |
| `10_UI` | UI 에셋 (UXML/USS, UI 스프라이트 등) |
| `11_Fonts` | 폰트, TMP 폰트 에셋 |
| `12_Settings` | URP 에셋, 렌더러, Volume 프로필 등 |
| `Editor` | 에디터 전용 스크립트 (현재 비어 있음) |
| `Plugins` | 서드파티 플러그인 |
| `Resources` | `Resources.Load`로 읽는 에셋 (꼭 필요할 때만) |

### 작업자별 스크립트 폴더

- `02_Scripts/biotite` — biotite 담당 (`Core`, `Gameplay`, `UI`, `Utilities`)
- `02_Scripts/hoon` — hoon 담당
- 다른 작업자의 폴더에 있는 파일은 수정·생성·삭제하지 않는다. 필요하면 해당 작업자에게 요청한다.
- 개인별 작업 범위는 각자의 `CLAUDE.local.md`(Git 제외)에 적는다.
- **작업을 시작할 때 `docs/Request.md`(작업자 간 요청사항)를 읽고, 적힌 요청이 있으면 사용자에게 먼저 보여준다.**

### 규칙

- 최상위 폴더는 `NN_이름` 형식으로 번호를 붙여 정렬한다. 새 최상위 폴더도 같은 형식을 따른다.
- **`Editor`, `Resources`, `Plugins`는 Unity 특수 폴더라 이름을 바꾸지 않는다** (번호 붙이기 금지). 하위 폴더로 쓸 때도 이름 그대로 쓴다 (예: `02_Scripts/Editor`).
- 각 MonoBehaviour는 클래스명과 같은 이름의 `.cs` 파일에 하나씩 둔다.
- `TutorialInfo`는 템플릿 기본 폴더로 삭제해도 된다.
- 스크립트를 작성할때는 사용자에게 방식을 설명한 뒤 허락을 받고 만든다.

## 기물 데이터

- 기물의 이름·등급·수치·효과와 등급 확률은 전부 [기물 시트](https://docs.google.com/spreadsheets/d/17gJ0b2jvDhaFSWDnVmgCD8-xcN_q_CNQc1D3kPj8zUU/edit?gid=0#gid=0)에 적는다. md 파일에는 적지 않는다.
- 기물을 만들거나 고칠 때는 시트에 먼저 적고 확인받은 뒤 게임에 반영한다.

## 주석

- 모든 주석은 **1줄 정도로 간단하게** 쓴다. 여러 줄짜리 설명, 사용 예 블록은 넣지 않는다.

## 설계

- **과한 추상화나 당장 쓰지 않는 메서드를 미리 만들지 않는다.** 요청받은 기능과 지금 필요한 것만 구현하고, 필요해지면 그때 추가한다.

## Git

- 빈 폴더는 Git에 남지 않는다. 구조를 유지하려면 `.gitkeep`을 둔다.
- `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`는 커밋하지 않는다.
