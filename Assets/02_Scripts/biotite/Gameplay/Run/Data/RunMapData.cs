using Items;
using System.Collections.Generic;
using UnityEngine;

namespace RunSystem
{
    // 판 규칙: 대결 조건, 판마다의 골드·적 예산 비율
    [CreateAssetMenu(fileName = "NewRunMap", menuName = "Run/Run Map Data")]
    public class RunMapData : ScriptableObject
    {
        [SerializeField, Min(5f)] private float laneGap = 13f;   // 대결할 때 두 성 사이 거리 (m)
        [SerializeField, Min(1f)] private float hpScale = 6f;    // 성벽과 병사의 최대 체력에 같이 거는 배율, 클수록 대결이 길다

        [SerializeField, Min(1f)] private float wallHp = 4000f;       // 1판 성벽의 체력, 클수록 대결이 길다
        [SerializeField, Min(0f)] private float wallHpGrowth = 500f;   // 판이 하나 지날 때마다 늘어나는 성벽의 체력

        [SerializeField, Min(0f)] private float budgetRate = 0.9f;   // 적 예산 비율, 플레이어가 그 판까지 받는 골드에 곱한다

        [SerializeField] private AnimationCurve goldByRound = AnimationCurve.Linear(1f, 30f, 14f, 150f);   // 판 번호 → 준비를 시작할 때 주는 골드
        [SerializeField, Min(0f)] private float loseGold = 15f;   // 지면 주는 위로금 (골드)

        [SerializeField] private List<GradeOdds> gradeOdds = new List<GradeOdds>   // 판마다의 상점 등급 확률 (앞 판부터 순서대로)
        {
            new GradeOdds(1, 0.75f, 0.25f, 0f, 0f),
            new GradeOdds(4, 0.55f, 0.33f, 0.12f, 0f),
            new GradeOdds(7, 0.35f, 0.38f, 0.22f, 0.05f),
            new GradeOdds(10, 0.22f, 0.36f, 0.3f, 0.12f),
        };

        [SerializeField] private CastleSystem.FusionTable fusionTable;   // 맞닿은 재료의 합체 목록

        public float LaneGap => laneGap;
        public float HpScale => hpScale;
        public double LoseGold => loseGold;
        public IReadOnlyList<CastleSystem.FusionRecipe> Fusions => fusionTable != null ? fusionTable.Recipes : System.Array.Empty<CastleSystem.FusionRecipe>();

        /// <summary>적 배치를 자동으로 채울 예산을 플레이어가 그 판까지 받는 골드에서 구한다.</summary>
        /// <param name="round">판 번호 (1부터)</param>
        /// <returns>예산 (골드)</returns>
        public double Budget(int round)
        {
            double total = 0d;
            for (int i = 1; i <= round; i++) total += Gold(i);
            return total * budgetRate;
        }

        /// <summary>그 판 성벽의 최대 체력을 구한다, 두 성이 똑같이 쓴다.</summary>
        /// <param name="round">판 번호 (1부터)</param>
        /// <returns>성벽의 최대 체력</returns>
        public double WallHp(int round)
        {
            return (wallHp + wallHpGrowth * (round - 1)) * hpScale;
        }

        /// <summary>준비를 시작할 때 주는 골드를 곡선에서 읽는다.</summary>
        /// <param name="round">판 번호 (1부터)</param>
        /// <returns>골드 (반올림)</returns>
        public double Gold(int round)
        {
            return Mathf.Round(goldByRound.Evaluate(round));
        }

        /// <summary>그 판 상점에서 그 등급이 나올 비율을 준다.</summary>
        /// <param name="round">판 번호</param>
        /// <param name="grade">기물 등급</param>
        /// <returns>비율</returns>
        public float GradeChance(int round, EItemGrade grade)
        {
            float chance = 0f;
            foreach (GradeOdds odds in gradeOdds) if (round >= odds.FromRound) chance = odds.ChanceOf(grade);
            return chance;
        }

        /// <summary>그 판 상점에서 진열 기물 하나가 할인될 확률을 구한다.</summary>
        /// <param name="round">판 번호</param>
        /// <returns>할인 확률 (0~1)</returns>
        public float DiscountChance(int round)
        {
            float chance = 0f;
            foreach (GradeOdds odds in gradeOdds) if (round >= odds.FromRound) chance = odds.Discount;
            return chance;
        }
    }
}
