using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pvp
{
    // 서버에서 받은 대결 기록 한 줄 (통계 창이 PC에 모아 두고 집계한다)
    [Serializable]
    public class DuelRow
    {
        [SerializeField] private string id;
        [SerializeField] private string playerId;
        [SerializeField] private string opponentId;
        [SerializeField] private string version;
        [SerializeField] private int round;
        [SerializeField] private int trophies;
        [SerializeField] private int hearts;
        [SerializeField] private string faction;
        [SerializeField] private string enemyFaction;
        [SerializeField] private List<string> pieces;
        [SerializeField] private List<string> enemyPieces;
        [SerializeField] private List<double> damage;   // pieces와 같은 순서, 우리 기물이 준 피해
        [SerializeField] private bool won;
        [SerializeField] private float seconds;
        [SerializeField] private string time;   // 서버 시각 (RFC 3339, UTC)

        public string Id => id;
        public string PlayerId => playerId;
        public string OpponentId => opponentId;
        public string Version => version;
        public int Round => round;
        public int Trophies => trophies;
        public int Hearts => hearts;
        public string Faction => faction;
        public string EnemyFaction => enemyFaction;
        public IReadOnlyList<string> Pieces => pieces;
        public IReadOnlyList<string> EnemyPieces => enemyPieces;
        public IReadOnlyList<double> Damage => damage;
        public bool Won => won;
        public float Seconds => seconds;
        public string Time => time;

        /// <summary>대결 기록 한 줄을 만든다.</summary>
        /// <param name="id">문서 이름</param>
        /// <param name="playerId">기록한 플레이어</param>
        /// <param name="opponentId">상대 플레이어, 미리 만든 배치면 빈 문자열</param>
        /// <param name="version">게임 버전</param>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">대결 전 트로피</param>
        /// <param name="hearts">대결 전 하트</param>
        /// <param name="faction">우리 종족</param>
        /// <param name="enemyFaction">상대 종족</param>
        /// <param name="pieces">우리 기물 id</param>
        /// <param name="enemyPieces">상대 기물 id</param>
        /// <param name="damage">우리 기물별 준 피해</param>
        /// <param name="won">이겼는지</param>
        /// <param name="seconds">대결 시간 (초)</param>
        /// <param name="time">서버 시각</param>
        public DuelRow(string id, string playerId, string opponentId, string version, int round, int trophies, int hearts, string faction, string enemyFaction,
            List<string> pieces, List<string> enemyPieces, List<double> damage, bool won, float seconds, string time)
        {
            this.id = id;
            this.playerId = playerId;
            this.opponentId = opponentId;
            this.version = version;
            this.round = round;
            this.trophies = trophies;
            this.hearts = hearts;
            this.faction = faction;
            this.enemyFaction = enemyFaction;
            this.pieces = pieces;
            this.enemyPieces = enemyPieces;
            this.damage = damage;
            this.won = won;
            this.seconds = seconds;
            this.time = time;
        }
    }
}
