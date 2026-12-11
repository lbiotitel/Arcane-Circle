using System;

namespace Enemies
{
    // 현재 단계를 갖고 이동을 정한다: Q/E로 열린 단계 사이를 옮기고, 보스를 처치하면 다음 단계로 넘기며, R 도전은 스포너에 맡긴다
    public class StageController : IDisposable
    {
        private readonly EnemySequenceData sequence;
        private readonly KillRecord record;
        private readonly InputController input;
        private readonly EnemySpawner spawner;
        private readonly StageUI ui;   // 없으면 null

        public int CurrentStage { get; private set; }
        public EnemyData CurrentData => sequence.Get(CurrentStage);

        /// <summary>단계 목록·처치 기록·입력·스포너·표시 UI를 받아 구독하고 첫 단계를 스포너에 넘긴다.</summary>
        /// <param name="sequence">단계 순서대로 담은 적 목록</param>
        /// <param name="record">해금 판단에 쓸 처치 기록</param>
        /// <param name="input">Q/E·R 입력 소스</param>
        /// <param name="spawner">단계 적을 세울 스포너</param>
        /// <param name="ui">현재 단계를 보여 줄 UI (없으면 null)</param>
        public StageController(EnemySequenceData sequence, KillRecord record, InputController input, EnemySpawner spawner, StageUI ui)
        {
            this.sequence = sequence;
            this.record = record;
            this.input = input;
            this.spawner = spawner;
            this.ui = ui;
            input.OnStageChange += HandleStageChange;
            input.OnBossChallenge += HandleBossChallenge;
            record.OnBossDefeated += HandleBossDefeated;
            SetStage(0);
        }

        /// <summary>입력·기록 구독을 해제한다.</summary>
        public void Dispose()
        {
            input.OnStageChange -= HandleStageChange;
            input.OnBossChallenge -= HandleBossChallenge;
            record.OnBossDefeated -= HandleBossDefeated;
        }

        /// <summary>단계를 바꾸고 그 단계 적을 스포너에 넘긴 뒤 UI를 갱신한다. 해금은 확인하지 않는다 (콘솔도 쓴다).</summary>
        /// <param name="stage">바꿀 단계 순번</param>
        /// <returns>범위 안이라 바꿨는지</returns>
        public bool SetStage(int stage)
        {
            if (stage < 0 || stage >= sequence.Count) return false;
            CurrentStage = stage;
            spawner.ApplyStage(CurrentData, sequence.GetEssenceReward(stage));
            if (ui != null) ui.SetStage(CurrentStage, CurrentData.DisplayName, IsUnlocked(CurrentStage - 1), IsUnlocked(CurrentStage + 1));
            return true;
        }

        /// <summary>0단계는 항상 열려 있고, 그 밖의 단계는 앞 단계 보스를 처치했으면 열린다.</summary>
        /// <param name="stage">확인할 단계 순번</param>
        /// <returns>열렸는지</returns>
        public bool IsUnlocked(int stage)
        {
            if (stage < 0 || stage >= sequence.Count) return false;
            return stage == 0 || record.IsBossDefeated(sequence.Get(stage - 1).Id);
        }

        /// <summary>전투 중이고 보스전이 아니면 열린 단계 안에서 delta만큼 옮긴다.</summary>
        /// <param name="delta">옮길 칸 수 (-1 이전, +1 다음)</param>
        private void HandleStageChange(int delta)
        {
            int next = CurrentStage + delta;
            if (!spawner.IsActive || spawner.IsBossFight || !IsUnlocked(next)) return;
            SetStage(next);
        }

        /// <summary>보스 도전을 스포너에 맡긴다 (조건 확인·소환은 스포너가 한다).</summary>
        private void HandleBossChallenge()
        {
            spawner.TryStartBoss();
        }

        /// <summary>지금 단계 보스를 처치했으면 다음 단계로 넘긴다. 마지막 단계면 그대로 둔다.</summary>
        /// <param name="id">처치한 보스의 대상 id</param>
        private void HandleBossDefeated(string id)
        {
            if (CurrentData == null || CurrentData.Id != id) return;
            if (IsUnlocked(CurrentStage + 1)) SetStage(CurrentStage + 1);
        }
    }
}
