using Items;

namespace Pot
{
    // 합성 한 번의 결과와 나올 마법서 등급 (실패면 등급은 쓰지 않는다)
    public readonly struct PotOutcome
    {
        public EPotResult Result { get; }
        public EItemGrade Grade { get; }

        /// <summary>결과와 등급을 묶는다.</summary>
        /// <param name="result">결과 종류</param>
        /// <param name="grade">나올 마법서 등급</param>
        public PotOutcome(EPotResult result, EItemGrade grade)
        {
            Result = result;
            Grade = grade;
        }
    }
}
