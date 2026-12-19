using System.Collections.Generic;

namespace Pvp
{
    // 닉네임 뒤 #번호: 같은 이름 안에서 비어 있는 가장 작은 번호를 주고, "이름#번호"를 만들고 읽는다
    public static class NicknameTag
    {
        public const int MAX_TAG = 9999;
        private const char SEPARATOR = '#';

        /// <summary>쓰고 있는 번호를 피해 1부터 가장 작은 빈 번호를 찾는다.</summary>
        /// <param name="used">같은 이름이 쓰고 있는 번호들</param>
        /// <returns>빈 번호, 다 찼으면 0</returns>
        public static int FirstFree(IEnumerable<int> used)
        {
            HashSet<int> taken = new HashSet<int>(used);
            for (int tag = 1; tag <= MAX_TAG; tag++)
            {
                if (!taken.Contains(tag))
                {
                    return tag;
                }
            }
            return 0;
        }

        /// <summary>대소문자·앞뒤 공백만 다른 이름을 같게 보도록 등록 키를 만든다.</summary>
        /// <param name="name">닉네임</param>
        /// <returns>소문자 키</returns>
        public static string BaseKey(string name)
        {
            return name.Trim().ToLowerInvariant();
        }

        /// <summary>"이름#번호"를 만든다.</summary>
        /// <param name="name">이름 (키 또는 표시 이름)</param>
        /// <param name="tag">번호</param>
        /// <returns>이름#번호</returns>
        public static string Join(string name, int tag)
        {
            return $"{name}{SEPARATOR}{tag}";
        }

        /// <summary>"이름#번호"를 이름과 번호로 나눈다.</summary>
        /// <param name="nickname">이름#번호</param>
        /// <param name="name">이름</param>
        /// <param name="tag">번호</param>
        /// <returns>형식이 맞는지 (번호는 1~9999)</returns>
        public static bool TrySplit(string nickname, out string name, out int tag)
        {
            name = null;
            tag = 0;
            int index = nickname == null ? -1 : nickname.LastIndexOf(SEPARATOR);
            if (index <= 0 || !int.TryParse(nickname.Substring(index + 1), out tag) || tag < 1 || tag > MAX_TAG)
            {
                tag = 0;
                return false;
            }
            name = nickname.Substring(0, index);
            return true;
        }
    }
}
