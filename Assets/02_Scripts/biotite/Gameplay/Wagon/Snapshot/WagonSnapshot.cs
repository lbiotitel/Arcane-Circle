using System;
using System.Collections.Generic;
using RunSystem;
using UnityEngine;

namespace WagonSystem
{
    // JSON으로 저장하는 마차 배치 하나: 종족, 만나는 판, 놓인 기물 (적으로 선 모습 그대로라 왼쪽 열이 상대 쪽)
    [Serializable]
    public class WagonSnapshot
    {
        [SerializeField] private string name;
        [SerializeField] private EFaction faction;
        [SerializeField] private int round = 1;
        [SerializeField] private List<PartSnapshot> parts = new List<PartSnapshot>();

        public string Name { get => name; set => name = value; }
        public EFaction Faction { get => faction; set => faction = value; }
        public int Round { get => round; set => round = value; }   // 몇 번째 판에서 만나는 배치인지
        public List<PartSnapshot> Parts => parts;

        /// <summary>조립 모델에 놓인 기물을 그대로 옮겨 적는다.</summary>
        /// <param name="layout">조립 모델</param>
        public void Capture(WagonLayout layout)
        {
            parts.Clear();
            foreach (PlacedPart part in layout.Placed) parts.Add(new PartSnapshot(part, layout.EffectBank.Of(part).StatBoosts.RunBoosts));
        }

        /// <summary>빈 조립 모델에 적힌 기물을 놓는다 (바닥이 되는 판자부터, 이어진 순서대로).</summary>
        /// <param name="layout">기본 차대만 있는 조립 모델</param>
        /// <param name="pieces">기물 전체</param>
        /// <param name="isMirrored">좌우를 뒤집을지 (오른쪽 열이 앞인 플레이어 배치를 적으로 세울 때)</param>
        /// <returns>없어진 기물이나 놓을 수 없는 자리라 빠진 기물 수</returns>
        public int Restore(WagonLayout layout, IReadOnlyList<WagonPartData> pieces, bool isMirrored = false)
        {
            List<(PartSnapshot part, WagonPartData piece)> waiting = new List<(PartSnapshot part, WagonPartData piece)>();
            foreach (PartSnapshot part in parts)
            {
                WagonPartData piece = FindPiece(pieces, part.PieceId);
                if (piece != null) waiting.Add((part, piece));
            }
            int missing = parts.Count - waiting.Count;
            bool isChanged = true;
            while (isChanged)
            {
                isChanged = false;
                for (int i = 0; i < waiting.Count; i++)
                {
                    (PartSnapshot part, WagonPartData piece) = waiting[i];
                    Vector2Int position = part.Position;
                    int rotation = isMirrored ? piece.GetMirroredRotation(part.Rotation) : part.Rotation;
                    if (isMirrored) position.x = layout.GridSize.x - position.x - piece.GetSize(part.Rotation).x;
                    if (!layout.TryRestore(piece, position, rotation, part.Growth, part.KeptShield, part.Boosts, part.IsMirrored != isMirrored)) continue;
                    waiting.RemoveAt(i--);
                    isChanged = true;
                }
            }
            return missing + waiting.Count;
        }

        /// <summary>id로 기물을 찾는다.</summary>
        /// <param name="pieces">기물 전체</param>
        /// <param name="id">기물 id</param>
        /// <returns>기물, 없으면 null</returns>
        private static WagonPartData FindPiece(IReadOnlyList<WagonPartData> pieces, string id)
        {
            foreach (WagonPartData piece in pieces) if (piece.Id == id) return piece;
            return null;
        }
    }
}
