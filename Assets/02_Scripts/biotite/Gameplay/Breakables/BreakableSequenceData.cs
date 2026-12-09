using System.Collections.Generic;
using UnityEngine;

namespace Breakables
{
    // 부술 대상을 단계 순서대로 담은 목록, 순번이 곧 단계다
    [CreateAssetMenu(fileName = "NewBreakableSequenceData", menuName = "Breakables/Breakable Sequence Data")]
    public class BreakableSequenceData : ScriptableObject
    {
        private const double ESSENCE_HP_RATE = 0.5;      // 정수 = 최대 체력 × 이 값
        private const double ESSENCE_STAGE_BONUS = 0.5;  // 단계마다 정수 배율에 더하는 값

        [SerializeField] private List<BreakableObjectData> stages = new List<BreakableObjectData>();

        [SerializeField, Min(1f)] private float goldenHpMultiplier = 3f;       // 황금 대상 체력 배율
        [SerializeField, Min(1f)] private float goldenRewardMultiplier = 15f;  // 황금 대상 보상 배율
        [SerializeField, Min(0f)] private float goldenTimeLimit = 15f;         // 황금 대상이 사라지기까지의 시간 (초)

        [SerializeField, Min(1)] private int bossChallengeKills = 30;          // 그 단계를 이만큼 부수면 보스에 도전할 수 있다
        [SerializeField, Min(1f)] private float bossHpMultiplier = 12f;
        [SerializeField, Min(1f)] private float bossSizeMultiplier = 1.5f;
        [SerializeField, Min(1f)] private float bossRewardMultiplier = 20f;
        [SerializeField, Min(1f)] private float bossTimeLimit = 30f;           // 이 안에 못 부수면 실패 (초)
        [SerializeField, Min(0)] private int bossRetryCooldown = 60;           // 실패 후 다시 도전하기까지 (초)

        public int Count => stages.Count;

        public float GoldenHpMultiplier => goldenHpMultiplier;
        public float GoldenRewardMultiplier => goldenRewardMultiplier;
        public float GoldenTimeLimit => goldenTimeLimit;

        public int BossChallengeKills => bossChallengeKills;
        public float BossHpMultiplier => bossHpMultiplier;
        public float BossSizeMultiplier => bossSizeMultiplier;
        public float BossRewardMultiplier => bossRewardMultiplier;
        public float BossTimeLimit => bossTimeLimit;
        public int BossRetryCooldown => bossRetryCooldown;

        /// <summary>stage 번째 단계의 대상 데이터를 반환한다.</summary>
        /// <param name="stage">단계 순번 (0부터)</param>
        /// <returns>대상 데이터, 범위 밖이면 null</returns>
        public BreakableObjectData Get(int stage)
        {
            return stage >= 0 && stage < stages.Count ? stages[stage] : null;
        }

        /// <summary>stage 단계 대상을 부쉈을 때의 기본 정수 (획득량 스탯 적용 전).</summary>
        /// <param name="stage">단계 순번 (0부터)</param>
        /// <returns>정수 양, 데이터가 없으면 0</returns>
        public double GetEssenceReward(int stage)
        {
            BreakableObjectData data = Get(stage);
            if (data == null)
            {
                return 0;
            }
            return data.BaseHp * ESSENCE_HP_RATE * (1 + ESSENCE_STAGE_BONUS * stage) * data.EssenceMultiplier;
        }
    }
}
