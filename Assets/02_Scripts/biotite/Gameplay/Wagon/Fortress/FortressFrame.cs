using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 만든 요새에서 마차가 쓸 값: 크기와 움직일 부분
    public class FortressFrame
    {
        public Rect Deck { get; }             // 바닥 바깥 둘레 (x는 좌우, y는 앞뒤, 마차 로컬 m)
        public float Reach { get; }           // 마부 자리에서 바닥 끝까지 가장 먼 거리 (m)
        public float SitDepth { get; }        // 앉을 때 내려가는 높이 (m)

        public FortressDrive Drive { get; }   // 다리나 큰 바퀴
        public FortressGate Gate { get; }     // 지상군이 나오는 상대 쪽 옆문
        public IReadOnlyList<(PlacedPart part, Transform model)> Planks { get; }   // 깐 판자와 그 기물

        /// <summary>만든 것을 묶는다.</summary>
        /// <param name="deck">바닥 바깥 둘레</param>
        /// <param name="reach">마부 자리에서 바닥 끝까지 거리 (m)</param>
        /// <param name="sitDepth">앉을 때 내려가는 높이 (m)</param>
        /// <param name="drive">다리나 큰 바퀴</param>
        /// <param name="gate">옆문</param>
        /// <param name="planks">깐 판자와 그 기물</param>
        public FortressFrame(Rect deck, float reach, float sitDepth, FortressDrive drive, FortressGate gate, IReadOnlyList<(PlacedPart part, Transform model)> planks)
        {
            Deck = deck;
            Reach = reach;
            SitDepth = sitDepth;
            Drive = drive;
            Gate = gate;
            Planks = planks;
        }
    }
}
