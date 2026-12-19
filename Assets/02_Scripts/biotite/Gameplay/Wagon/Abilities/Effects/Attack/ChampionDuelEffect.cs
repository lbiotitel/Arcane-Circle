using System;
using UnityEngine;

namespace WagonSystem
{
    // 양쪽 투사를 하나씩 불러 둘이서만 싸우게 한다
    [Serializable]
    public class ChampionDuelEffect : AbilityEffect
    {
        private const float CHAMPION_SIZE = 1.5f;       // 투사 크기 배율
        private const float CHAMPION_STRENGTH = 5f;     // 투사 공격력·체력 배율

        /// <summary>두 투사를 부르고 승부를 지켜보게 한다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            BarracksPieceData piece = context.Owner.UnitPiece;
            RunnerPart rivalBody = context.Hostile.WagonEntity.GetTarget(context.OwnerBody.Position) as RunnerPart;
            if (piece == null || rivalBody == null) return;
            Unit ours = context.Wagon.Army.Spawn(context.Owner, piece, context.OwnerBody.Action?.UnitBonusStats, context.OwnerBody.Position, context.OwnerBody.transform.rotation, false, CHAMPION_SIZE, CHAMPION_STRENGTH);
            Unit theirs = context.Hostile.Army.Spawn(rivalBody.Part, piece, rivalBody.Action?.UnitBonusStats, rivalBody.Position, rivalBody.transform.rotation, false, CHAMPION_SIZE, CHAMPION_STRENGTH);
            if (ours == null || theirs == null) return;
            ours.Challenge(theirs);
            theirs.Challenge(ours);
            AbilityRunner runner = context.Runner;
            DuelEvent victory = new DuelEvent(ETrigger.ChampionWon, runner.SideOf(context.Team), context.Owner, context.OwnerBody.Position);
            theirs.OnDied += _ => runner.Raise(victory);
        }

        /// <summary>하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "양쪽 투사가 1명씩 나와 결투한다";
        }
    }
}
