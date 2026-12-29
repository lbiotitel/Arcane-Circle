using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sim
{
    // 시뮬 런 하나의 결과와 마지막 배치 (배치는 CastleSnapshot JSON을 그대로 둔다)
    [Serializable]
    public class RunRow
    {
        [SerializeField] private string playerId;   // 봇 이름, 대결 기록(DuelRow.PlayerId)과 잇는 열쇠
        [SerializeField] private string version;
        [SerializeField] private string style;
        [SerializeField] private string faction;
        [SerializeField] private int rounds;
        [SerializeField] private int trophies;
        [SerializeField] private int hearts;
        [SerializeField] private bool cleared;
        [SerializeField] private Vector2Int gridSize;
        [SerializeField] private List<Vector2Int> chassis;   // 차체 칸 (판자 없이도 놓을 수 있는 바닥)
        [SerializeField] private string layout;
        [SerializeField] private string time;

        public string PlayerId => playerId;
        public string Version => version;
        public string Style => style;
        public string Faction => faction;
        public int Rounds => rounds;
        public int Trophies => trophies;
        public int Hearts => hearts;
        public bool Cleared => cleared;
        public Vector2Int GridSize => gridSize;
        public IReadOnlyList<Vector2Int> Chassis => chassis;
        public string Layout => layout;
        public string Time => time;

        /// <summary>런 결과와 마지막 배치를 담는다.</summary>
        /// <param name="playerId">봇 이름</param>
        /// <param name="version">게임 버전</param>
        /// <param name="style">봇 성향</param>
        /// <param name="faction">종족</param>
        /// <param name="rounds">마지막 판 번호</param>
        /// <param name="trophies">트로피 수</param>
        /// <param name="hearts">남은 하트</param>
        /// <param name="cleared">트로피를 다 모아 끝났는지</param>
        /// <param name="gridSize">마차 격자 크기</param>
        /// <param name="chassis">차체 칸</param>
        /// <param name="layout">CastleSnapshot JSON</param>
        /// <param name="time">끝난 시각 (UTC)</param>
        public RunRow(string playerId, string version, string style, string faction, int rounds, int trophies, int hearts, bool cleared,
            Vector2Int gridSize, List<Vector2Int> chassis, string layout, string time)
        {
            this.playerId = playerId;
            this.version = version;
            this.style = style;
            this.faction = faction;
            this.rounds = rounds;
            this.trophies = trophies;
            this.hearts = hearts;
            this.cleared = cleared;
            this.gridSize = gridSize;
            this.chassis = chassis;
            this.layout = layout;
            this.time = time;
        }
    }
}
