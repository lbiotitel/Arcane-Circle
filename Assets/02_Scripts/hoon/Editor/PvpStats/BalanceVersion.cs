using System;
using UnityEngine;

namespace PvpStats
{
    // 밸런스 지문 하나에 붙인 번호·이름·처음 돌린 날
    [Serializable]
    public class BalanceVersion
    {
        [SerializeField] private string hash;
        [SerializeField] private int number;
        [SerializeField] private string name = "";
        [SerializeField] private string since;   // 처음 묶음을 돌린 시각

        public string Hash => hash;
        public int Number => number;
        public string Name { get => name; set => name = value ?? ""; }
        public string Since => since;

        /// <summary>새 버전을 만든다.</summary>
        /// <param name="hash">밸런스 지문</param>
        /// <param name="number">버전 번호</param>
        /// <param name="since">처음 돌린 시각</param>
        public BalanceVersion(string hash, int number, string since)
        {
            this.hash = hash;
            this.number = number;
            this.since = since;
        }
    }
}
