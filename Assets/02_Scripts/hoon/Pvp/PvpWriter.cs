using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Pvp
{
    // 서버 쓰기를 넣은 순서대로 하나씩, 규칙이 정한 간격을 두고 보내고 실패하면 다시 보낸다
    public class PvpWriter
    {
        private readonly Func<UniTask<PlayerState>> read;           // 서버의 플레이어 문서, 실패면 null
        private readonly Func<PvpWrite, UniTask<bool>> commit;
        private readonly float gap;               // 쓰기 사이 최소 초
        private readonly float[] retryWaits;      // 다시 보내기 전에 기다릴 초, 개수만큼 다시 보낸다
        private readonly Queue<(Func<PlayerState, UniTask<PvpWrite>> build, UniTaskCompletionSource<bool> done)> jobs = new Queue<(Func<PlayerState, UniTask<PvpWrite>>, UniTaskCompletionSource<bool>)>();

        private PlayerState state;       // 마지막으로 아는 서버 상태, 모르면 null
        public PlayerState State => state;
        private DateTime nextWriteAt;    // 이 시각(UTC)부터 다시 쓸 수 있다
        private bool running;

        /// <summary>서버를 읽고 쓰는 함수와 간격을 받는다.</summary>
        /// <param name="read">플레이어 문서를 읽는 함수</param>
        /// <param name="commit">묶음을 보내는 함수</param>
        /// <param name="gap">쓰기 사이 최소 초</param>
        /// <param name="retryWaits">다시 보내기 전에 기다릴 초들</param>
        public PvpWriter(Func<UniTask<PlayerState>> read, Func<PvpWrite, UniTask<bool>> commit, float gap, params float[] retryWaits)
        {
            this.read = read;
            this.commit = commit;
            this.gap = gap;
            this.retryWaits = retryWaits;
        }

        /// <summary>쓰기를 줄에 넣는다.</summary>
        /// <param name="build">서버 상태로 보낼 묶음을 만드는 함수, 쓸 것이 없으면 null을 돌려준다</param>
        /// <returns>보냈거나 쓸 것이 없었는지</returns>
        public UniTask<bool> Enqueue(Func<PlayerState, UniTask<PvpWrite>> build)
        {
            UniTaskCompletionSource<bool> done = new UniTaskCompletionSource<bool>();
            jobs.Enqueue((build, done));
            if (!running)
            {
                RunQueue().Forget();
            }
            return done.Task;
        }

        /// <summary>아는 서버 상태를 잊는다 (계정이 바뀌었을 때).</summary>
        public void Forget()
        {
            state = null;
        }

        /// <summary>줄이 빌 때까지 하나씩 보낸다.</summary>
        private async UniTaskVoid RunQueue()
        {
            running = true;
            while (jobs.Count > 0)
            {
                (Func<PlayerState, UniTask<PvpWrite>> build, UniTaskCompletionSource<bool> done) = jobs.Dequeue();
                bool isSent = false;
                try
                {
                    isSent = await Send(build);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);   // 하나가 깨져도 다음 쓰기는 보낸다
                }
                done.TrySetResult(isSent);
            }
            running = false;
        }

        /// <summary>쓰기 하나를 보내고, 실패하면 서버 상태를 다시 읽어 정해진 횟수만큼 다시 보낸다.</summary>
        /// <param name="build">보낼 묶음을 만드는 함수</param>
        /// <returns>보냈거나 쓸 것이 없었는지</returns>
        private async UniTask<bool> Send(Func<PlayerState, UniTask<PvpWrite>> build)
        {
            PvpWrite last = null;   // 성공 응답을 못 받은 앞 시도
            for (int attempt = 0; attempt <= retryWaits.Length; attempt++)
            {
                if (attempt > 0)
                {
                    await Wait(retryWaits[attempt - 1]);
                }
                state ??= await read();
                if (state == null)
                {
                    continue;
                }
                if (last != null && state.IsSame(last.Next))
                {
                    last.OnSent?.Invoke();   // 서버에는 들어갔는데 응답만 못 받았다
                    return true;
                }
                PvpWrite write = await build(state);
                if (write == null)
                {
                    return true;
                }
                if (write == PvpWrite.Failed)
                {
                    continue;
                }
                await Wait((float)(nextWriteAt - DateTime.UtcNow).TotalSeconds);
                bool isDone = await commit(write);
                nextWriteAt = DateTime.UtcNow.AddSeconds(gap);
                if (isDone)
                {
                    state = write.Next;
                    write.OnSent?.Invoke();
                    return true;
                }
                last = write;
                state = null;
            }
            return false;
        }

        /// <summary>실제 시간으로 기다린다 (0 이하면 바로 끝난다).</summary>
        /// <param name="seconds">기다릴 초</param>
        /// <returns>작업</returns>
        private static UniTask Wait(float seconds)
        {
            return seconds > 0f ? UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.Realtime) : UniTask.CompletedTask;
        }
    }
}
