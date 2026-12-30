namespace Pvp
{
    // 저장한 도전을 서버와 맞춰 본 결과
    public enum EResumeResult
    {
        Ok,
        Unreachable,   // 서버에 붙지 못함
        Mismatch       // 서버 기록과 다름
    }
}
