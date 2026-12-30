using System.Collections.Generic;
using System.Linq;
using CastleSystem;
using Currencies;
using NUnit.Framework;
using StateMachineSystem;
using UnityEditor;

namespace RunSystem.Tests
{
    // 실시간 모드 방의 대진·하트·순위와 상태 바꿔 끼우기
    public class LobbyTests
    {
        private const int MEMBER_COUNT = 6;
        private const int SEED = 7;
        private const int MARKET_ROUND = 3;
        private const int ROUND_LIMIT = 40;   // 끝나지 않으면 실패로 볼 판 수
        private const string MAP_PATH = "Assets/05_ScriptableObjects/Run/RunMap_Default.asset";

        // 계속 지면 하트를 모두 잃고 탈락해 순위가 정해진다
        [Test]
        public void Finish_PlayerAlwaysLoses_IsRankedOut()
        {
            Lobby lobby = CreateLobby(MEMBER_COUNT);
            int rounds = PlayUntilOver(lobby, EDuelOutcome.Lose);
            Assert.AreEqual(RunRecord.MAX_HEARTS, rounds);
            Assert.AreEqual(lobby.AliveCount + 1, lobby.Player.Rank);
        }

        // 계속 이기면 마지막까지 남아 1위가 된다
        [TestCase(2)]
        [TestCase(6)]
        public void Finish_PlayerAlwaysWins_IsFirst(int memberCount)
        {
            Lobby lobby = CreateLobby(memberCount);
            PlayUntilOver(lobby, EDuelOutcome.Win);
            Assert.AreEqual(1, lobby.Player.Rank);
            Assert.AreEqual(1, lobby.AliveCount);
            Assert.IsTrue(lobby.Members.All(member => member.Rank > 0));
        }

        // 같은 판에 다시 찾으면 봇이 또 준비하지 않는다
        [Test]
        public void FindOpponent_SameRound_KeepsMatch()
        {
            Lobby lobby = CreateLobby(MEMBER_COUNT);
            lobby.Player.Context.Record.NextRound();
            string first = lobby.FindOpponent().Name;
            Assert.AreEqual(first, lobby.FindOpponent().Name);
            Assert.IsTrue(lobby.Members.All(member => member.Context.Record.Round == 1));
        }

        // 시장은 하트가 적은 사람부터 고르고, 고른 기물은 창고로 가며 같은 칸은 다시 못 고른다
        [Test]
        public void Market_LowestHeartsFirst_EachTakesOne()
        {
            Lobby lobby = CreateLobby(MEMBER_COUNT);
            lobby.Player.Context.Record.Lose();
            Market market = lobby.OpenMarket();
            Assert.AreEqual(MEMBER_COUNT + 1, market.Offers.Distinct().Count());
            Assert.AreSame(lobby.Player, market.Current);
            Assert.IsTrue(market.TryPick(0));
            Assert.AreSame(market.Offers[0], lobby.Player.Context.Layout.Storage.Last().Data);
            Assert.IsFalse(market.TryPick(0));
            while (market.Current != null) market.PickBest();
            Assert.AreEqual(1, Enumerable.Range(0, market.Offers.Count).Count(index => market.TakerOf(index) == null));
        }

        // 칙령 후보는 셋이고 하나는 자기 종족 것이며, 봇도 하나씩 고르고 고른 능력이 대결에 걸린다
        [Test]
        public void OpenEdicts_GivesOwnFactionAndBotsPick()
        {
            Lobby lobby = CreateLobby(MEMBER_COUNT);
            lobby.Player.Context.Faction = EFaction.Orc;
            IReadOnlyList<EdictData> choices = lobby.OpenEdicts();
            Assert.AreEqual(3, choices.Distinct().Count());
            Assert.AreEqual(1, choices.Count(edict => edict.Faction == EFaction.Orc));
            Assert.IsTrue(lobby.Members.Where(member => member != lobby.Player).All(member => member.Edicts.Count == 1));
            lobby.TakeEdict(lobby.Player, choices[0]);
            CollectionAssert.AreEqual(choices[0].Abilities, lobby.Player.Traits);
            Assert.IsFalse(lobby.OpenEdicts().Contains(choices[0]));
        }

        // 물려받은 상태를 등록하면 부모 타입으로 바꿔도 그 상태로 들어간다
        [Test]
        public void ChangeState_BaseType_EntersDerivedState()
        {
            StateMachine machine = new StateMachine(new IdleState());
            machine.AddState(new ChildState());
            machine.ChangeState<ParentState>();
            Assert.IsInstanceOf<ChildState>(machine.Current);
        }

        // 순위가 정해질 때까지 같은 결과로 판을 넘긴다
        private static int PlayUntilOver(Lobby lobby, EDuelOutcome outcome)
        {
            int rounds = 0;
            while (!lobby.IsOver && rounds < ROUND_LIMIT)
            {
                rounds++;
                lobby.Player.Context.Record.NextRound();
                Assert.AreNotEqual(lobby.Player.Name, lobby.FindOpponent().Name);
                lobby.Finish(outcome);
                string castles = string.Join(", ", lobby.Members.Skip(1).Select(member => $"{member.Name} 생명{member.Hearts} 기물{member.Context.Layout.Placed.Count()}"));
                TestContext.WriteLine($"{rounds}판: {castles}");
            }
            Assert.IsTrue(lobby.IsOver);
            return rounds;
        }

        // 실제 데이터로 방을 만든다
        private static Lobby CreateLobby(int memberCount)
        {
            CastleData castleData = LoadAll<CastleData>()[0];
            RunContext player = new RunContext
            {
                Factions = LoadAll<FactionData>(),
                Pieces = LoadAll<PieceData>(),
                Map = AssetDatabase.LoadAssetAtPath<RunMapData>(MAP_PATH),
                CastleData = castleData,
                Layout = castleData.CreateLayout(new EffectBank()),
                Wallet = new CurrencyContainer()
            };
            return new Lobby(player, memberCount, new[] { MARKET_ROUND }, new[] { 1 }, LoadAll<EdictData>(), SEED);
        }

        // 그 타입의 에셋을 모두 읽는다
        private static List<T> LoadAll<T>() where T : UnityEngine.Object
        {
            return AssetDatabase.FindAssets("t:" + typeof(T).Name).Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
        }

        private class IdleState : State { }

        private class ParentState : State { }

        private class ChildState : ParentState { }
    }
}
