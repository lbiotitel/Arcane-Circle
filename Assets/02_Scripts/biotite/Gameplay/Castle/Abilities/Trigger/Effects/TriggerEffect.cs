using System;
using UnityEngine;

namespace CastleSystem
{
    // 시작 효과가 대상에게 날아가는 모습의 종류
    public enum EBlessing
    {
        Power,    // 우리 기물이나 병사를 강하게 함
        Shield,   // 우리 병사 모두에게 보호막
        Cost,     // 우리 병사 모두가 치르는 대가
        Curse,    // 적 앞줄에 거는 상태이상
    }

    // 대결 시작 능력을 내는 차례: 앞의 것이 뒤의 것의 수치를 바꾼다
    public enum EStartStep
    {
        Power,   // 수치 배율과 되풀이 횟수
        Boost,   // 스탯·공격 보너스·조준
        Act,     // 보호막·대가·소환처럼 바로 하는 일
    }

    // 트리거 능력이 발동했을 때 하는 일의 부모
    [Serializable]
    public abstract class TriggerEffect
    {
        [SerializeField] private CountMultiplier per;   // 효과 배율에 곱할 개수
        public string CountText => per.Describe();                        // 무엇마다인지 쓴 문구
        public virtual bool IsRoundCounted => per.Source == EAmountSource.Rounds;   // 놓은 뒤 지난 판을 세는지
        protected bool IsBlastCopied => per.Source == EAmountSource.EventPower;       // 앞서 터진 폭발의 피해를 따르는지

        public virtual bool IsTargetShown => false;       // 문구 앞에 누가 받는지 쓰는지 (대상 기물이나 병사에게 주는 효과)
        public virtual bool IsArmyShared => false;        // 병사를 고르지 않으면 우리 병사들이 나눠 받는지
        public virtual bool IsOpponentTargeted => false;   // 사건에서 맞거나 때린 상대에게 주는지
        public virtual EBlessing Blessing => EBlessing.Power;   // 대결을 시작할 때 보일 모습
        public virtual EStartStep StartStep => EStartStep.Act;   // 대결을 시작할 때 내는 차례

        /// <summary>그 이웃이 수치를 키우는 데 세어지는지 확인한다.</summary>
        /// <param name="board">두 기물이 놓인 바닥판</param>
        /// <param name="owner">능력을 가진 기물</param>
        /// <param name="other">볼 이웃</param>
        /// <returns>세어지는지</returns>
        public bool CountsNeighbor(CastleBoard board, PlacedPart owner, PlacedPart other)
        {
            return per.CountsNeighbor(board, owner, other);
        }

        /// <summary>개수를 세어 배율에 곱하고 효과를 적용한다 (0개면 하지 않는다).</summary>
        /// <param name="context">발동 정보</param>
        public void Run(TriggerContext context)
        {
            double count = per.Count(context);
            if (count > 0d) Apply(context.Times(count));
        }

        /// <summary>개수마다인지까지 붙여 효과를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public string Line(double scale)
        {
            return CountText + Describe(scale);
        }

        /// <summary>능력 한 줄에 쓸 짧은 문구를 만든다 (따로 줄이지 않으면 전체 문구를 쓴다).</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>예: "적 앞줄에 화상 부여"</returns>
        public virtual string Short(double scale)
        {
            return Describe(scale);
        }

        /// <summary>판마다 쌓이거나 개수를 세는 효과면 놓인 기물이 지금 주는 값을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <param name="owner">능력을 가진 놓인 기물</param>
        /// <param name="board">기물이 놓인 바닥판</param>
        /// <returns>예: "+9%", "켜짐", 문구의 값과 늘 같거나 대결 중에만 셀 수 있으면 빈 글</returns>
        public string DescribeNow(double scale, PlacedPart owner, CastleBoard board)
        {
            if (per.IsDuelOnly || !(per.IsCounted || IsRoundCounted)) return string.Empty;
            double count = per.Count(board, owner);
            if (per.IsSwitch) return count > 0d ? "켜짐" : "꺼짐";
            return DescribeValue(scale, count, owner);
        }

        /// <summary>센 개수를 곱한 지금 값을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <param name="count">센 개수</param>
        /// <param name="owner">능력을 가진 놓인 기물</param>
        /// <returns>예: "보호막 160"</returns>
        protected virtual string DescribeValue(double scale, double count, PlacedPart owner)
        {
            return Describe(scale * count);
        }

        /// <summary>효과를 적용한다.</summary>
        /// <param name="context">발동 정보</param>
        public abstract void Apply(TriggerContext context);

        /// <summary>기물에 쓸 효과 문구를 만든다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>예: "공격력 +5%"</returns>
        public abstract string Describe(double scale);
    }
}
