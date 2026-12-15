using System;
using Items;
using UnityEngine;

namespace RunSystem
{
    // 어느 판부터 쓰는 상점 등급 확률 (합이 1이 아니어도 비율로 쓴다)
    [Serializable]
    public class GradeOdds
    {
        [SerializeField, Min(1)] private int fromRound = 1;   // 이 판부터 적용
        [SerializeField, Min(0f)] private float normal;
        [SerializeField, Min(0f)] private float rare;
        [SerializeField, Min(0f)] private float unique;
        [SerializeField, Min(0f)] private float legend;

        public int FromRound => fromRound;

        /// <summary>값을 채워 만든다.</summary>
        /// <param name="fromRound">적용을 시작할 판</param>
        /// <param name="normal">노말 비율</param>
        /// <param name="rare">레어 비율</param>
        /// <param name="unique">유니크 비율</param>
        /// <param name="legend">레전드 비율</param>
        public GradeOdds(int fromRound, float normal, float rare, float unique, float legend)
        {
            this.fromRound = fromRound;
            this.normal = normal;
            this.rare = rare;
            this.unique = unique;
            this.legend = legend;
        }

        /// <summary>그 등급이 나올 비율을 준다.</summary>
        /// <param name="grade">카드 등급</param>
        /// <returns>비율, 상점에 없는 등급이면 0</returns>
        public float ChanceOf(EItemGrade grade)
        {
            return grade switch
            {
                EItemGrade.Normal => normal,
                EItemGrade.Rare => rare,
                EItemGrade.Unique => unique,
                EItemGrade.Legend => legend,
                _ => 0f,
            };
        }
    }
}
