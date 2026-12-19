using Pvp;

namespace SettingsSystem.UI
{
    // 닉네임 등록 결과를 창에 띄울 글로 바꾼다 (닉네임 창·계정 탭이 함께 쓴다)
    public static class NicknameMessages
    {
        /// <summary>등록 결과의 안내 글을 돌려준다.</summary>
        /// <param name="result">등록 결과</param>
        /// <returns>안내 글</returns>
        public static string Of(ENicknameResult result)
        {
            switch (result)
            {
                case ENicknameResult.Ok:
                    return $"저장했습니다: {PvpServer.Nickname}";
                case ENicknameResult.Invalid:
                    return $"닉네임은 {PvpServer.MIN_NICKNAME_LENGTH}~{PvpServer.MAX_NICKNAME_LENGTH}자로, #과 /는 쓸 수 없습니다";
                case ENicknameResult.Full:
                    return "이 이름은 번호가 다 찼습니다. 다른 닉네임을 써 주세요";
                default:
                    return "서버에 연결할 수 없습니다. 잠시 뒤 다시 시도해 주세요";
            }
        }
    }
}
