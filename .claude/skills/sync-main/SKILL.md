---
name: sync-main
description: 현재 작업 브랜치에 원격 main의 최신 커밋을 받아온다. 푸쉬는 하지 않는다.
disable-model-invocation: true
allowed-tools: Bash(git status:*), Bash(git fetch:*), Bash(git merge:*), Bash(git merge-base:*), Bash(git rev-parse:*), Bash(git log:*), Bash(git diff:*)
---

1. `git rev-parse --abbrev-ref HEAD`로 현재 브랜치를 확인한다. `main`이면 작업 브랜치에서 실행하라고 안내하고 끝낸다.
2. `git fetch origin`으로 원격 main을 받는다.
3. `git log --oneline HEAD..origin/main`으로 받아올 커밋을 확인한다. 없으면 이미 최신이라고 알리고 끝낸다.
4. `git status --short`로 미커밋 변경을 확인하고, `git diff --name-only HEAD origin/main`과 겹치는 파일이 있으면 멈추고 그 목록을 보고한다 (stash·커밋은 사용자 결정).
5. 합친다:
   - fast-forward 가능 (`git merge-base --is-ancestor HEAD origin/main` 성공): `git merge --ff-only origin/main`
   - 불가능: `git merge --no-ff origin/main -m "Merge origin/main into <브랜치>"`
   - 충돌이 나면 `git merge --abort` 후 충돌 파일 목록을 보고하고 끝낸다. 충돌을 임의로 해결하지 않는다.
6. 결과를 짧게 보고한다: 합치기 방식(fast-forward / merge 커밋), 이전·이후 해시, 받아온 커밋 목록. Unity Editor가 열려 있으면 재임포트된다고 알린다. 실패하면 에러 출력을 그대로 알린다.
