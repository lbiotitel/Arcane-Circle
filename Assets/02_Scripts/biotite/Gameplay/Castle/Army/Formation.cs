using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 줄지어 나올 부대의 자리: 불린 부대를 모아 분대마다 네모나게, 앞뒤 두 줄로 나눠 근접은 앞에 원거리는 뒤에 세운다
    public class Formation
    {
        // 정렬할 부대 하나
        public class Squad
        {
            public PlacedPart Part;             // 부른 막사
            public BarracksPieceData Piece;     // 병사의 모습·공격을 가진 막사 기물
            public StatContainer Bonuses;       // 막사가 병사에게 주는 보너스
            public int Count;                   // 병사 수
        }

        // 병사 하나가 설 자리
        public struct Slot
        {
            public Squad Squad;
            public int Order;          // 분대에서 몇 번째인지 (0부터)
            public Vector3 Position;   // 땅 높이의 월드 좌표
            public float Delay;        // 막사에서 나올 때까지 시간 (초)
        }

        private const float UNIT_GAP = 0.5f;       // 한 분대 안에서 병사 사이 거리, 덩치가 크면 크기만큼 늘어난다 (m)
        private const float SQUAD_GAP = 1f;        // 분대 사이 거리 (m)
        private const float FRONT_GAP = 0.8f;      // 진영 앞 끝에서 맨 뒷줄 병사까지 거리 (m)

        private const float LEAVE_TIME = 1f;       // 한 막사의 병사가 모두 나오는 시간 (초)

        private readonly List<Squad> waiting = new List<Squad>();   // 아직 세우지 않은 부대

        /// <summary>정렬할 부대를 받아 둔다.</summary>
        /// <param name="squad">부대</param>
        public void Add(Squad squad)
        {
            waiting.Add(squad);
        }

        /// <summary>받아 둔 부대를 앞줄과 뒷줄로 반씩 나눠 병사마다 자리를 주고 비운다 (홀수면 앞줄이 하나 많다).</summary>
        /// <param name="edge">진영 앞 끝 (땅 높이)</param>
        /// <param name="forward">상대가 있는 방향</param>
        /// <returns>병사들의 자리</returns>
        public List<Slot> Arrange(Vector3 edge, Vector3 forward)
        {
            waiting.Sort(CompareFront);
            int frontCount = (waiting.Count + 1) / 2;
            List<Squad> front = waiting.GetRange(0, frontCount);
            List<Squad> back = waiting.GetRange(frontCount, waiting.Count - frontCount);
            List<Slot> slots = new List<Slot>();
            float backLine = FRONT_GAP + DepthOf(back);
            float frontLine = back.Count > 0 ? backLine + SQUAD_GAP + DepthOf(front) : FRONT_GAP + DepthOf(front);
            PlaceRow(front, edge + forward * frontLine, forward, slots);
            PlaceRow(back, edge + forward * backLine, forward, slots);
            waiting.Clear();
            return slots;
        }

        /// <summary>한 줄의 분대를 가운데에 맞춰 옆으로 나란히 놓는다.</summary>
        /// <param name="squads">그 줄의 분대</param>
        /// <param name="center">그 줄 맨 앞 병사들이 설 선의 가운데</param>
        /// <param name="forward">상대가 있는 방향</param>
        /// <param name="slots">자리를 더할 목록</param>
        private static void PlaceRow(List<Squad> squads, Vector3 center, Vector3 forward, List<Slot> slots)
        {
            float width = (squads.Count - 1) * SQUAD_GAP;
            foreach (Squad squad in squads) width += WidthOf(squad);
            float side = -width * 0.5f;
            foreach (Squad squad in squads)
            {
                FillBlock(squad, center + Vector3.forward * (side + WidthOf(squad) * 0.5f), forward, slots);
                side += WidthOf(squad) + SQUAD_GAP;
            }
        }

        /// <summary>분대 하나를 정사각형에 가깝게 앞에서부터 채운다.</summary>
        /// <param name="squad">분대</param>
        /// <param name="front">맨 앞 병사들이 설 선의 가운데</param>
        /// <param name="forward">상대가 있는 방향</param>
        /// <param name="slots">자리를 더할 목록</param>
        private static void FillBlock(Squad squad, Vector3 front, Vector3 forward, List<Slot> slots)
        {
            int columns = ColumnsOf(squad);
            float gap = GapOf(squad);
            front -= forward * ((gap - UNIT_GAP) * 0.5f);   // 덩치 큰 병사는 몸 절반만큼 물러선다
            for (int i = 0; i < squad.Count; i++)
            {
                float side = (i % columns - (columns - 1) * 0.5f) * gap;
                Vector3 position = front - forward * (i / columns * gap) + Vector3.forward * (side * RivalField.DEPTH_STRETCH);
                slots.Add(new Slot { Squad = squad, Order = i, Position = position, Delay = LEAVE_TIME * i / squad.Count });
            }
        }

        /// <summary>분대가 옆으로 몇 명씩 서는지 구한다.</summary>
        /// <param name="squad">분대</param>
        /// <returns>한 줄의 병사 수</returns>
        private static int ColumnsOf(Squad squad)
        {
            return Mathf.CeilToInt(Mathf.Sqrt(squad.Count));
        }

        /// <summary>분대의 옆 폭을 화면에서 줄어 보이는 만큼 늘려 구한다.</summary>
        /// <param name="squad">분대</param>
        /// <returns>양 끝 병사 사이 거리에 덩치를 더한 폭 (m)</returns>
        private static float WidthOf(Squad squad)
        {
            return (ColumnsOf(squad) * GapOf(squad) - UNIT_GAP) * RivalField.DEPTH_STRETCH;
        }

        /// <summary>병사 덩치에 맞춰 분대 안에서 떨어져 설 거리를 구한다.</summary>
        /// <param name="squad">분대</param>
        /// <returns>병사 사이 거리 (m)</returns>
        private static float GapOf(Squad squad)
        {
            return UNIT_GAP * Mathf.Max(1f, squad.Piece.UnitScale);
        }

        /// <summary>한 줄에서 가장 깊은 분대의 깊이를 구한다.</summary>
        /// <param name="squads">그 줄의 분대</param>
        /// <returns>맨 앞 병사와 맨 뒤 병사 사이 거리 (m), 분대가 없으면 0</returns>
        private static float DepthOf(List<Squad> squads)
        {
            float depth = 0f;
            foreach (Squad squad in squads) depth = Mathf.Max(depth, ((squad.Count - 1) / ColumnsOf(squad) + 1) * GapOf(squad) - UNIT_GAP);
            return depth;
        }

        /// <summary>앞줄 순서를 정한다: 사거리가 짧은 부대가 앞, 같으면 체력이 높은 부대가 앞이다.</summary>
        /// <param name="a">부대</param>
        /// <param name="b">다른 부대</param>
        /// <returns>a가 앞이면 음수</returns>
        private static int CompareFront(Squad a, Squad b)
        {
            int range = a.Piece.UnitRange.CompareTo(b.Piece.UnitRange);
            return range != 0 ? range : b.Piece.UnitStats.GetBaseValue(EStatType.MaxHp).CompareTo(a.Piece.UnitStats.GetBaseValue(EStatType.MaxHp));
        }
    }
}
