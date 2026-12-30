using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace Pvp.Tests
{
    // PvpWriter의 순서 지키기, 다시 보내기, 응답만 잃었을 때 두 번 세지 않기 테스트
    public class PvpWriterTests
    {
        private PlayerState server;               // 가짜 서버의 플레이어 문서
        private List<string> sent;                // 서버에 들어간 쓰기
        private int reads;
        private Queue<(bool isStored, bool isAnswered)> script;   // 다음 보내기들의 결과, 비면 모두 성공

        /// <summary>빈 서버로 시작한다.</summary>
        [SetUp]
        public void SetUp()
        {
            server = new PlayerState("d1", 0, 1, 0, 0);
            sent = new List<string>();
            reads = 0;
            script = new Queue<(bool, bool)>();
        }

        // 넣은 순서대로 보내고 앞 쓰기의 상태에 이어서 센다
        [Test]
        public void Enqueue_Several_SentInOrder()
        {
            PvpWriter writer = Create();
            Win(writer, "a");
            Win(writer, "b");

            CollectionAssert.AreEqual(new[] { "a", "b" }, sent);
            Assert.AreEqual(2, server.Wins);
            Assert.AreEqual(1, reads);
        }

        // 서버에 못 들어갔으면 다시 보내서 한 번만 센다
        [Test]
        public void Enqueue_CommitFails_Retries()
        {
            script.Enqueue((false, false));
            Assert.IsTrue(Win(Create(), "a"));

            CollectionAssert.AreEqual(new[] { "a" }, sent);
            Assert.AreEqual(1, server.Wins);
        }

        // 서버에는 들어갔는데 응답만 잃었으면 다시 보내지 않고 성공으로 친다
        [Test]
        public void Enqueue_AnswerLost_NotCountedTwice()
        {
            script.Enqueue((true, false));
            bool isNotified = false;
            Assert.IsTrue(Win(Create(), "a", () => isNotified = true));

            CollectionAssert.AreEqual(new[] { "a" }, sent);
            Assert.AreEqual(1, server.Wins);
            Assert.IsTrue(isNotified);
        }

        // 끝까지 실패하면 false고 다음 쓰기는 서버 상태에서 이어 보낸다
        [Test]
        public void Enqueue_AllFail_FalseAndNextContinues()
        {
            for (int i = 0; i < 3; i++)
            {
                script.Enqueue((false, false));
            }
            PvpWriter writer = Create();

            Assert.IsFalse(Win(writer, "a"));
            Assert.IsTrue(Win(writer, "b"));
            CollectionAssert.AreEqual(new[] { "b" }, sent);
            Assert.AreEqual(1, server.Wins);
        }

        // 쓸 것이 없으면 보내지 않고 성공, 재료를 계속 못 받으면 실패
        [Test]
        public void Enqueue_NullOrFailedBuild_NotSent()
        {
            PvpWriter writer = Create();
            Assert.IsTrue(Result(writer.Enqueue(state => UniTask.FromResult<PvpWrite>(null))));
            Assert.IsFalse(Result(writer.Enqueue(state => UniTask.FromResult(PvpWrite.Failed))));
            Assert.AreEqual(0, sent.Count);
        }

        // 계정이 바뀌어 상태를 잊으면 서버에서 다시 읽는다
        [Test]
        public void Forget_ReadsAgain()
        {
            PvpWriter writer = Create();
            Win(writer, "a");
            writer.Forget();
            Win(writer, "b");
            Assert.AreEqual(2, reads);
        }

        /// <summary>기다림 없이 두 번까지 다시 보내는 줄을 만든다.</summary>
        /// <returns>쓰기 줄</returns>
        private PvpWriter Create()
        {
            return new PvpWriter(() =>
            {
                reads++;
                return UniTask.FromResult(server);
            }, write =>
            {
                (bool isStored, bool isAnswered) = script.Count > 0 ? script.Dequeue() : (true, true);
                if (isStored)
                {
                    sent.AddRange(write.Writes);
                    server = write.Next;
                }
                return UniTask.FromResult(isAnswered);
            }, 0f, 0f, 0f);
        }

        /// <summary>이긴 대결 하나를 보낸다.</summary>
        /// <param name="writer">쓰기 줄</param>
        /// <param name="name">쓰기 이름</param>
        /// <param name="onSent">들어간 뒤 할 일</param>
        /// <returns>보냈는지</returns>
        private static bool Win(PvpWriter writer, string name, Action onSent = null)
        {
            return Result(writer.Enqueue(state => UniTask.FromResult(new PvpWrite(state.AddResult("d1", 1, true, false), name) { OnSent = onSent })));
        }

        /// <summary>바로 끝나는 작업의 결과를 꺼낸다.</summary>
        /// <param name="task">작업</param>
        /// <returns>결과</returns>
        private static bool Result(UniTask<bool> task)
        {
            return task.GetAwaiter().GetResult();
        }
    }
}
