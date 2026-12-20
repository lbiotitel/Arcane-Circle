using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차 격자에 놓인 기물 한 자리: 기물, 왼쪽 위 칸, 회전 단계, 놓은 뒤 지난 판, 지금 걸린 규칙
    public class PlacedPart : IPartAttacker
    {
        public WagonPartData Data { get; }
        public Vector2Int Position { get; internal set; }
        public int Rotation { get; internal set; }                            // 시계 방향 90° 단위 (0~3)
        public IReadOnlyList<Vector2Int> Cells => Data.GetCells(Rotation);   // 회전을 반영한 차지 칸 (Position 기준)
        public Vector2Int Size => Data.GetSize(Rotation);
        public bool IsLocked { get; internal set; }             // 합체하지 않게 잠갔는지

        public double Power { get; internal set; } = 1d;        // 능력·규칙 수치에 곱할 배율
        public bool HasWideReach { get; internal set; }         // 맞닿은 범위가 주변 8칸인지
        public EAim Aim { get; internal set; }                  // 이 기물과 그 병사가 노릴 대상
        public int Growth { get; internal set; } = 1;           // 성장형 보너스가 쌓인 횟수 (놓을 때 1, 판마다 +1)

        public WagonLayout Layout { get; internal set; }        // 놓인 마차 조립 모델, 규칙을 계산할 때 채운다
        public StatContainer RuleStats { get; } = new StatContainer();   // 규칙·강화에서 기물에만 남는 값 (부대 인원·피해 한도 등)
        private readonly List<(PieceEffect effect, PlacedPart giver, double scale)> effects = new List<(PieceEffect effect, PlacedPart giver, double scale)>();   // 지금 걸린 효과와 준 기물, 수치 배율
        public PlacedPart Model { get; internal set; }          // 따라 하는 기물, 없으면 null
        public BarracksPieceData UnitPiece => (Model != null && Model.Data is BarracksPieceData model ? model : Data) as BarracksPieceData;   // 내보낼 병사를 가진 막사 기물
        internal double HpRate { get; set; } = 1d;              // 규칙·강화로 곱해진 최대 체력 배율
        internal double HpBonus { get; set; }                   // 규칙·강화로 더해진 최대 체력
        public double MaxHp => (Data.Hp + HpBonus) * HpRate;
        public double Thorns { get; internal set; }             // 맞을 때 공격자에게 주는 피해
        public double BlastRate { get; internal set; } = 1d;    // 폭발 피해 배율
        public double Evasion { get; internal set; }            // 직접 공격을 피할 확률

        public bool IsBroken { get; internal set; }             // 대결 중 부서졌는지, 부서지면 공격·소환·규칙이 멈춘다
        public PartBoosts Boosts { get; } = new PartBoosts();   // 능력으로 쌓인 강화
        public StatusHolder Status { get; } = new StatusHolder();   // 걸린 상태이상
        public int SquadBonus { get; internal set; }            // 이번 대결에서 부대마다 더 나오는 병사 수
        public double DuelGold { get; internal set; }           // 이번 대결에서 능력으로 번 골드
        public double KeptShield { get; internal set; }         // 다음 대결로 가져갈 보호막
        PlacedPart IPartAttacker.Part => this;                  // 폭발처럼 기물이 직접 준 피해를 자기 몫으로 센다

        /// <summary>놓인 자리를 만든다.</summary>
        /// <param name="data">기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        public PlacedPart(WagonPartData data, Vector2Int position, int rotation)
        {
            Data = data;
            Position = position;
            Rotation = rotation;
        }

        /// <summary>이번 대결에만 쓰는 강화와 상태이상을 없앤다.</summary>
        public void ClearDuel()
        {
            Boosts.ClearDuel();
            Status.Clear();
            SquadBonus = 0;
            DuelGold = 0d;
        }

        /// <summary>걸린 효과와 효과가 바꾼 성질을 모두 되돌린다.</summary>
        internal void ClearEffects()
        {
            effects.Clear();
            Power = 1d;
            HasWideReach = false;
            Aim = EAim.None;
            Model = null;
        }

        /// <summary>규칙·강화에서 모은 것 중 기물에만 남는 값을 다시 채운다.</summary>
        /// <param name="stats">모은 스탯</param>
        internal void SetRuleStats(IReadOnlyList<StatModifier> stats)
        {
            RuleStats.RemoveModifier(this);
            foreach (StatModifier stat in stats)
            {
                if (!WagonLayout.IsPartStat(stat.Type)) continue;
                if (!RuleStats.Contains(stat.Type)) RuleStats.AddStat(new ModifierStat(stat.Type, 0d));
                RuleStats.AddModifier(stat, this);
            }
        }

        /// <summary>효과를 건다.</summary>
        /// <param name="effect">걸 효과</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <param name="scale">수치 배율 (준 기물의 배율 × 센 개수)</param>
        public void AddEffect(PieceEffect effect, PlacedPart giver, double scale)
        {
            effects.Add((effect, giver, scale));
        }

        /// <summary>걸린 효과들이 이번 공격을 차례로 고치게 한다.</summary>
        /// <param name="shot">이번 공격</param>
        public void ModifyShot(Shot shot)
        {
            foreach ((PieceEffect effect, PlacedPart _, double scale) in effects) effect.ModifyShot(shot, scale);
        }

        /// <summary>걸린 효과들이 이번 피해를 차례로 고치게 한다.</summary>
        /// <param name="hit">이번 피해</param>
        public void ModifyHit(Hit hit)
        {
            foreach ((PieceEffect effect, PlacedPart giver, double scale) in effects) effect.ModifyHit(hit, giver, scale);
        }

        /// <summary>걸린 효과들이 이번 회복을 차례로 고치게 한다.</summary>
        /// <param name="recovery">이번 회복</param>
        public void ModifyHeal(Recovery recovery)
        {
            foreach ((PieceEffect effect, PlacedPart _, double _) in effects) effect.ModifyHeal(recovery);
        }

        /// <summary>이 기물이 받을 상태이상을 누가 받을지 정한다.</summary>
        /// <returns>대신 받을 기물, 없으면 자기 자신</returns>
        public PlacedPart RedirectStatus()
        {
            foreach ((PieceEffect effect, PlacedPart giver, double _) in effects)
            {
                PlacedPart proxy = effect.RedirectStatus(giver);
                if (proxy != null && !proxy.IsBroken) return proxy;
            }
            return this;
        }

        /// <summary>걸린 효과들이 빌려 주는 능력을 모은다.</summary>
        /// <param name="result">능력을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void CollectAbilities(List<PieceAbility> result)
        {
            foreach ((PieceEffect effect, PlacedPart _, double _) in effects) effect.CollectAbilities(this, result);
        }

        /// <summary>이 기물이 그 칸을 차지하는지 확인한다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>차지하는지</returns>
        public bool Covers(Vector2Int cell)
        {
            Vector2Int offset = cell - Position;
            foreach (Vector2Int shapeCell in Cells)
            {
                if (shapeCell == offset) return true;
            }
            return false;
        }
    }
}
