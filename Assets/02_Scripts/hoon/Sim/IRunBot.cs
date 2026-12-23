using RunSystem;

namespace Sim
{
    // 시뮬레이션 봇: 준비 화면 한 번 동안 사고 팔고 놓는다
    public interface IRunBot
    {
        /// <summary>준비 화면에서 할 일을 다 하고, 한 일을 기록에 남긴다.</summary>
        /// <param name="context">지금 판 묶음</param>
        /// <param name="log">이번 준비 기록</param>
        void PlayPrep(RunContext context, PrepLog log);
    }
}
