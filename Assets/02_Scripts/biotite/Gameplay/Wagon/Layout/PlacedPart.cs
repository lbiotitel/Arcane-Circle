using System.Collections.Generic;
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

        public double Power => 1d + Traits.Sum(ETrait.PowerUp);   // 능력·규칙 수치에 곱할 배율
        public int Growth { get; internal set; } = 1;           // 성장형 보너스가 쌓인 횟수 (놓을 때 1, 판마다 +1)

        public WagonLayout Layout { get; internal set; }        // 놓인 마차 조립 모델, 규칙을 계산할 때 채운다
        public PartTraits Traits { get; } = new PartTraits();   // 지금 걸린 특수 동작
        private readonly List<(PieceEffect effect, double scale)> effects = new List<(PieceEffect effect, double scale)>();   // 지금 걸린 효과와 수치 배율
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

        /// <summary>걸린 효과를 모두 뺀다.</summary>
        public void ClearEffects()
        {
            effects.Clear();
        }

        /// <summary>효과를 건다.</summary>
        /// <param name="effect">걸 효과</param>
        /// <param name="scale">수치 배율 (준 기물의 배율 × 센 개수)</param>
        public void AddEffect(PieceEffect effect, double scale)
        {
            effects.Add((effect, scale));
        }

        /// <summary>걸린 효과들이 이번 공격을 차례로 고치게 한다.</summary>
        /// <param name="shot">이번 공격</param>
        public void ModifyShot(Shot shot)
        {
            foreach ((PieceEffect effect, double scale) in effects) effect.ModifyShot(shot, scale);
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
