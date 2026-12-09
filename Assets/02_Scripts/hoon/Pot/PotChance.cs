namespace Pot
{
    // 한 조합의 성공·유지·실패 확률 (합 1)
    public readonly struct PotChance
    {
        public double Success { get; }
        public double Keep { get; }
        public double Fail { get; }

        /// <summary>세 확률을 묶는다.</summary>
        /// <param name="success">성공 확률</param>
        /// <param name="keep">유지 확률</param>
        /// <param name="fail">실패 확률</param>
        public PotChance(double success, double keep, double fail)
        {
            Success = success;
            Keep = keep;
            Fail = fail;
        }
    }
}
