using System.Collections.Generic;

namespace CastleSystem
{
    // 성 하나의 전투 스탯: 기물의 강화가 바뀌면 성의 방어 값과 포탑·병사의 스탯을 다시 계산시킨다
    public class CastleCombatStats
    {
        private readonly Castle castle;
        private CastleLayout layout;
        private UnitArmy army;

        private readonly List<StatBoosts> watched = new List<StatBoosts>();   // 바뀌면 다시 계산할 기물 강화

        /// <summary>다시 계산할 성을 받는다.</summary>
        /// <param name="castle">성 전투 개체 (기물 몸은 그 줄에서 찾는다)</param>
        public CastleCombatStats(Castle castle)
        {
            this.castle = castle;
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

        /// <summary>강화나 패시브가 바뀐 뒤 성의 방어 값과 포탑·병사의 스탯을 다시 계산한다.</summary>
        public void Refresh()
        {
            if (layout == null) return;
            layout.EffectBank.RefreshPassives(layout.Board);
            castle.Refresh();
            RefreshActions();
        }

        /// <summary>기물의 행동과 나가 있는 병사의 스탯만 다시 건다.</summary>
        public void RefreshActions()
        {
            foreach (PartBody body in castle.Lineup.All) body.PartAction?.RefreshStats();
            army?.RefreshStats();
        }
    }
}
