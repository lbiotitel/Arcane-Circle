using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace RunSystem
{
    // 판 하나의 맵 규칙: 지역마다 만나는 상단 수·거리, 대결 조건, 대결 순서에 따른 적 예산·보상 곡선, 지나갈 지역 후보
    [CreateAssetMenu(fileName = "NewRunMap", menuName = "Run/Run Map Data")]
    public class RunMapData : ScriptableObject
    {
        [SerializeField, Min(10f), FormerlySerializedAs("dayLength")] private float encounterGap = 250f;   // 상단 하나를 꺾으면 나아가는 거리 (m) = 하루
        [SerializeField, Min(1), FormerlySerializedAs("daysPerRegion")] private int encountersPerRegion = 4;   // 지역 하나에서 만나는 상단 수, 그다음이 영주 도시

        [SerializeField, Min(5f)] private float laneGap = 13f;   // 대결할 때 두 마차 사이 거리 (m)
        [SerializeField, Min(1f)] private float hpScale = 6f;    // 두 마차 최대 체력에 같이 거는 배율, 클수록 대결이 길다

        [SerializeField] private AnimationCurve budgetByDay = AnimationCurve.Linear(1f, 60f, 20f, 900f);   // 몇째 날 → 적 마차를 짤 예산 (골드)
        [SerializeField, Min(1f)] private float lordBudget = 1.3f;   // 영주 마차 예산 배율

        [SerializeField] private AnimationCurve enemyPowerByDay = AnimationCurve.Linear(1f, 0.5f, 7f, 1f);   // 몇째 날 → 적 체력·공격 배율 (초반은 부품이 있어도 약하게)

        [SerializeField, Min(0f)] private float startGold = 30f;    // 판을 시작할 때 주는 골드
        [SerializeField, Min(0f)] private float rerollCost = 10f;   // 준비 중 다른 적으로 바꾸는 값, 같은 준비에서 바꿀 때마다 이만큼씩 비싸진다

        [SerializeField] private AnimationCurve essenceByDay = AnimationCurve.Linear(1f, 15f, 20f, 200f);   // 몇째 날 → 이기면 얻는 정수
        [SerializeField, Min(1f)] private float lordEssence = 3f;    // 영주 정수 배율
        [SerializeField] private AnimationCurve cargoRollsByDay = AnimationCurve.Linear(1f, 1f, 20f, 3f);   // 몇째 날 → 화물 테이블을 굴리는 횟수

        [SerializeField, Min(1)] private int rivalCount = 4;   // 한 판에 나오는 적 종족 수, 지역 후보에서 계약한 종족을 빼고 고른다
        [SerializeField] private List<RunnerRegion> regions = new List<RunnerRegion>();   // 지역 후보, 판마다 섞어 차례로 지난다

        public float EncounterGap => encounterGap;
        public int EncountersPerRegion => encountersPerRegion;
        public float LaneGap => laneGap;
        public float HpScale => hpScale;
        public float StartGold => startGold;
        public int RivalCount => rivalCount;
        public IReadOnlyList<RunnerRegion> Regions => regions;

        /// <summary>그날 적 마차를 짤 예산을 곡선에서 읽는다.</summary>
        /// <param name="day">몇째 날 (대결마다 하루)</param>
        /// <param name="lord">영주 마차인지</param>
        /// <returns>예산 (골드)</returns>
        public double Budget(int day, bool lord)
        {
            return budgetByDay.Evaluate(day) * (lord ? lordBudget : 1f);
        }

        /// <summary>그날 적 마차의 체력·공격 배율을 곡선에서 읽는다.</summary>
        /// <param name="day">몇째 날</param>
        /// <returns>배율 (0.1 이상)</returns>
        public float EnemyPower(int day)
        {
            return Mathf.Max(0.1f, enemyPowerByDay.Evaluate(day));
        }

        /// <summary>준비 중 다른 적으로 바꾸는 값을 구한다.</summary>
        /// <param name="used">이번 준비에서 이미 바꾼 횟수</param>
        /// <returns>값 (골드)</returns>
        public double RerollCost(int used)
        {
            return rerollCost * (used + 1);
        }

        /// <summary>그날 적 마차를 부수면 얻는 정수를 곡선에서 읽는다.</summary>
        /// <param name="day">몇째 날</param>
        /// <param name="lord">영주 마차인지</param>
        /// <returns>정수 (반올림)</returns>
        public double Essence(int day, bool lord)
        {
            return Mathf.Round(essenceByDay.Evaluate(day) * (lord ? lordEssence : 1f));
        }

        /// <summary>그날 화물 테이블을 굴리는 횟수를 곡선에서 읽는다.</summary>
        /// <param name="day">몇째 날</param>
        /// <returns>횟수 (1 이상)</returns>
        public int CargoRolls(int day)
        {
            return Mathf.Max(1, Mathf.RoundToInt(cargoRollsByDay.Evaluate(day)));
        }
    }
}
