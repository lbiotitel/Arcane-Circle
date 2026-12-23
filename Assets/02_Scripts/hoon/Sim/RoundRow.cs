using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sim
{
    // 시뮬 런의 판 하나 기록: 준비에서 쓴 골드·산 것·판 것·칸, 배치 점수, 대결 결과
    [Serializable]
    public class RoundRow
    {
        [SerializeField] private string playerId;
        [SerializeField] private string style;
        [SerializeField] private string faction;
        [SerializeField] private int round;
        [SerializeField] private double goldStart;
        [SerializeField] private double goldSpent;
        [SerializeField] private double soldGold;
        [SerializeField] private double goldLeft;
        [SerializeField] private int rerolls;
        [SerializeField] private List<string> bought;
        [SerializeField] private List<string> sold;
        [SerializeField] private int fusions;
        [SerializeField] private int cellsUsed;
        [SerializeField] private int cellsFree;
        [SerializeField] private double boardScore;
        [SerializeField] private bool won;
        [SerializeField] private int trophies;
        [SerializeField] private int hearts;

        public string PlayerId => playerId;
        public string Style => style;
        public string Faction => faction;
        public int Round => round;
        public double GoldStart => goldStart;
        public double GoldSpent => goldSpent;
        public double SoldGold => soldGold;
        public double GoldLeft => goldLeft;
        public int Rerolls => rerolls;
        public List<string> Bought => bought;
        public List<string> Sold => sold;
        public int Fusions => fusions;           // 대결 뒤 생긴 합체·변신 기물 수
        public int CellsUsed => cellsUsed;       // 기물이 놓인 바닥 칸
        public int CellsFree => cellsFree;       // 비어 있는 바닥 칸
        public double BoardScore => boardScore;  // 모든 봇에 같은 점수표로 매긴 배치 점수
        public bool Won => won;
        public int Trophies => trophies;         // 결과를 반영한 뒤
        public int Hearts => hearts;

        /// <summary>준비를 마친 때의 값으로 만든다 (대결 결과는 Finish로 채운다).</summary>
        /// <param name="playerId">봇 아이디</param>
        /// <param name="style">봇 성향</param>
        /// <param name="faction">종족</param>
        /// <param name="round">판</param>
        /// <param name="log">준비 기록</param>
        /// <param name="goldLeft">남긴 골드</param>
        /// <param name="cellsUsed">기물이 놓인 바닥 칸</param>
        /// <param name="cellsFree">빈 바닥 칸</param>
        /// <param name="boardScore">배치 점수</param>
        public RoundRow(string playerId, string style, string faction, int round, PrepLog log, double goldLeft, int cellsUsed, int cellsFree, double boardScore)
        {
            this.playerId = playerId;
            this.style = style;
            this.faction = faction;
            this.round = round;
            goldStart = log.GoldStart;
            goldSpent = log.GoldSpent;
            soldGold = log.SoldGold;
            rerolls = log.Rerolls;
            bought = new List<string>(log.Bought);
            sold = new List<string>(log.Sold);
            this.goldLeft = goldLeft;
            this.cellsUsed = cellsUsed;
            this.cellsFree = cellsFree;
            this.boardScore = boardScore;
        }

        /// <summary>대결 결과와 대결 뒤 합체 수를 채운다.</summary>
        /// <param name="fusions">합체·변신으로 생긴 기물 수</param>
        /// <param name="won">이겼는지</param>
        /// <param name="trophies">결과 반영 뒤 트로피</param>
        /// <param name="hearts">결과 반영 뒤 하트</param>
        public void Finish(int fusions, bool won, int trophies, int hearts)
        {
            this.fusions = fusions;
            this.won = won;
            this.trophies = trophies;
            this.hearts = hearts;
        }
    }
}
