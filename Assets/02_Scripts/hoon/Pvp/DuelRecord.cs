using System.Collections.Generic;
using RunSystem;
using CastleSystem;

namespace Pvp
{
    // 통계용 대결 한 판의 기록: 판·성적·양쪽 종족과 기물, 우리 기물별 준 피해, 승패, 걸린 시간
    public class DuelRecord
    {
        public int Round { get; private set; }
        public int Trophies { get; private set; }   // 대결 전 트로피
        public int Hearts { get; private set; }     // 대결 전 하트
        public string Faction { get; private set; }
        public string EnemyFaction { get; private set; }
        public List<string> PieceIds { get; } = new List<string>();
        public List<double> Damage { get; } = new List<double>();   // PieceIds와 같은 순서, 우리 기물이 준 피해
        public List<string> EnemyPieceIds { get; } = new List<string>();
        public bool Won { get; private set; }
        public bool Lost { get; private set; }   // 비기면 Won·Lost 모두 false
        public bool EndsRun => Won && Trophies + 1 >= RunRecord.GOAL_TROPHIES || Lost && Hearts <= 1;   // 이 대결로 도전이 끝났는지
        public float Seconds { get; private set; }

        /// <summary>결과를 적용하기 전의 판 상태에서 기록을 만든다.</summary>
        /// <param name="context">판 데이터 (대결이 끝난 직후, 트로피·하트 반영 전)</param>
        /// <returns>대결 기록</returns>
        public static DuelRecord From(RunContext context)
        {
            DuelRecord record = new DuelRecord
            {
                Round = context.Record.Round,
                Trophies = context.Record.Trophies,
                Hearts = context.Record.Hearts,
                Faction = context.Faction.ToString(),
                EnemyFaction = context.Duel.EnemyFaction != null ? context.Duel.EnemyFaction.Faction.ToString() : "",
                Won = context.Won,
                Lost = context.Outcome == EDuelOutcome.Lose,
                Seconds = context.Duel.Clock
            };
            Dictionary<PlacedPart, double> damage = new Dictionary<PlacedPart, double>();
            foreach ((PlacedPart part, double siege, double unit) in context.Duel.Tally.GetRanking())
            {
                damage[part] = siege + unit;
            }
            foreach (PlacedPart part in context.Layout.Placed)
            {
                record.PieceIds.Add(part.Data.Id);
                record.Damage.Add(damage.TryGetValue(part, out double amount) ? amount : 0d);
            }
            if (context.Duel.EnemyLayout != null)
            {
                foreach (PlacedPart part in context.Duel.EnemyLayout.Placed)
                {
                    record.EnemyPieceIds.Add(part.Data.Id);
                }
            }
            return record;
        }
    }
}
