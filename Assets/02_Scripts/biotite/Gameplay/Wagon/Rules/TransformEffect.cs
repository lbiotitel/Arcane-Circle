using System;
using Items;
using UnityEngine;

namespace WagonSystem
{
    // 놓아 둔 채 정해진 판이 지나면 다른 기물로 변하는 효과
    [Serializable]
    public class TransformEffect : PieceEffect
    {
        [SerializeField, Min(1)] private int rounds = 3;   // 변하기까지 놓아 둘 판 수
        [SerializeField] private WagonPartData result;        // 변할 기물, 비우면 그 등급에서 무작위
        [SerializeField] private EItemGrade randomGrade;   // result가 비었을 때 무작위로 고를 기물 등급

        public int Rounds => rounds;
        public override bool CountsRounds => true;
        public WagonPartData Result => result;
        public EItemGrade RandomGrade => randomGrade;

        /// <summary>언제 무엇으로 변하는지 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string target = result != null ? result.DisplayName : $"무작위 {UISystem.GradeStyle.GetName(randomGrade)} 기물";
            return $"놓아 둔 채 {rounds}판이 지나면 변한다: {target}";
        }
    }
}
