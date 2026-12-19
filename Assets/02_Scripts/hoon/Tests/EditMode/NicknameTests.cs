using NUnit.Framework;

namespace Pvp.Tests
{
    // PvpServer의 닉네임 규칙(앞뒤 공백 빼고 2~12자, #·/ 없음) 테스트
    public class NicknameTests
    {
        // 2~12자는 쓸 수 있다
        [TestCase("가나")]
        [TestCase("마차왕")]
        [TestCase("abcdefghijkl")]
        [TestCase("  성채  ")]
        public void IsValidNickname_InRange_True(string name)
        {
            Assert.IsTrue(PvpServer.IsValidNickname(name));
        }

        // 비었거나 1자 이하, 13자 이상, #이나 /가 있으면 못 쓴다
        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase(" 가 ")]
        [TestCase("abcdefghijklm")]
        [TestCase("마차#1")]
        [TestCase("마/차")]
        public void IsValidNickname_OutOfRange_False(string name)
        {
            Assert.IsFalse(PvpServer.IsValidNickname(name));
        }
    }
}
