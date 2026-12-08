---
name: merge-main
description: 현재 작업 브랜치의 변경을 커밋·푸쉬하고 main에 합친 뒤 작업 브랜치로 돌아온다.
argument-hint: <커밋 메시지>
disable-model-invocation: true
allowed-tools: Bash(git status:*), Bash(git add:*), Bash(git commit:*), Bash(git push:*), Bash(git branch:*), Bash(git log:*), Bash(git rev-parse:*), Bash(git fetch:*), Bash(git merge-base:*), Bash(git merge:*), Bash(git checkout:*), Bash(git switch:*), Bash(git pull:*)
---

커밋 메시지: $ARGUMENTS

1. `git rev-parse --abbrev-ref HEAD`로 작업 브랜치를 확인한다. `main`이면 아무것도 하지 말고 작업 브랜치에서 실행하라고 안내한 뒤 끝낸다.
2. `git status --short`로 변경 사항을 확인한다.
   - `Assets/Retro Arsenal/` 아래 변경은 커밋하지 않는다 (서드파티 에셋의 로컬 변경).
   - `.env`, 자격 증명, `*.local.*` 같은 비밀 파일이 있으면 멈추고 사용자에게 먼저 묻는다.
   - 커밋할 변경이 있는데 메시지가 비어 있으면 `/merge-main <커밋 메시지>` 형식으로 다시 입력하라고 안내한 뒤 끝낸다. 변경이 없으면 커밋을 건너뛰고 4번으로 간다.
3. Retro Arsenal을 빼고 스테이징한 뒤 메시지를 **고치지 말고 그대로** 커밋한다:
   ```
   git add -A -- . ':!Assets/Retro Arsenal'
   git commit -F - <<'EOF'
   $ARGUMENTS

   Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
   EOF
   ```
4. 작업 브랜치를 푸쉬한다. upstream이 없으면 `git push -u origin <브랜치>`, 있으면 `git push`.
5. `git fetch origin`으로 원격 main을 받고 합친다.
   - **fast-forward 가능** (`git merge-base --is-ancestor origin/main HEAD` 성공): 브랜치를 바꾸지 않고 `git push origin HEAD:main`으로 main을 올린 뒤 `git fetch origin main:main`으로 로컬 main도 맞춘다.
   - **불가능** (main에 다른 작업자의 커밋이 있음):
     1. `git checkout main` → `git pull --ff-only` → `git merge --no-ff <작업 브랜치>`
     2. 충돌이 나면 `git merge --abort` 후 `git checkout <작업 브랜치>`로 돌아와 충돌 파일 목록을 보고하고 끝낸다. 충돌을 임의로 해결하지 않는다.
     3. 성공하면 `git push origin main`
     4. `git checkout <작업 브랜치>` → `git merge --ff-only main` → `git push`로 작업 브랜치도 main과 맞춘다.
   - 브랜치를 바꾸면 Unity Editor가 재임포트하므로, 보고할 때 그 사실을 알린다.
6. 마지막에 작업 브랜치에 있는지 `git rev-parse --abbrev-ref HEAD`로 확인한다.
7. 결과를 짧게 보고한다: 커밋 해시와 메시지, 작업 브랜치 푸쉬 결과, main 합치기 방식(fast-forward / merge 커밋)과 main 해시, 커밋에서 뺀 Retro Arsenal 파일 수. 실패하면 에러 출력을 그대로 알린다.
