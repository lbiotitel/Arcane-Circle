using System;
using Items;
using UnityEngine;

namespace WagonSystem
{
    // 놓아 둔 채 정해진 판이 지나면 다른 기물로 변하는 효과
    [Serializable]
    public class TransformPassiveEffect : PassiveEffect
    {
        [SerializeField, Min(1)] private int rounds = 3;   // 변하기까지 놓아 둘 판 수
        [SerializeField] private WagonPartData result;        // 변할 기물, 비우면 그 등급에서 무작위
        [SerializeField] private EItemGrade randomGrade;   // result가 비었을 때 무작위로 고를 기물 등급

        public override bool IsRoundCounted => true;

        /// <summary>정해진 판을 넘겨 놓여 있었으면 변할 기물을 준다.</summary>
        /// <param name="part">패시브를 가진 기물</param>
        /// <param name="pick">그 등급의 무작위 기물을 뽑는 함수</param>
        /// <returns>변할 기물, 아직이면 null</returns>
        public override WagonPartData TransformInto(PlacedPart part, Func<EItemGrade, WagonPartData> pick)
        {
            if (part.Growth <= rounds) return null;
            return result != null ? result : pick(randomGrade);
        }

        /// <summary>언제 무엇으로 변하는지 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string target = result != null ? result.DisplayName : $"무작위 {UISystem.GradeStyle.GetName(randomGrade)} 기물";
            return $"놓아 둔 채 {rounds}판이 지나면 변한다: {target}";
        }

        /// <summary>지금까지 지난 판 수를 쓴다.</summary>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="power">수치 배율 (판 수라 쓰지 않는다)</param>
        /// <param name="amount">센 개수 (쓰지 않는다)</param>
        /// <returns>예: "2판 지남"</returns>
        public override string DescribeValue(PlacedPart giver, double power, double amount)
        {
            return $"{giver.Growth - 1}판 지남";
        }
    }
}
