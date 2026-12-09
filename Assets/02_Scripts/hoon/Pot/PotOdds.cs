using System;
using System.Collections.Generic;
using Items;

namespace Pot
{
    // 항아리 합성 확률 계산, 결과 등급마다 실패 누적 게이지를 두고 결과를 뽑는다
    public class PotOdds
    {
        private readonly IReadOnlyList<float> baseSuccess;   // 높은 쪽 등급별 기본 성공률, 길이 = 넣을 수 있는 등급 수
        private readonly float gapDecay;
        private readonly float keepShare;
        private readonly float gaugeStep;
        private readonly int gaugeMax;
        private readonly int[] gauges;   // 성공하면 나올 등급별 게이지 칸 수

        /// <summary>등급별 기본 성공률과 감쇠·유지 비율·게이지 설정을 받는다.</summary>
        /// <param name="baseSuccess">높은 쪽 등급별 기본 성공률 (노말부터)</param>
        /// <param name="gapDecay">등급 차이 한 칸마다 곱하는 값</param>
        /// <param name="keepShare">성공 못 한 나머지 중 유지 비율</param>
        /// <param name="gaugeStep">게이지 한 칸당 성공률 보너스</param>
        /// <param name="gaugeMax">게이지 최대 칸 수</param>
        public PotOdds(IReadOnlyList<float> baseSuccess, float gapDecay, float keepShare, float gaugeStep, int gaugeMax)
        {
            this.baseSuccess = baseSuccess;
            this.gapDecay = gapDecay;
            this.keepShare = keepShare;
            this.gaugeStep = gaugeStep;
            this.gaugeMax = gaugeMax;
            gauges = new int[baseSuccess.Count + 1];
        }

        /// <summary>항아리에 넣을 수 있는 등급인지 알려 준다.</summary>
        /// <param name="grade">넣을 마법서 등급</param>
        /// <returns>기본 성공률이 정해진 등급이면 true</returns>
        public bool CanInsert(EItemGrade grade)
        {
            return (int)grade >= 0 && (int)grade < baseSuccess.Count;
        }

        /// <summary>성공하면 나올 등급을 구한다.</summary>
        /// <param name="a">넣은 첫 등급</param>
        /// <param name="b">넣은 둘째 등급</param>
        /// <returns>높은 쪽보다 한 등급 위</returns>
        public EItemGrade GetSuccessGrade(EItemGrade a, EItemGrade b)
        {
            return (EItemGrade)(Math.Max((int)a, (int)b) + 1);
        }

        /// <summary>결과 등급의 게이지 칸 수를 알려 준다.</summary>
        /// <param name="successGrade">성공하면 나올 등급</param>
        /// <returns>게이지 칸 수</returns>
        public int GetGauge(EItemGrade successGrade)
        {
            return gauges[(int)successGrade];
        }

        /// <summary>두 등급 조합의 성공·유지·실패 확률을 게이지까지 반영해 구한다.</summary>
        /// <param name="a">넣은 첫 등급</param>
        /// <param name="b">넣은 둘째 등급</param>
        /// <returns>세 확률</returns>
        public PotChance GetChance(EItemGrade a, EItemGrade b)
        {
            Validate(a, b);
            int high = Math.Max((int)a, (int)b);
            double decay = Math.Pow(gapDecay, Math.Abs((int)a - (int)b));
            double bonus = gauges[high + 1] * gaugeStep;
            double success = Math.Min(1d, (baseSuccess[high] + bonus) * decay);
            double rest = 1d - success;
            return new PotChance(success, rest * keepShare, rest * (1d - keepShare));
        }

        /// <summary>결과를 뽑고 그 결과 등급의 게이지를 갱신한다.</summary>
        /// <param name="a">넣은 첫 등급</param>
        /// <param name="b">넣은 둘째 등급</param>
        /// <param name="random">결과 뽑기에 쓸 난수</param>
        /// <returns>결과와 나올 등급</returns>
        public PotOutcome Mix(EItemGrade a, EItemGrade b, Random random)
        {
            PotChance chance = GetChance(a, b);
            EItemGrade successGrade = GetSuccessGrade(a, b);
            int gauge = (int)successGrade;
            double roll = random.NextDouble();
            if (roll < chance.Success)
            {
                gauges[gauge] = 0;
                return new PotOutcome(EPotResult.Success, successGrade);
            }
            gauges[gauge] = Math.Min(gauges[gauge] + 1, gaugeMax);
            if (roll < chance.Success + chance.Keep)
            {
                EItemGrade kept = random.NextDouble() < 0.5d ? a : b;
                return new PotOutcome(EPotResult.Keep, kept);
            }
            return new PotOutcome(EPotResult.Fail, successGrade);
        }

        /// <summary>넣을 수 없는 등급이 있으면 예외를 던진다.</summary>
        /// <param name="a">넣은 첫 등급</param>
        /// <param name="b">넣은 둘째 등급</param>
        private void Validate(EItemGrade a, EItemGrade b)
        {
            if (!CanInsert(a) || !CanInsert(b))
            {
                throw new ArgumentException($"[PotOdds] {a}, {b} cannot be mixed.");
            }
        }
    }
}
