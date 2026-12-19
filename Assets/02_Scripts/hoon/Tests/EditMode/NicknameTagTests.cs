using NUnit.Framework;

namespace Pvp.Tests
{
    // 닉네임 #번호: 빈 가장 작은 번호, 등록 키, 이름#번호 만들기·나누기 테스트
    public class NicknameTagTests
    {
        // 쓰는 번호가 없으면 1번
        [Test]
        public void FirstFree_NoneUsed_One()
        {
            Assert.AreEqual(1, NicknameTag.FirstFree(new int[0]));
        }

        // 1부터 이어져 있으면 그다음
        [Test]
        public void FirstFree_Contiguous_Next()
        {
            Assert.AreEqual(4, NicknameTag.FirstFree(new[] { 3, 1, 2 }));
        }

        // 빈 번호가 있으면 가장 작은 빈 번호
        [Test]
        public void FirstFree_Gap_FillsSmallest()
        {
            Assert.AreEqual(2, NicknameTag.FirstFree(new[] { 1, 3, 4 }));
        }

        // 9999까지 다 차면 0
        [Test]
        public void FirstFree_Full_Zero()
        {
            int[] all = new int[NicknameTag.MAX_TAG];
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = i + 1;
            }
            Assert.AreEqual(0, NicknameTag.FirstFree(all));
        }

        // 대소문자·앞뒤 공백만 다르면 같은 키
        [Test]
        public void BaseKey_IgnoresCaseAndSpaces()
        {
            Assert.AreEqual(NicknameTag.BaseKey("abc"), NicknameTag.BaseKey("  ABC "));
        }

        // 만든 이름#번호를 다시 나누면 같은 값
        [Test]
        public void JoinThenSplit_RoundTrip()
        {
            Assert.IsTrue(NicknameTag.TrySplit(NicknameTag.Join("홍길동", 12), out string name, out int tag));
            Assert.AreEqual("홍길동", name);
            Assert.AreEqual(12, tag);
        }

        // 번호가 없거나 범위 밖이면 나누지 못한다
        [TestCase(null)]
        [TestCase("")]
        [TestCase("홍길동")]
        [TestCase("#3")]
        [TestCase("홍길동#")]
        [TestCase("홍길동#0")]
        [TestCase("홍길동#10000")]
        [TestCase("홍길동#a")]
        public void TrySplit_Malformed_False(string nickname)
        {
            Assert.IsFalse(NicknameTag.TrySplit(nickname, out _, out _));
        }
    }
}
