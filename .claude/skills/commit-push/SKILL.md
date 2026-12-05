---
name: commit-push
description: 현재 변경 사항을 사용자가 적은 커밋 메시지로 커밋하고 현재 브랜치에 푸쉬한다.
argument-hint: <커밋 메시지>
disable-model-invocation: true
allowed-tools: Bash(git status:*), Bash(git add:*), Bash(git commit:*), Bash(git push:*), Bash(git branch:*), Bash(git log:*), Bash(git rev-parse:*)
---

커밋 메시지: $ARGUMENTS

1. 커밋 메시지가 비어 있으면 아무것도 하지 말고 `/commit-push <커밋 메시지>` 형식으로 다시 입력하라고 안내한 뒤 끝낸다.
2. `git status --short`로 변경 사항을 확인한다. 변경이 없으면 그렇게 알리고 끝낸다.
   - `.env`, 자격 증명, `*.local.*` 같은 비밀 파일이 포함돼 있으면 커밋하지 말고 사용자에게 먼저 묻는다.
3. `git add -A`로 전부 스테이징한다.
4. 메시지를 **고치지 말고 그대로** 커밋한다. 마지막 줄에 attribution 트레일러를 붙인다:
   ```
   git commit -F - <<'EOF'
   $ARGUMENTS

   Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
   EOF
   ```
5. 현재 브랜치로 푸쉬한다. upstream이 없으면 `git push -u origin <브랜치>`, 있으면 `git push`.
6. 결과를 짧게 보고한다: 브랜치, 커밋 해시와 메시지, 푸쉬 결과. 실패하면 에러 출력 그대로 알린다.
