using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 마차 하나의 전투 스탯: 이번 대결의 강화를 마차에 걸고, 기물 체력과 포탑·병사의 스탯을 다시 계산시킨다 (마차나 기물의 강화가 바뀌면 스스로 다시 계산한다)
    public class WagonCombatStats
    {
        private readonly Wagon wagon;
        private WagonLayout layout;
        private UnitArmy army;

        public PartBoosts Boosts { get; } = new PartBoosts();   // 이번 대결에만 마차에 걸린 강화
        private readonly object boostSource = new object();
        private readonly List<StatModifier> boostBuffer = new List<StatModifier>();
        private readonly List<PartBoosts> watched = new List<PartBoosts>();   // 바뀌면 다시 계산할 기물 강화

        /// <summary>스탯을 걸 마차를 받고 마차 강화가 바뀌는 것을 듣는다.</summary>
        /// <param name="wagon">마차 전투 개체 (기물 몸은 그 줄에서 찾는다)</param>
        public WagonCombatStats(Wagon wagon)
        {
            this.wagon = wagon;
            Boosts.OnChanged += Refresh;
        }

        /// <summary>새로 만든 조립과 부대를 따르고, 놓인 기물의 강화가 바뀌는 것을 듣는다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="army">이 마차의 부대</param>
        public void Bind(WagonLayout layout, UnitArmy army)
        {
            foreach (PartBoosts boosts in watched) boosts.OnChanged -= Refresh;
            watched.Clear();
            this.layout = layout;
            this.army = army;
            foreach (PlacedPart part in layout.Placed)
            {
                PartBoosts boosts = layout.EffectBank.Of(part).PartBoosts;
                boosts.OnChanged += Refresh;
                watched.Add(boosts);
            }
        }

        /// <summary>강화나 패시브가 바뀐 뒤 기물 체력과 마차·포탑·병사의 스탯을 다시 건다.</summary>
        public void Refresh()
        {
            if (layout == null) return;
            layout.EffectBank.RefreshPassives(layout.Board);
            wagon.RefreshPartHp();
            wagon.Stats.RemoveModifier(boostSource);
            boostBuffer.Clear();
            Boosts.AppendTo(boostBuffer);
            foreach (StatModifier stat in boostBuffer) wagon.Stats.AddModifier(stat, boostSource);
            wagon.Energy.SetMax(wagon.Stats.GetValue(EStatType.MaxEnergy));
            RefreshActions();
        }

        /// <summary>기물의 행동과 나가 있는 병사의 스탯만 다시 건다.</summary>
        public void RefreshActions()
        {
            foreach (PartBody body in wagon.Lineup.All) body.PartAction?.RefreshStats();
            army?.RefreshStats();
        }
    }
}
