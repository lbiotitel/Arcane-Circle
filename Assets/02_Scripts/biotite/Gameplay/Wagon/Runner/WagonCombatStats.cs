using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 마차 하나의 전투 스탯: 이번 대결의 강화를 마차에 걸고, 기물 체력과 포탑·병사의 스탯을 다시 계산시킨다
    public class WagonCombatStats
    {
        private readonly Wagon entity;
        private readonly IReadOnlyList<RunnerPart> bodies;   // 판자를 뺀 기물, 조립이 바뀌면 마차가 채운다
        private WagonLayout layout;
        private RunnerArmy army;

        public PartBoosts Boosts { get; } = new PartBoosts();   // 이번 대결에만 마차에 걸린 강화
        private readonly object boostSource = new object();
        private readonly List<EquipmentStat> boostBuffer = new List<EquipmentStat>();

        /// <summary>스탯을 걸 마차와 기물 목록을 받는다.</summary>
        /// <param name="entity">마차 전투 개체</param>
        /// <param name="bodies">마차가 채우는 기물 목록</param>
        public WagonCombatStats(Wagon entity, IReadOnlyList<RunnerPart> bodies)
        {
            this.entity = entity;
            this.bodies = bodies;
        }

        /// <summary>새로 만든 조립과 부대를 따른다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="army">이 마차의 부대</param>
        public void Bind(WagonLayout layout, RunnerArmy army)
        {
            this.layout = layout;
            this.army = army;
        }

        /// <summary>강화나 규칙이 바뀐 뒤 기물 체력과 마차·포탑·병사의 스탯을 다시 건다.</summary>
        public void Refresh()
        {
            layout.RefreshRules();
            entity.RefreshPartHp();
            entity.Stats.RemoveModifier(boostSource);
            boostBuffer.Clear();
            Boosts.AppendTo(boostBuffer);
            foreach (EquipmentStat stat in boostBuffer) entity.Stats.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, boostSource));
            entity.Energy.SetMax(entity.Stats.GetValue(EStatType.MaxEnergy));
            RefreshActions();
        }

        /// <summary>기물의 행동과 나가 있는 병사의 스탯만 다시 건다.</summary>
        public void RefreshActions()
        {
            foreach (RunnerPart body in bodies) body.Action?.RefreshStats();
            army?.RefreshStats();
        }
    }
}
