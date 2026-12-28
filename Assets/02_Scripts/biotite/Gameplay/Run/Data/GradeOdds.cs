using System;
using Items;
using UnityEngine;

namespace RunSystem
{
    // 어느 판부터 쓰는 상점 등급·할인 확률 (등급은 합이 1이 아니어도 비율로 쓴다)
    [Serializable]
    public class GradeOdds
    {
        [SerializeField, Min(1)] private int fromRound = 1;   // 이 판부터 적용
        [SerializeField, Min(0f)] private float normal;
        [SerializeField, Min(0f)] private float rare;
        [SerializeField, Min(0f)] private float unique;
        [SerializeField, Min(0f)] private float legend;
        [SerializeField, Min(0f)] private float mythic;

        [SerializeField, Range(0f, 1f)] private float discount;   // 진열 기물 하나가 할인될 확률

        public int FromRound => fromRound;
        public float Discount => discount;

        /// <summary>값을 채워 만든다.</summary>
        /// <param name="fromRound">적용을 시작할 판</param>
        /// <param name="normal">노말 비율</param>
        /// <param name="rare">레어 비율</param>
        /// <param name="unique">유니크 비율</param>
        /// <param name="legend">레전드 비율</param>
        /// <param name="mythic">신화 비율</param>
        /// <param name="discount">할인 확률 (0~1)</param>
        public GradeOdds(int fromRound, float normal, float rare, float unique, float legend, float mythic = 0f, float discount = 0f)
        {
            this.fromRound = fromRound;
            this.normal = normal;
            this.rare = rare;
            this.unique = unique;
            this.legend = legend;
            this.mythic = mythic;
            this.discount = discount;
        }

        /// <summary>그 등급이 나올 비율을 준다.</summary>
        /// <param name="grade">기물 등급</param>
        /// <returns>비율, 상점에 없는 등급이면 0</returns>
        public float ChanceOf(EItemGrade grade)
        {
            return grade switch
            {
                EItemGrade.Normal => normal,
                EItemGrade.Rare => rare,
                EItemGrade.Unique => unique,
                EItemGrade.Legend => legend,
                EItemGrade.Mythic => mythic,
                _ => 0f,
            };
        }
    }
}
