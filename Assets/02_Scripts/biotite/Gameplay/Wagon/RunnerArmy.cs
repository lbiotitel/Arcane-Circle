using System;
using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 한 마차의 병사 전부: 막사나 능력이 부르면 만들어 스탯을 걸고 진영에 넣으며, 시간이 끝나거나 쓰러지면 치우고 알린다
    public class RunnerArmy
    {
        private const int MAX_FIELD_UNITS = 60;       // 한 진영이 동시에 내보낼 수 있는 병사 수
        private const float SPAWN_SPREAD = 0.3f;      // 나오는 자리를 흩는 반경 (m)

        private readonly RunnerEscort prefab;
        private readonly WagonLayout layout;
        private readonly Wagon wagon;                        // 병사가 따를 공격력을 가진 마차
        private readonly IReadOnlyList<Entity> hostiles;     // 상대 진영 전투원
        private readonly List<Entity> allies;                // 우리 진영 전투원, 살아 있는 병사를 넣고 뺀다

        private readonly List<RunnerEscort> alive = new List<RunnerEscort>();
        private readonly List<EquipmentStat> stats = new List<EquipmentStat>();   // 병사 하나에 걸 스탯

        public bool HasRoom => alive.Count < MAX_FIELD_UNITS;

        public event Action<Entity, DamageResult> OnUnitDamaged;   // 병사가 맞음
        public event Action<PlacedPart, Vector3> OnUnitDied;       // 병사가 쓰러짐 (내보낸 부품, 자리)
        public event Action<PlacedPart, Vector3> OnUnitAttacked;   // 막사가 자기 병사로 공격함 (막사, 노린 자리)

        /// <summary>병사 원본과 스탯을 계산할 조립·마차, 두 진영 목록을 받는다.</summary>
        /// <param name="prefab">병사 프리팹</param>
        /// <param name="layout">마차 조립</param>
        /// <param name="wagon">마차</param>
        /// <param name="hostiles">노릴 상대 전투원 목록</param>
        /// <param name="allies">병사를 넣고 뺄 우리 전투원 목록</param>
        public RunnerArmy(RunnerEscort prefab, WagonLayout layout, Wagon wagon, IReadOnlyList<Entity> hostiles, List<Entity> allies)
        {
            this.prefab = prefab;
            this.layout = layout;
            this.wagon = wagon;
            this.hostiles = hostiles;
            this.allies = allies;
        }

        /// <summary>자리가 남으면 흩어진 자리에 병사 하나를 만들어 스탯을 걸고 체력을 채운 뒤 진영에 넣는다.</summary>
        /// <param name="owner">병사를 부른 부품</param>
        /// <param name="card">병사 정보를 가진 막사 카드</param>
        /// <param name="position">나올 자리</param>
        /// <param name="rotation">처음 보는 방향</param>
        public void Spawn(PlacedPart owner, BarracksCardData card, Vector3 position, Quaternion rotation)
        {
            if (!HasRoom) return;
            Vector2 spread = Random.insideUnitCircle * SPAWN_SPREAD;
            RunnerEscort escort = Object.Instantiate(prefab, position + new Vector3(spread.x, 0f, spread.y), rotation);
            escort.SetLook(card);
            escort.Init(owner, card, hostiles);
            CollectStats(owner, card);
            escort.Configure(GetAttack(card), stats);
            escort.Refill();
            escort.OnDamaged += HandleDamaged;
            escort.OnAttacked += HandleAttacked;
            alive.Add(escort);
            allies.Add(escort);
        }

        /// <summary>시간이 끝난 병사는 치우고 쓰러진 병사는 떨어뜨리며 알린다.</summary>
        public void Tick()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                RunnerEscort escort = alive[i];
                if (escort != null && !escort.Expired) continue;
                alive.RemoveAt(i);
                bool died = escort != null && escort.IsDead;
                Remove(escort);
                if (died) OnUnitDied?.Invoke(escort.Part, escort.Position);
            }
        }

        /// <summary>살아 있는 병사의 스탯을 지금 조립과 강화로 다시 건다.</summary>
        public void RefreshStats()
        {
            foreach (RunnerEscort escort in alive)
            {
                if (escort == null) continue;
                CollectStats(escort.Part, escort.Card);
                escort.Configure(GetAttack(escort.Card), stats);
            }
        }

        /// <summary>막사가 지금 내보낼 병사의 스탯을 미리 계산한다 (툴팁용).</summary>
        /// <param name="barracks">막사 부품</param>
        /// <returns>병사가 나가면 가질 스탯</returns>
        public StatContainer PreviewStats(PlacedPart barracks)
        {
            BarracksCardData card = (BarracksCardData)barracks.Data;
            CollectStats(barracks, card);
            return RunnerEscort.PreviewStats(GetAttack(card), stats);
        }

        /// <summary>살아 있는 병사를 모두 없앤다.</summary>
        public void Clear()
        {
            foreach (RunnerEscort escort in alive) Remove(escort);
            alive.Clear();
        }

        /// <summary>병사 하나의 기본 공격력을 구한다 (레벨 1 부대가 마차 공격력을 나눠 가진다).</summary>
        /// <param name="card">막사 카드</param>
        /// <returns>공격력</returns>
        private double GetAttack(BarracksCardData card)
        {
            return wagon.Stats.GetValue(EStatType.Attack) / card.UnitSquad;
        }

        /// <summary>병사에 걸 스탯을 모은다 (막사가 불렀으면 막사의 강화·이웃 보너스까지, 다른 부품이면 레벨 공격력만).</summary>
        /// <param name="owner">병사를 부른 부품</param>
        /// <param name="card">막사 카드</param>
        private void CollectStats(PlacedPart owner, BarracksCardData card)
        {
            stats.Clear();
            if (card.UnitHpScale != 1f) stats.Add(new EquipmentStat(EStatType.MaxHp, EStatModType.PercentMult, card.UnitHpScale - 1d));
            foreach (EquipmentStat stat in card.Stats) stats.Add(new EquipmentStat(stat.Type, stat.ModType, stat.Value * owner.LevelScale));
            if (owner.Data.Kind == EWagonPartKind.Barracks)
            {
                layout.AppendBoostStats(owner, stats);
                layout.GetReceivedBonuses(owner, stats);
            }
            else if (owner.Level > 1) stats.Add(new EquipmentStat(EStatType.Attack, EStatModType.PercentAdd, owner.LevelScale - 1d));
        }

        /// <summary>병사가 맞았음을 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleDamaged(Entity unit, DamageResult result)
        {
            OnUnitDamaged?.Invoke(unit, result);
        }

        /// <summary>막사가 자기 병사로 공격했음을 알린다 (능력으로 부른 다른 병사는 세지 않는다).</summary>
        /// <param name="escort">공격한 병사</param>
        /// <param name="point">노린 자리</param>
        private void HandleAttacked(RunnerEscort escort, Vector3 point)
        {
            if (escort.Card == escort.Part.Data) OnUnitAttacked?.Invoke(escort.Part, point);
        }

        /// <summary>병사를 우리 진영에서 빼고, 쓰러졌으면 떨어뜨리고 아니면 바로 없앤다.</summary>
        /// <param name="escort">치울 병사</param>
        private void Remove(RunnerEscort escort)
        {
            allies.Remove(escort);
            if (escort == null) return;
            escort.OnDamaged -= HandleDamaged;
            escort.OnAttacked -= HandleAttacked;
            if (escort.IsDead) escort.Fall();
            else Object.Destroy(escort.gameObject);
        }
    }
}
