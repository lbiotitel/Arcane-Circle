using System.Collections.Generic;

namespace CastleSystem
{
    // 성 하나의 전투 스탯: 기물의 강화가 바뀌면 부대의 방어 값과 포탑·병사의 스탯을 다시 계산시킨다
    public class CastleCombatStats
    {
        private readonly PartLineup lineup;   // 다시 계산할 기물의 몸
        private CastleLayout layout;
        private UnitArmy army;

        private readonly List<StatBoosts> watched = new List<StatBoosts>();   // 바뀌면 다시 계산할 기물 강화

        /// <summary>다시 계산할 기물들을 받는다.</summary>
        /// <param name="lineup">성에 놓인 기물의 몸</param>
        public CastleCombatStats(PartLineup lineup)
        {
            this.lineup = lineup;
        }

        /// <summary>새로 만든 조립과 부대를 따르고, 놓인 기물의 강화가 바뀌는 것을 듣는다.</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="army">이 성의 부대</param>
        public void Bind(CastleLayout layout, UnitArmy army)
        {
            foreach (StatBoosts boosts in watched) boosts.OnChanged -= Refresh;
            watched.Clear();
            this.layout = layout;
            this.army = army;
            foreach (PlacedPart part in layout.Placed)
            {
                StatBoosts boosts = layout.EffectBank.Of(part).StatBoosts;
                boosts.OnChanged += Refresh;
                watched.Add(boosts);
            }
        }

        /// <summary>강화나 패시브가 바뀐 뒤 부대의 방어 값과 포탑·병사의 스탯을 다시 계산한다.</summary>
        public void Refresh()
        {
            if (layout == null) return;
            layout.EffectBank.RefreshPassives(layout.Board);
            army?.Defence.Refresh(lineup.All);
            RefreshActions();
        }

        /// <summary>기물의 행동과 나가 있는 병사의 스탯만 다시 건다.</summary>
        public void RefreshActions()
        {
            foreach (PartBody body in lineup.All) body.PartAction?.RefreshStats();
            army?.RefreshStats();
        }
    }
}
