using NUnit.Framework;
using UnityEngine;

namespace Pvp.Tests
{
    // PvpRun이 이어지는 서버 상태만 알아보고 옛 저장은 가려내는지 테스트
    public class PvpRunTests
    {
        private const string ME = "me";
        private PlayerState start;
        private PvpRun run;

        /// <summary>서버에 붙은 새 도전으로 시작한다.</summary>
        [SetUp]
        public void SetUp()
        {
            start = new PlayerState("d1", 3, 1, 0, 0);
            run = new PvpRun();
            run.StartRanked(ME, start);
        }

        // 쓰다가 꺼졌으면 들어갔든 안 들어갔든 이어할 수 있다
        [Test]
        public void Matches_WhileWriting_BeforeAndAfter()
        {
            PlayerState next = start.AddResult("d1", 1, true, false);
            Assert.IsTrue(run.BeginWrite(ME, start, next));

            PvpRun loaded = Reload(run);
            Assert.IsTrue(loaded.Matches(ME, start));
            Assert.IsTrue(loaded.Matches(ME, next));
        }

        // 쓰기가 들어간 뒤에는 앞 상태로 되돌아간 것을 받지 않는다
        [Test]
        public void EndWrite_OnlyNewStateMatches()
        {
            PlayerState next = start.Touch("d1");
            run.BeginWrite(ME, start, next);
            Assert.IsTrue(run.EndWrite(next));

            PvpRun loaded = Reload(run);
            Assert.IsFalse(loaded.Matches(ME, start));
            Assert.IsTrue(loaded.Matches(ME, next));
        }

        // 옛 파일로 되돌리면 그 뒤에 서버에 쓴 것이 있어 맞지 않고, 새 쓰기로도 따라잡지 못한다
        [Test]
        public void OldFile_AfterLaterWrite_NeverMatches()
        {
            PvpRun old = Reload(run);
            PlayerState server = start.Touch("d1");

            Assert.IsFalse(old.Matches(ME, server));
            Assert.IsFalse(old.BeginWrite(ME, server, server.Touch("d1")));
            Assert.IsFalse(old.EndWrite(server));
        }

        // 맡아 둔 배치는 저장했다 읽어도 남아 대결 중에 나갔다 와도 올릴 수 있다
        [Test]
        public void HoldCastle_SurvivesReload()
        {
            run.HoldCastle("{\"Name\":\"오리\"}", 4, 2);

            PvpRun loaded = Reload(run);
            Assert.AreEqual("{\"Name\":\"오리\"} 4 2", $"{loaded.CastleJson} {loaded.CastleRound} {loaded.CastleTrophies}");
        }

        // 다른 계정이거나 서버에 붙은 적 없는 도전은 맞지 않는다
        [Test]
        public void Matches_OtherAccountOrNeverStarted_False()
        {
            Assert.IsFalse(run.Matches("other", start));
            Assert.IsFalse(Reload(new PvpRun()).Matches(ME, new PlayerState("", 0, 0, 0, 0)));
        }

        /// <summary>파일에 썼다 읽은 것처럼 만든다.</summary>
        /// <param name="source">원본</param>
        /// <returns>다시 읽은 것</returns>
        private static PvpRun Reload(PvpRun source)
        {
            return JsonUtility.FromJson<PvpRun>(JsonUtility.ToJson(source));
        }
    }
}
