using System;
using System.Collections.Generic;
using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 매칭: 내 배치를 서버에 올리고 남의 배치를 받는다, 못 받으면 로컬 배치로 대신한다
    public class PvpMatcher
    {
        private readonly EnemyMatcher local;
        private readonly HashSet<string> pieceIds = new HashSet<string>();

        private readonly Action<string, int, int> upload;              // 배치 JSON, 판 번호, 트로피 수
        private readonly Action<int, int, Action<string>> findOpponent;   // 판 번호, 트로피 수, 받은 JSON (실패면 null)

        /// <summary>로컬 매칭과 기물 목록, 서버 함수를 받는다.</summary>
        /// <param name="local">서버에서 못 받을 때 쓸 로컬 매칭</param>
        /// <param name="pieces">기물 전체, 받은 배치의 기물 id를 확인한다</param>
        /// <param name="upload">배치를 올리는 서버 함수</param>
        /// <param name="findOpponent">상대 배치를 받는 서버 함수</param>
        public PvpMatcher(EnemyMatcher local, IReadOnlyList<WagonPartData> pieces, Action<string, int, int> upload, Action<int, int, Action<string>> findOpponent)
        {
            this.local = local;
            foreach (WagonPartData piece in pieces) pieceIds.Add(piece.Id);
            this.upload = upload;
            this.findOpponent = findOpponent;
        }

        /// <summary>내 배치를 올리고 상대를 찾아 알린다.</summary>
        /// <param name="mine">내 배치 (판 번호 포함)</param>
        /// <param name="trophies">내 트로피 수</param>
        /// <param name="found">찾은 배치를 받을 콜백, 로컬에도 없으면 null</param>
        public void Find(WagonSnapshot mine, int trophies, Action<WagonSnapshot> found)
        {
            upload(JsonUtility.ToJson(mine), mine.Round, trophies);
            findOpponent(mine.Round, trophies, json =>
            {
                WagonSnapshot enemy = Parse(json);
                if (enemy != null) found(enemy);
                else local.Find(mine.Round, found);
            });
        }

        /// <summary>받은 JSON을 배치로 바꾼다 (기물 절반 이상이 없는 id면 버린다).</summary>
        /// <param name="json">받은 배치 JSON</param>
        /// <returns>배치, 없거나 쓸 수 없으면 null</returns>
        private WagonSnapshot Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            WagonSnapshot enemy;
            try
            {
                enemy = JsonUtility.FromJson<WagonSnapshot>(json);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("[Pvp] 받은 배치를 읽지 못해 로컬 배치로 대신함");
                return null;
            }
            if (enemy == null) return null;
            int missing = 0;
            foreach (PartSnapshot part in enemy.Parts) if (!pieceIds.Contains(part.PieceId)) missing++;
            if (missing == 0 || missing * 2 < enemy.Parts.Count) return enemy;
            Debug.LogWarning($"[Pvp] 받은 배치의 기물 {enemy.Parts.Count}개 중 {missing}개가 없어 로컬 배치로 대신함");
            return null;
        }
    }
}
