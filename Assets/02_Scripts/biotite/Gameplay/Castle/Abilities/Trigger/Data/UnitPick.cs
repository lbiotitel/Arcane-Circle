using System;
using System.Collections.Generic;
using UnityEngine;

namespace CastleSystem
{
    // 효과를 받을 병사를 어디서 고르는지
    public enum EUnitSource
    {
        Event,      // 사건을 일으킨 병사, 없으면 받을 막사의 병사 모두
        Target,     // 사건에서 맞거나 쓰러진 병사
        Barracks,   // 받을 막사의 병사
        Ours,       // 우리 병사
        Enemy,      // 적 병사
    }

    // 여럿 중에서 고르는 순서
    public enum EUnitOrder
    {
        Random,     // 무작위
        Weakest,    // 체력이 낮은 순
        Strongest,  // 체력이 높은 순
        NearFort,   // 우리 성에 가까운 순
        Farthest,   // 우리 성에서 먼 순
        MostHurt,   // 남은 체력 비율이 낮은 순
    }

    // 능력이 효과를 줄 병사를 고르는 방법
    [Serializable]
    public struct UnitPick
    {
        [SerializeField] private EUnitSource from;        // 어디서 고를지
        [SerializeField, Min(0f)] private float radius;   // 사건이 일어난 자리에서 이 안의 병사만 (m), 0이면 어디든
        [SerializeField] private EUnitOrder order;        // 고르는 순서
        [SerializeField, Min(0)] private int count;       // 고를 수, 0이면 모두
        [SerializeField, Range(0f, 1f)] private float share;   // 고를 비율, 0이면 비율로 고르지 않음

        public EUnitSource From => from;

        /// <summary>조건에 맞는 병사를 고른다.</summary>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="rival">상대 쪽</param>
        /// <param name="triggerEvent">사건</param>
        /// <param name="targets">받을 기물</param>
        /// <returns>고른 병사</returns>
        public List<Unit> Collect(DuelTeam team, DuelTeam rival, TriggerEvent triggerEvent, IReadOnlyList<PartBody> targets)
        {
            List<Unit> units = new List<Unit>();
            bool isReinforced = from == EUnitSource.Barracks && triggerEvent.Trigger == ETrigger.Reinforced;   // 지원군이 나온 사건이면 막사 전체가 아니라 그 지원군만
            if ((from == EUnitSource.Event || isReinforced) && !ReferenceEquals(triggerEvent.Unit, null)) AddAlive(units, triggerEvent.Unit);
            else if (from == EUnitSource.Target) AddAlive(units, triggerEvent.Target as Unit);
            else if (team.CastleController == null) return units;
            else if (from == EUnitSource.Ours) foreach (Unit unit in team.CastleController.Army.Alive) AddAlive(units, unit);
            else if (from == EUnitSource.Enemy) foreach (Unit unit in rival.CastleController.Army.Alive) AddAlive(units, unit);
            else AddSquads(units, team, targets);
            if (radius > 0f) RemoveFar(units, triggerEvent.Position);
            int limit = share > 0f ? Mathf.CeilToInt(units.Count * share) : count;
            if (limit == 0 || units.Count <= limit) return units;
            Sort(units, team.CastleController.Castle.Position);
            units.RemoveRange(limit, units.Count - limit);
            return units;
        }

        /// <summary>싸우고 있는 병사면 넣는다.</summary>
        /// <param name="units">넣을 목록</param>
        /// <param name="unit">병사</param>
        private static void AddAlive(List<Unit> units, Unit unit)
        {
            if (UnitArmy.IsFighting(unit)) units.Add(unit);
        }

        /// <summary>받을 막사가 내보낸 병사를 넣는다.</summary>
        /// <param name="units">넣을 목록</param>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="targets">받을 기물</param>
        private static void AddSquads(List<Unit> units, DuelTeam team, IReadOnlyList<PartBody> targets)
        {
            HashSet<PlacedPart> owners = new HashSet<PlacedPart>();
            foreach (PartBody target in targets) owners.Add(target.Part);
            foreach (Unit unit in team.CastleController.Army.Alive) if (owners.Contains(unit.Part)) AddAlive(units, unit);
        }

        /// <summary>자리에서 먼 병사를 뺀다.</summary>
        /// <param name="units">병사 목록</param>
        /// <param name="center">가운데 자리</param>
        private void RemoveFar(List<Unit> units, Vector3 center)
        {
            float limit = radius * radius;
            units.RemoveAll(unit =>
            {
                Vector3 offset = unit.Position - center;
                offset.y = 0f;
                return offset.sqrMagnitude > limit;
            });
        }

        /// <summary>고르는 순서대로 세운다.</summary>
        /// <param name="units">병사 목록</param>
        /// <param name="fort">우리 성의 자리</param>
        private void Sort(List<Unit> units, Vector3 fort)
        {
            Dictionary<Unit, double> scores = new Dictionary<Unit, double>();
            foreach (Unit unit in units) scores[unit] = Score(unit, fort);
            units.Sort((a, b) => scores[a].CompareTo(scores[b]));
        }

        /// <summary>먼저 고를수록 낮은 점수를 낸다.</summary>
        /// <param name="unit">병사</param>
        /// <param name="fort">우리 성의 자리</param>
        /// <returns>점수</returns>
        private double Score(Unit unit, Vector3 fort)
        {
            return order switch
            {
                EUnitOrder.Weakest => unit.Hp,
                EUnitOrder.Strongest => -unit.Hp,
                EUnitOrder.NearFort => (unit.Position - fort).sqrMagnitude,
                EUnitOrder.Farthest => -(unit.Position - fort).sqrMagnitude,
                EUnitOrder.MostHurt => unit.Hp / unit.MaxHp,
                _ => UnityEngine.Random.value,
            };
        }

        /// <summary>누구를 고르는지 문구로 바꾼다.</summary>
        /// <param name="area">받을 기물 범위의 이름</param>
        /// <returns>기물 문구 앞에 붙일 글</returns>
        public string Describe(string area)
        {
            string near = radius > 0f ? "주변 " : string.Empty;
            string sort = order switch
            {
                EUnitOrder.Weakest => "체력이 가장 낮은 ",
                EUnitOrder.Strongest => "체력이 가장 높은 ",
                EUnitOrder.NearFort => "우리 성에 가장 가까운 ",
                EUnitOrder.Farthest => from == EUnitSource.Enemy ? "가장 뒤의 " : "맨 앞의 ",   // 우리 성에서 먼 쪽이 적에게는 뒤, 우리에게는 앞이다
                EUnitOrder.MostHurt => "가장 많이 다친 ",
                _ => string.Empty,
            };
            string who = from switch
            {
                EUnitSource.Event => "그 병사",
                EUnitSource.Target => "맞은 병사",
                EUnitSource.Barracks => $"{area} 병사",
                EUnitSource.Ours => "우리 병사",
                _ => "적 병사",
            };
            string amount = share > 0f ? $" {share * 100f:0}%" : count > 0 ? $" {count}명" : string.Empty;
            string all = near.Length == 0 && amount.Length == 0 && from >= EUnitSource.Ours ? "모든 " : string.Empty;
            return $"{all}{near}{sort}{who}{amount} ";
        }
    }
}
