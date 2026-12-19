namespace Pvp
{
    // 닉네임 등록 결과
    public enum ENicknameResult
    {
        Ok,        // 등록됨
        Invalid,   // 2~12자가 아니거나 쓸 수 없는 글자
        Full,      // 같은 이름의 번호(1~9999)가 다 참
        Failed     // 서버 연결 실패
    }
}
