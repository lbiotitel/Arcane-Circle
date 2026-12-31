using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 줄지어 나올 부대의 자리: 불린 부대를 모아 좁은 길 폭에 맞춰 분대를 앞뒤로 이어 세운다, 근접이 앞이고 원거리가 뒤다
    public class Formation
    {
        // 정렬할 부대 하나
        public class Squad
        {
            public PlacedPart Part;             // 부른 막사
            public UnitData UnitData;           // 병사 데이터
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

        private const float UNIT_GAP = 0.5f;       // 한 분대 안에서 앞뒤 병사 사이 거리, 덩치가 크면 크기만큼 늘어난다 (m)
        private const float SIDE_GAP = 0.4f;       // 길 폭 방향으로 병사 사이 거리, 덩치가 크면 늘어난다 (m)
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

        /// <summary>받아 둔 부대를 앞에서부터 한 분대씩 이어 세우고 비운다, 길면 앞뒤 간격을 좁힌다.</summary>
        /// <param name="edge">진영 앞 끝 (땅 높이)</param>
        /// <param name="forward">상대가 있는 방향</param>
        /// <param name="room">진영 앞 끝에서 부대가 쓸 수 있는 거리 (m)</param>
        /// <returns>병사들의 자리</returns>
        public List<Slot> Arrange(Vector3 edge, Vector3 forward, float room)
        {
            waiting.Sort(CompareFront);
            float length = (waiting.Count - 1) * SQUAD_GAP;
            foreach (Squad squad in waiting) length += DepthOf(squad);
            float squeeze = length > 0f ? Mathf.Clamp01((room - FRONT_GAP) / length) : 1f;
            List<Slot> slots = new List<Slot>();
            float line = length;
            foreach (Squad squad in waiting)
            {
                FillBlock(squad, edge + forward * FRONT_GAP, forward, line, squeeze, slots);
                line -= DepthOf(squad) + SQUAD_GAP;
            }
            waiting.Clear();
            return slots;
        }

        /// <summary>분대 하나를 길 폭만큼 나란히 앞에서부터 채운다.</summary>
        /// <param name="squad">분대</param>
        /// <param name="origin">맨 뒷줄 병사가 설 선의 가운데</param>
        /// <param name="forward">상대가 있는 방향</param>
        /// <param name="line">뒷줄에서 이 분대 맨 앞줄까지 거리 (m)</param>
        /// <param name="squeeze">앞뒤 간격을 좁히는 비율</param>
        /// <param name="slots">자리를 더할 목록</param>
        private static void FillBlock(Squad squad, Vector3 origin, Vector3 forward, float line, float squeeze, List<Slot> slots)
        {
            int columns = ColumnsOf(squad);
            for (int i = 0; i < squad.Count; i++)
            {
                int row = i / columns;
                int rowCount = Mathf.Min(columns, squad.Count - row * columns);
                float side = (i % columns - (rowCount - 1) * 0.5f) * SIDE_GAP * SizeOf(squad);
                float ahead = (line - row * UNIT_GAP * SizeOf(squad)) * squeeze;
                slots.Add(new Slot { Squad = squad, Order = i, Position = origin + forward * ahead + Vector3.forward * side, Delay = LEAVE_TIME * i / squad.Count });
            }
        }

        /// <summary>길 폭에 나란히 설 수 있는 병사 수를 구한다.</summary>
        /// <param name="squad">분대</param>
        /// <returns>한 줄의 병사 수</returns>
        private static int ColumnsOf(Squad squad)
        {
            return Mathf.FloorToInt(BattleLane.HALF_WIDTH * 2f / (SIDE_GAP * SizeOf(squad))) + 1;
        }

        /// <summary>간격에 곱할 병사 덩치를 구한다.</summary>
        /// <param name="squad">분대</param>
        /// <returns>크기 배율 (1 이상)</returns>
        private static float SizeOf(Squad squad)
        {
            return Mathf.Max(1f, squad.UnitData.Scale);
        }

        /// <summary>분대의 앞뒤 길이를 구한다.</summary>
        /// <param name="squad">분대</param>
        /// <returns>맨 앞 병사와 맨 뒤 병사 사이 거리 (m)</returns>
        private static float DepthOf(Squad squad)
        {
            return (squad.Count - 1) / ColumnsOf(squad) * UNIT_GAP * SizeOf(squad);
        }

        /// <summary>앞줄 순서를 정한다: 사거리가 짧은 부대가 앞, 같으면 체력이 높은 부대가 앞이다.</summary>
        /// <param name="a">부대</param>
        /// <param name="b">다른 부대</param>
        /// <returns>a가 앞이면 음수</returns>
        private static int CompareFront(Squad a, Squad b)
        {
            int range = a.UnitData.Range.CompareTo(b.UnitData.Range);
            return range != 0 ? range : b.UnitData.Stats.GetBaseValue(EStatType.MaxHp).CompareTo(a.UnitData.Stats.GetBaseValue(EStatType.MaxHp));
        }
    }
}
