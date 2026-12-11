using System;

namespace Enemies
{
    // 현재 단계를 갖고 스포너에 넘긴다, 보스를 처치하면 다음 단계로 넘긴다
    public class StageController : IDisposable
    {
        private readonly EnemySequenceData sequence;
        private readonly KillRecord record;
        private readonly EnemySpawner spawner;
        private readonly StageUI ui;   // 없으면 null

        public int CurrentStage { get; private set; }
        public EnemyData CurrentData => sequence.Get(CurrentStage);

        /// <summary>단계 목록·처치 기록·스포너·표시 UI를 받아 보스 처치를 구독하고 첫 단계를 스포너에 넘긴다.</summary>
        /// <param name="sequence">단계 순서대로 담은 적 목록</param>
        /// <param name="record">보스 처치를 알려 줄 처치 기록</param>
        /// <param name="spawner">단계 적을 세울 스포너</param>
        /// <param name="ui">현재 단계를 보여 줄 UI (없으면 null)</param>
        public StageController(EnemySequenceData sequence, KillRecord record, EnemySpawner spawner, StageUI ui)
        {
            this.sequence = sequence;
            this.record = record;
            this.spawner = spawner;
            this.ui = ui;
            record.OnBossDefeated += HandleBossDefeated;
            SetStage(0);
        }

        /// <summary>기록 구독을 해제한다.</summary>
        public void Dispose()
        {
            record.OnBossDefeated -= HandleBossDefeated;
        }

        /// <summary>단계를 바꾸고 그 단계 적을 스포너에 넘긴 뒤 UI를 갱신한다 (콘솔도 쓴다).</summary>
        /// <param name="stage">바꿀 단계 순번</param>
        /// <returns>범위 안이라 바꿨는지</returns>
        public bool SetStage(int stage)
        {
            if (stage < 0 || stage >= sequence.Count) return false;
            CurrentStage = stage;
            spawner.ApplyStage(CurrentData, sequence.GetEssenceReward(stage));
            if (ui != null) ui.SetStage(CurrentStage, CurrentData.DisplayName);
            return true;
        }

        /// <summary>지금 단계 보스를 처치했으면 다음 단계로 넘긴다. 마지막 단계면 그대로 둔다.</summary>
        /// <param name="id">처치한 보스의 대상 id</param>
        private void HandleBossDefeated(string id)
        {
            if (CurrentData == null || CurrentData.Id != id) return;
            SetStage(CurrentStage + 1);
        }
    }
}
