using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차 격자에 놓인 기물 한 자리: 기물, 왼쪽 위 칸, 회전 단계, 놓은 뒤 지난 판 (걸린 패시브는 AppliedPassives, 대결 중 상태는 PartDuelState가 든다)
    public class PlacedPart : IPartAttacker
    {
        public WagonPartData Data { get; }
        public Vector2Int Position { get; internal set; }
        public int Rotation { get; internal set; }                            // 시계 방향 90° 단위 (0~3)
        public IReadOnlyList<Vector2Int> Cells => Data.GetCells(Rotation);   // 회전을 반영한 차지 칸 (Position 기준)
        public Vector2Int Size => Data.GetSize(Rotation);
        public bool IsLocked { get; internal set; }             // 합체하지 않게 잠갔는지
        public int Growth { get; internal set; } = 1;           // 성장형 보너스가 쌓인 횟수 (놓을 때 1, 판마다 +1)

        public AppliedPassives Applied { get; } = new AppliedPassives();        // 이 기물에 걸린 패시브 결과 (스탯·효과)
        public PartDuelState PartDuelState { get; } = new PartDuelState();   // 대결 중 상태
        public bool IsIntact => !Data.IsPlank && !PartDuelState.IsBroken;   // 싸울 수 있는 기물인지 (판자가 아니고 부서지지 않음)

        public WagonPartData MimickedData => Applied.Mimicked?.Data;   // 따라 하는 기물의 데이터, 없으면 null
        public BarracksPieceData UnitPiece => MimickedData as BarracksPieceData ?? Data as BarracksPieceData;   // 내보낼 병사를 가진 막사 기물 (막사를 따라 하면 그 막사)
        public double MaxHp => (Data.Hp + Applied.HpBonus) * Applied.HpRate;

        public PartBoosts Boosts { get; } = new PartBoosts();   // 능력으로 쌓인 강화
        public double KeptShield { get; internal set; }         // 다음 대결로 가져갈 보호막
        PlacedPart IPartAttacker.Part => this;                  // 폭발처럼 기물이 직접 준 피해를 자기 몫으로 센다
        IStatusTarget IPartAttacker.Striker => null;            // 기물이 직접 준 피해는 맞받아칠 몸이 없다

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

        /// <summary>기물 스탯을 능력 수치 증가에 맞춰 모은다.</summary>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendStats(List<StatModifier> result)
        {
            foreach (StatModifier stat in Data.Stats) result.Add(new StatModifier(stat.Type, stat.ModType, stat.Value * Applied.Power));
        }

        /// <summary>이번 대결에만 쓰는 강화와 상태이상을 없앤다.</summary>
        public void ClearDuel()
        {
            Boosts.ClearDuel();
            PartDuelState.Clear();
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

    // 놓인 기물 하나의 대결 중 상태
    public class PartDuelState
    {
        public bool IsBroken { get; private set; }                  // 부서졌는지, 부서지면 공격·소환·패시브가 멈춘다
        public StatusHolder Status { get; } = new StatusHolder();   // 걸린 상태이상

        public int SquadBonus { get; internal set; }   // 부대마다 더 나오는 병사 수
        public double Gold { get; internal set; }      // 능력으로 번 골드

        /// <summary>부서진 것으로 표시한다.</summary>
        public void Break()
        {
            IsBroken = true;
        }

        /// <summary>다시 멀쩡한 것으로 표시한다.</summary>
        public void Mend()
        {
            IsBroken = false;
        }

        /// <summary>이번 대결에만 쓰는 값을 비운다 (부서진 표시는 판이 끝날 때 지운다).</summary>
        public void Clear()
        {
            Status.Clear();
            SquadBonus = 0;
            Gold = 0d;
        }
    }
}
