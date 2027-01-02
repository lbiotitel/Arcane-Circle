using System;
using System.Collections.Generic;
using System.Linq;
using CastleSystem;
using Currencies;
using NUnit.Framework;
using RunSystem;
using UnityEditor;
using UnityEngine;

namespace OnlineSystem.Tests
{
    // 가짜 연결로 이은 여러 참가자의 방이 같은 상태로 진행되는지
    public class OnlineLobbyTests
    {
        private const int MEMBER_COUNT = 6;
        private const int EDICT_ROUND = 1;
        private const int MARKET_ROUND = 2;
        private const int ROUND_LIMIT = 40;       // 끝나지 않으면 실패로 볼 판 수
        private const float LONG_TICK = 2f;       // 봇 차례와 닫는 시간을 한 번에 넘기는 시간 (초)
        private const float DUEL_TICK = 100f;   // 봇끼리의 대결이 끝나고도 남는 시간 (초)
        private const string MAP_PATH = "Assets/05_ScriptableObjects/Run/RunMap_Default.asset";

        private static readonly int[] NO_REPORT = Array.Empty<int>();   // 상대에게 돌려줄 것이 없는 결과

        private FakeServer server;
        private List<OnlineLobby> lobbies;
        private List<WaitingRoom> rooms;

        // 모자란 자리는 봇이 채우고 모두가 같은 사람·순서를 본다
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(6)]
        public void Begin_FillsWithBots_AllSeeSameMembers(int people)
        {
            Open(people);
            foreach (OnlineLobby lobby in lobbies)
            {
                Assert.AreEqual(MEMBER_COUNT, lobby.Members.Count);
                Assert.AreEqual(MEMBER_COUNT - people, lobby.Members.Count(member => member.IsBot));
                Assert.AreEqual(Names(lobbies[0]), Names(lobby));
            }
            Assert.AreEqual(people, lobbies.Select(lobby => lobby.Player.Name).Distinct().Count());
        }

        // 방장이 첫 칸에 앉고, 겹친 이름은 번호가 붙으며, 모두가 같은 대기실을 본다
        [Test]
        public void WaitingRoom_AllSeeSameGuests_HostFirst()
        {
            Prepare();
            Gather(3);
            Assert.IsTrue(rooms[0].IsMine(rooms[0].Guests[0]));
            Assert.AreEqual(3, rooms[0].Guests.Select(guest => guest.name).Distinct().Count());
            foreach (WaitingRoom room in rooms) CollectionAssert.AreEqual(rooms[0].Guests.Select(guest => guest.name + guest.faction), room.Guests.Select(guest => guest.name + guest.faction));
        }

        // 참가자가 모두 준비해야 방장이 시작할 수 있고, 준비하지 않은 사람이 나가도 시작할 수 있다
        [Test]
        public void WaitingRoom_CanStart_WhenGuestsReady()
        {
            Prepare();
            Gather(3);
            Assert.IsFalse(rooms[0].CanStart);
            rooms[1].ToggleReady();
            Assert.IsFalse(rooms[0].CanStart);
            Assert.IsTrue(rooms[2].Guests.Single(rooms[1].IsMine).isReady);
            server.Drop(2);
            Assert.IsTrue(rooms[0].CanStart);
            Assert.IsFalse(rooms[1].CanStart);
            rooms[1].ToggleReady();
            Assert.IsFalse(rooms[0].CanStart);
        }

        // 칙령·시장·대결을 거쳐 순위가 정해질 때까지 모두의 하트·순위·칙령·시장이 같다
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void PlayRounds_UntilOver_AllAgree(int people)
        {
            Open(people);
            for (int round = 1; round <= ROUND_LIMIT && Playing().Count > 0; round++) PlayRound();
            Assert.IsEmpty(Playing());
            Assert.IsTrue(lobbies.TrueForAll(lobby => lobby.Player.Rank > 0));
        }

        // 싸움을 계산하지 않는 사람의 결과는 먼저 내도 받지 않고, 계산한 사람의 결과와 돌려줄 것이 둘에게 같다
        [Test]
        public void SendResult_OnlyRunnerIsAccepted()
        {
            int[] report = { 3, 1, 2, 40, 50 };
            Open(MEMBER_COUNT);
            FinishPrep();
            OnlineMatch match = lobbies[0].FindMatch(lobbies[0].Player);
            OnlineLobby runner = LobbyOf(match.Runner);
            OnlineLobby rival = LobbyOf(match.Rival);
            rival.SendResult(EDuelOutcome.Win, NO_REPORT);
            Assert.IsNull(rival.Decided);
            runner.SendResult(EDuelOutcome.Win, report);
            Assert.AreEqual(EDuelOutcome.Win, runner.Decided);
            Assert.AreEqual(EDuelOutcome.Lose, rival.Decided);
            CollectionAssert.AreEqual(report, rival.FindMatch(rival.Player).Report);
        }

        // 대결 장면은 맞붙은 상대와 그 대결을 구경하는 사람에게만 가고, 그만 보면 오지 않는다
        [Test]
        public void SendFrame_ReachesOnlyRivalAndWatcher()
        {
            Open(MEMBER_COUNT);
            FinishPrep();
            OnlineMatch match = lobbies[0].FindMatch(lobbies[0].Player);
            OnlineLobby runner = LobbyOf(match.Runner);
            OnlineLobby watcher = lobbies.Find(lobby => lobby.Player.Name != match.Runner.Name && lobby.Player.Name != match.Rival.Name);
            List<string> receivers = new List<string>();
            foreach (OnlineLobby lobby in lobbies) lobby.OnFrame += _ => receivers.Add(lobby.Player.Name);
            runner.SendFrame(new DuelFrame());
            CollectionAssert.AreEqual(new[] { match.Rival.Name }, receivers);
            receivers.Clear();
            watcher.Watch(watcher.FindMatch(watcher.Members.Single(member => member.Name == match.Runner.Name)));
            runner.SendFrame(new DuelFrame());
            CollectionAssert.AreEquivalent(new[] { match.Rival.Name, watcher.Player.Name }, receivers);
            receivers.Clear();
            watcher.Watch(null);
            runner.SendFrame(new DuelFrame());
            CollectionAssert.AreEqual(new[] { match.Rival.Name }, receivers);
        }

        // 싸움을 계산하던 사람이 나가면 바로 결과가 정해져 상대가 기다리지 않는다
        [Test]
        public void RunnerLeaves_MatchIsDecided()
        {
            Open(MEMBER_COUNT);
            FinishPrep();
            OnlineLobby last = lobbies[MEMBER_COUNT - 1];
            OnlineMatch match = last.FindMatch(last.Player);
            bool isRunner = match.Runner == last.Player;
            OnlineLobby other = LobbyOf(isRunner ? match.Rival : match.Runner);
            server.Drop(MEMBER_COUNT - 1);
            Assert.AreEqual(isRunner, other.Decided.HasValue);
        }

        // 장면은 보냈다 받아도 같고, 두 번 뒤집으면 제자리다
        [Test]
        public void DuelFrame_WriteReadFlip_KeepsState()
        {
            DuelFrame frame = new DuelFrame { Match = 2, Time = 5f, IsFighting = true, Clock = 3f, LeftHp = 10f, LeftMaxHp = 20f, RightHp = 30f, RightMaxHp = 40f };
            frame.Looks.Add("Unit_Test");
            Vector3 position = new Vector3(-12.5f, 1.5f, 4.25f);
            EUnitFlags flags = EUnitFlags.Walking | EUnitFlags.RightSide;
            frame.Units.Add(new UnitState { Id = 700, Look = 0, Size = 1.5f, Position = position, Flags = flags, Status = EStatus.Burn });
            frame.Units.Add(new UnitState { Id = 701 });
            DuelFrame read = DuelFrame.Read(frame.Write());
            Assert.AreEqual(2, DuelFrame.MatchOf(frame.Write()));
            Assert.AreEqual("Unit_Test", read.Looks[0]);
            Assert.AreEqual(700, read.Units[0].Id);
            Assert.AreEqual(1.5f, read.Units[0].Size, 0.001f);
            Assert.Less(Vector3.Distance(position, read.Units[0].Position), 0.01f);
            Assert.AreEqual(flags, read.Units[0].Flags);
            Assert.AreEqual(EStatus.Burn, read.Units[0].Status);
            Assert.IsNull(read.Units[1].Status);
            read.Flip();
            Assert.AreEqual(30f, read.LeftHp);
            Assert.AreEqual(12.5f, read.Units[0].Position.x, 0.01f);
            Assert.AreEqual(EUnitFlags.Walking | EUnitFlags.FacingLeft, read.Units[0].Flags);
            read.Flip();
            Assert.AreEqual(flags, read.Units[0].Flags);
        }

        // 발사와 폭발과 스킬은 보냈다 받아도 같고, 뒤집으면 편과 자리가 반대가 된다
        [Test]
        public void DuelFrame_Events_KeepAndFlip()
        {
            DuelFrame frame = new DuelFrame();
            frame.Shots.Add(new ShotState { Lead = 0.05f, IsTurret = true, Shooter = 515, HasTarget = true, Target = 700 });
            frame.Shots.Add(new ShotState { Lead = 0.02f, Shooter = 12, Aim = new Vector3(8f, 1f, -2f) });
            frame.Blasts.Add(new BlastState { Lead = 0.01f, Look = "Blast_Test", Size = 1.14f, Position = new Vector3(-3f, 0f, 1f) });
            frame.Looks.Add("Skill_Test");
            frame.Skills.Add(new SkillState { Lead = 0.03f, Unit = 701, Look = 0, IsHit = true });
            DuelFrame read = DuelFrame.Read(frame.Write());
            Assert.AreEqual(701, read.Skills[0].Unit);
            Assert.IsTrue(read.Skills[0].IsHit);
            Assert.AreEqual(0.03f, read.Skills[0].Lead, 0.003f);
            Assert.AreEqual("Skill_Test", read.Looks[read.Skills[0].Look]);
            Assert.AreEqual(0.05f, read.Shots[0].Lead, 0.003f);
            Assert.IsTrue(read.Shots[0].IsTurret && read.Shots[0].HasTarget && !read.Shots[0].IsRightSide);
            Assert.AreEqual(515, read.Shots[0].Shooter);
            Assert.AreEqual(700, read.Shots[0].Target);
            Assert.IsFalse(read.Shots[1].IsTurret || read.Shots[1].HasTarget);
            Assert.AreEqual("Blast_Test", read.Blasts[0].Look);
            Assert.AreEqual(1.14f, read.Blasts[0].Size);
            read.Flip();
            Assert.IsTrue(read.Shots[0].IsRightSide);
            Assert.AreEqual(-8f, read.Shots[1].Aim.x, 0.01f);
            Assert.AreEqual(3f, read.Blasts[0].Position.x, 0.01f);
        }

        // 상대에게 돌려준 골드와 피해가 지갑과 기물에 그대로 들어간다
        [Test]
        public void DuelReport_AppliesGoldAndDamage()
        {
            Open(1);
            FinishPrep();
            RunContext context = lobbies[0].Members.First(member => member.IsBot).Context;
            PlacedPart part = context.Layout.Placed[0];
            DuelTally sent = new DuelTally();
            sent.Add(part, 40d, false);
            sent.Add(part, 50d, true);
            List<int> report = DuelReport.Create(3d, sent);
            double gold = context.Wallet.Get(ECurrencyType.Gold);
            DuelTally received = new DuelTally();
            DuelReport.ApplyGold(report, context.Wallet);
            DuelReport.ApplyTally(report, context.Layout, received);
            Assert.AreEqual(gold + 3d, context.Wallet.Get(ECurrencyType.Gold));
            Assert.AreSame(part, received.GetRanking()[0].part);
            Assert.AreEqual(40d, received.Piece);
            Assert.AreEqual(50d, received.Unit);
        }

        // 상대가 보낸 배치가 그대로 도착한다
        [Test]
        public void SubmitCastle_ReachesOpponent()
        {
            Open(2);
            FinishPrep();
            foreach (OnlineLobby lobby in lobbies)
            {
                Assert.AreEqual(lobby.Opponent.Name, lobby.OpponentCastle.Name);
                OnlineLobby other = lobbies.Find(candidate => candidate.Player.Name == lobby.Opponent.Name);
                if (other != null) Assert.AreEqual(other.Player.Context.Layout.Placed.Count(), lobby.OpponentCastle.Parts.Count);
            }
        }

        // 판이 열리면 대결 전부터 서로의 상대를 알고, 그 상대와 그대로 싸운다
        [Test]
        public void Opponent_KnownFromRoundStart_AndFought()
        {
            Open(MEMBER_COUNT);
            for (int round = 1; round <= MARKET_ROUND; round++)
            {
                List<OnlineMember> opponents = lobbies.ConvertAll(lobby => lobby.Opponent);
                foreach (OnlineLobby lobby in lobbies) Assert.AreEqual(lobby.Player.Name, LobbyOf(lobby.Opponent).Opponent.Name);
                while (lobbies[0].Phase != EOnlinePhase.Duel) Step();
                CollectionAssert.AreEqual(opponents, lobbies.ConvertAll(lobby => lobby.Opponent));
                while (lobbies[0].Round == round) Step();
            }
        }

        // 준비 중에 상대가 나가면 이어받은 봇과 싸우고, 남은 사람이 싸움을 계산한다
        [Test]
        public void OpponentLeavesInPrep_FightsBotInstead()
        {
            Open(MEMBER_COUNT);
            PassEdict();
            OnlineMember opponent = lobbies[0].Opponent;
            int left = lobbies.IndexOf(LobbyOf(opponent));
            server.Drop((ulong)left);
            lobbies.RemoveAt(left);
            lobbies.ForEach(Submit);
            Assert.AreEqual(EOnlinePhase.Duel, lobbies[0].Phase);
            Assert.AreSame(opponent, lobbies[0].Opponent);
            Assert.IsTrue(opponent.IsBot);
            Assert.AreSame(lobbies[0].Player, lobbies[0].FindMatch(lobbies[0].Player).Runner);
        }

        // 짓는 중에 보낸 배치와 봇이 지은 배치를 대진 전에 모두가 볼 수 있다
        [Test]
        public void ShareCastle_EveryoneSeesBeforePairing()
        {
            Open(2);
            PassEdict();
            CastleSnapshot castle = Capture(lobbies[1]);
            lobbies[1].ShareCastle(castle);
            for (int i = 0; i < MEMBER_COUNT; i++) lobbies[0].Tick(LONG_TICK);
            Assert.AreEqual(EOnlinePhase.Prep, lobbies[0].Phase);
            foreach (OnlineLobby lobby in lobbies)
            {
                Assert.AreEqual(castle.Parts.Count, lobby.CastleOf(lobby.Members.Single(member => member.Name == lobbies[1].Player.Name)).Parts.Count);
                foreach (OnlineMember bot in lobby.Members.Where(member => member.IsBot)) Assert.IsNotNull(lobby.CastleOf(bot));
            }
        }

        // 봇끼리의 대결은 시간이 지나야 끝나서 그동안 구경할 수 있다
        [Test]
        public void BotDuel_EndsAfterTime()
        {
            Open(1);
            FinishPrep();
            lobbies[0].SendResult(EDuelOutcome.Win, NO_REPORT);
            Assert.AreEqual(EOnlinePhase.Duel, lobbies[0].Phase);
            lobbies[0].Tick(DUEL_TICK);
            Assert.AreEqual(EOnlinePhase.Result, lobbies[0].Phase);
        }

        // 배치를 거둔 사람이 있으면 대진을 짜지 않는다
        [Test]
        public void WithdrawCastle_BlocksPairing()
        {
            Open(2);
            PassEdict();
            Submit(lobbies[1]);
            lobbies[1].WithdrawCastle();
            Submit(lobbies[0]);
            Assert.AreEqual(EOnlinePhase.Prep, lobbies[0].Phase);
            Submit(lobbies[1]);
            Assert.AreEqual(EOnlinePhase.Duel, lobbies[0].Phase);
        }

        // 준비를 켜고 끈 것이 모두에게 보이고, 다음 단계가 열리면 지워진다
        [Test]
        public void PrepReady_EveryoneSees_AndClearsNextPhase()
        {
            Open(2);
            PassEdict();
            Submit(lobbies[1]);
            foreach (OnlineLobby lobby in lobbies) Assert.IsTrue(lobby.Members[1].IsReady);
            lobbies[1].WithdrawCastle();
            foreach (OnlineLobby lobby in lobbies) Assert.IsFalse(lobby.Members[1].IsReady);
            Playing().ForEach(Submit);
            while (lobbies[0].Round == EDICT_ROUND) Step();
            foreach (OnlineLobby lobby in lobbies) Assert.IsFalse(lobby.Members.Any(member => member.IsReady));
        }

        // 어느 단계에서 나가도 봇이 이어받아 남은 사람이 끝까지 진행한다
        [TestCase(EOnlinePhase.Edict)]
        [TestCase(EOnlinePhase.Prep)]
        [TestCase(EOnlinePhase.Duel)]
        [TestCase(EOnlinePhase.Result)]
        [TestCase(EOnlinePhase.Market)]
        public void Leave_AtAnyPhase_OthersKeepPlaying(EOnlinePhase phase)
        {
            Open(3);
            while (lobbies[0].Phase != phase) Step();
            server.Drop(2);
            lobbies.RemoveAt(2);
            Assert.AreEqual(4, lobbies[0].Members.Count(member => member.IsBot));
            for (int step = 0; step < ROUND_LIMIT * 10 && Playing().Count > 0; step++) Step();
            Assert.IsEmpty(Playing());
        }

        // 어느 단계에서 방장이 나가도 남은 사람이 새 방장과 같은 판을 끝까지 진행하고, 방장 자리는 봇이 잇는다
        [TestCase(EOnlinePhase.Edict, 3)]
        [TestCase(EOnlinePhase.Prep, 3)]
        [TestCase(EOnlinePhase.Duel, 3)]
        [TestCase(EOnlinePhase.Result, 3)]
        [TestCase(EOnlinePhase.Market, 3)]
        [TestCase(EOnlinePhase.Duel, 2)]
        [TestCase(EOnlinePhase.Prep, 6)]
        [TestCase(EOnlinePhase.Duel, 6)]
        public void HostLeaves_AtAnyPhase_OthersKeepPlaying(EOnlinePhase phase, int people)
        {
            Open(people);
            while (lobbies[0].Phase != phase) Step();
            int round = lobbies[0].Round;
            string host = lobbies[0].Player.Name;
            LoseHost(1);
            Assert.AreEqual(round, lobbies[0].Round);
            Assert.IsTrue(lobbies[0].Members.Single(member => member.Name.StartsWith(host + " (")).IsBot);
            Assert.AreEqual(people - 1, lobbies[0].Members.Count(member => !member.IsBot));
            FinishAll();
        }

        // 방장이 두 번 바뀌어도 이어진다
        [Test]
        public void HostLeavesTwice_OthersKeepPlaying()
        {
            Open(4);
            while (lobbies[0].Phase != EOnlinePhase.Prep) Step();
            LoseHost(2);
            while (lobbies[0].Phase != EOnlinePhase.Market) Step();
            LoseHost(1);
            Assert.AreEqual(2, lobbies[0].Members.Count(member => !member.IsBot));
            FinishAll();
        }

        // 방장이 나가기 전에 낸 배치는 다시 내지 않아도 새 방장이 안다
        [Test]
        public void HostLeavesInPrep_SubmittedCastlesAreKept()
        {
            Open(3);
            PassEdict();
            Submit(lobbies[1]);
            Submit(lobbies[2]);
            LoseHost(1);
            Assert.AreEqual(EOnlinePhase.Duel, lobbies[0].Phase);
            Assert.AreEqual(Describe(lobbies[0]), Describe(lobbies[1]));
        }

        // 옛 방장이 마지막에 보낸 것을 새 방장만 놓쳤어도 받은 사람에게서 받아 맞춘다
        [TestCase(true)]
        [TestCase(false)]
        public void HostLeaves_MissedMessagesAreRecovered(bool isNewHostBehind)
        {
            Open(3);
            PassEdict();
            server.SetDeaf(isNewHostBehind ? 1 : 2, true);
            foreach (OnlineLobby lobby in Playing()) Submit(lobby);
            server.SetDeaf(isNewHostBehind ? 1 : 2, false);
            Assert.AreNotEqual(lobbies[1].Phase, lobbies[2].Phase);
            LoseHost(1);
            Assert.AreEqual(EOnlinePhase.Duel, lobbies[0].Phase);
            Assert.AreEqual(Describe(lobbies[0]), Describe(lobbies[1]));
            Assert.IsNotNull(lobbies[0].OpponentCastle);
            Assert.IsNotNull(lobbies[1].OpponentCastle);
            FinishAll();
        }

        // 봇의 골드와 성은 방장이 바뀌어도 그대로다
        [Test]
        public void HostLeaves_BotsKeepGoldAndCastle()
        {
            Open(2);
            while (lobbies[0].Phase != EOnlinePhase.Result) Step();
            Dictionary<string, string> before = DescribeBots(lobbies[0]);
            LoseHost(1);
            Dictionary<string, string> after = DescribeBots(lobbies[0]);
            foreach (string name in before.Keys) Assert.AreEqual(before[name], after[name]);
        }

        // 새 방장에게 돌아오지 않은 사람은 기다린 뒤 봇이 잇고, 늦게 돌아오면 자리가 없다고 안다
        [Test]
        public void HostLeaves_AbsentMemberIsReplacedAfterWait()
        {
            Open(3);
            PassEdict();
            OnlineLobby absent = lobbies[2];
            bool isRemoved = false;
            absent.OnRemoved += () => isRemoved = true;
            server.LoseHost(1, 2);
            lobbies.RemoveAt(0);
            lobbies.RemoveAt(1);
            Assert.AreEqual(2, lobbies[0].Members.Count(member => !member.IsBot && member != lobbies[0].Player));
            lobbies[0].Tick(DUEL_TICK);
            Assert.AreEqual(1, lobbies[0].Members.Count(member => !member.IsBot));
            server.RelinkLast();
            Assert.IsTrue(isRemoved);
            FinishAll();
        }

        // 싸움을 계산하던 방장이 나가면 마지막 장면에서 성벽이 더 남은 쪽이 이긴다
        [TestCase(10f, 20f, EDuelOutcome.Win)]
        [TestCase(20f, 10f, EDuelOutcome.Lose)]
        public void RunnerHostLeaves_HigherWallWins(float runnerWall, float rivalWall, EDuelOutcome expected)
        {
            Open(MEMBER_COUNT);
            FinishPrep();
            OnlineMatch match = lobbies[0].FindMatch(lobbies[0].Player);
            while (match.Runner != lobbies[0].Player)
            {
                Step();
                while (lobbies[0].Phase != EOnlinePhase.Duel) Step();
                match = lobbies[0].FindMatch(lobbies[0].Player);
            }
            OnlineLobby rival = LobbyOf(match.Rival);
            lobbies[0].SendFrame(new DuelFrame { LeftHp = runnerWall, RightHp = rivalWall });
            LoseHost(1);
            Assert.AreEqual(expected, rival.Decided);
        }

        // 대기실 방장이 나가면 남은 사람이 이름과 준비를 지킨 채 다시 모이고, 새 방장이 첫 칸에 앉아 시작한다
        [Test]
        public void WaitingRoom_HostLeaves_OthersStay()
        {
            Prepare();
            Gather(3);
            rooms[2].ToggleReady();
            string[] names = rooms[0].Guests.Skip(1).Select(guest => guest.name).ToArray();
            LoseHost(1);
            Assert.IsTrue(rooms[0].IsMine(rooms[0].Guests[0]));
            CollectionAssert.AreEquivalent(names, rooms[0].Guests.Select(guest => guest.name));
            CollectionAssert.AreEqual(rooms[0].Guests.Select(guest => guest.name), rooms[1].Guests.Select(guest => guest.name));
            Assert.IsTrue(rooms[0].CanStart);
            lobbies[0].Begin(rooms[0].Guests);
            Assert.AreEqual(Describe(lobbies[0]), Describe(lobbies[1]));
            FinishAll();
        }

        // 새 방장은 남은 사람이 돌아올 때까지 시작하지 않고, 오래 오지 않으면 시작할 수 있다
        [Test]
        public void WaitingRoom_NewHostWaitsForOthers()
        {
            Prepare();
            Gather(3);
            server.LoseHost(1, 2);
            Assert.IsFalse(rooms[1].CanStart);
            rooms[1].Tick(DUEL_TICK);
            Assert.IsTrue(rooms[1].CanStart);
        }

        // 방장이 나가고 그 순서의 사람이 새 방장이 된다
        private void LoseHost(int next)
        {
            server.LoseHost(next);
            lobbies.RemoveAt(0);
            rooms.RemoveAt(0);
            OnlineLobby lobby = lobbies[next - 1];
            WaitingRoom room = rooms[next - 1];
            lobbies.RemoveAt(next - 1);
            rooms.RemoveAt(next - 1);
            lobbies.Insert(0, lobby);
            rooms.Insert(0, room);
        }

        // 순위가 모두 정해질 때까지 돌리며 모두가 같은지 본다
        private void FinishAll()
        {
            for (int step = 0; step < ROUND_LIMIT * 10 && Playing().Count > 0; step++)
            {
                Step();
                foreach (OnlineLobby lobby in lobbies) Assert.AreEqual(Describe(lobbies[0]), Describe(lobby));
            }
            Assert.IsEmpty(Playing());
        }

        // 살아 있는 봇마다 골드와 창고, 놓인 기물을 적는다
        private static Dictionary<string, string> DescribeBots(OnlineLobby lobby)
        {
            return lobby.Members.Where(member => member.IsBot && member.IsAlive && member.PlayerId == string.Empty).ToDictionary(member => member.Name, member =>
            {
                CastleLayout layout = member.Context.Layout;
                string placed = string.Join(",", layout.Placed.Select(part => $"{part.Data.Id}{part.Position}{part.Rotation}x{part.Growth}").OrderBy(text => text));
                string stored = string.Join(",", layout.Storage.Select(part => part.Data.Id));
                return $"{member.Context.Wallet.Get(ECurrencyType.Gold)} {member.Context.PartGold} {layout.Board.Land} {placed} / {stored}";
            });
        }

        // 아직 겨루는 참가자를 모은다
        private List<OnlineLobby> Playing()
        {
            return lobbies.FindAll(lobby => lobby.Player.Rank == 0);
        }

        // 한 판을 끝까지 돌리며 단계마다 모두가 같은지 본다
        private void PlayRound()
        {
            int round = lobbies[0].Round;
            while (Playing().Count > 0 && lobbies[0].Round == round)
            {
                Step();
                foreach (OnlineLobby lobby in lobbies) Assert.AreEqual(Describe(lobbies[0]), Describe(lobby));
            }
            TestContext.WriteLine($"{round}판: {Describe(lobbies[0])}");
        }

        // 지금 단계를 모두가 한 번 마친다
        private void Step()
        {
            EOnlinePhase phase = lobbies[0].Phase;
            List<OnlineLobby> playing = Playing();
            if (phase == EOnlinePhase.Edict) PassEdict();
            else if (phase == EOnlinePhase.Prep) playing.ForEach(Submit);
            else if (phase == EOnlinePhase.Duel)
            {
                playing.ForEach(lobby => lobby.SendResult(EDuelOutcome.Win, NO_REPORT));
                lobbies[0].Tick(DUEL_TICK);
            }
            else if (phase == EOnlinePhase.Result) playing.ForEach(lobby => lobby.SetReady());
            else PassMarket(playing);
        }

        // 모두 첫 칙령을 고른다
        private void PassEdict()
        {
            foreach (OnlineLobby lobby in Playing()) lobby.PickEdict(lobby.DrawEdicts(lobby.Player)[0]);
        }

        // 시장이 닫힐 때까지 사람은 가장 비싼 것을 고르고 봇은 시간이 흐르면 고른다
        private void PassMarket(List<OnlineLobby> playing)
        {
            Market market = lobbies[0].Market;
            Assert.IsTrue(lobbies.TrueForAll(lobby => lobby.Market.Offers.SequenceEqual(market.Offers)));
            while (lobbies[0].Phase == EOnlinePhase.Market)
            {
                OnlineLobby turn = playing.Find(lobby => lobby.Market.Current == lobby.Player);
                if (turn != null) turn.PickMarket(turn.FindBestOffer());
                else lobbies[0].Tick(LONG_TICK);
            }
        }

        // 칙령을 넘기고 대진까지 간다
        private void FinishPrep()
        {
            PassEdict();
            Playing().ForEach(Submit);
            Assert.AreEqual(EOnlinePhase.Duel, lobbies[0].Phase);
        }

        // 지금 조립판을 배치로 낸다
        private static void Submit(OnlineLobby lobby)
        {
            lobby.SubmitCastle(Capture(lobby), 0);
        }

        // 그 참가자의 방을 찾는다
        private OnlineLobby LobbyOf(OnlineMember member)
        {
            return lobbies.Find(lobby => lobby.Player.Name == member.Name);
        }

        // 지금 조립판을 배치로 담는다
        private static CastleSnapshot Capture(OnlineLobby lobby)
        {
            CastleSnapshot castle = new CastleSnapshot { Name = lobby.Player.Name, Faction = lobby.Player.Context.Faction, Round = lobby.Round };
            castle.Capture(lobby.Player.Context.Layout);
            return castle;
        }

        // 모두가 같아야 할 것을 한 줄로 적는다
        private static string Describe(OnlineLobby lobby)
        {
            string members = string.Join(", ", lobby.Members.Select(member => $"{member.Name} 생명{member.Hearts} 순위{member.Rank} 칙령{string.Join("/", member.Edicts.Select(edict => edict.name))}"));
            return $"{lobby.Phase} {lobby.Round} {members}";
        }

        // 방 사람의 이름을 순서대로 적는다
        private static string Names(OnlineLobby lobby)
        {
            return string.Join(",", lobby.Members.Select(member => member.Name));
        }

        // 빈 서버를 준비한다
        private void Prepare()
        {
            server = new FakeServer();
            lobbies = new List<OnlineLobby>();
        }

        // 가짜 서버에 사람을 모아 시작한다, 첫 사람이 방장이다
        private void Open(int people)
        {
            Prepare();
            Gather(people);
            lobbies[0].Begin(rooms[0].Guests);
        }

        // 참가자를 대기실에 모은다, 첫 사람이 방장이다
        private void Gather(int people)
        {
            rooms = new List<WaitingRoom>();
            for (int i = 0; i < people; i++)
            {
                IRoomLink link = server.Join();
                WaitingRoom room = new WaitingRoom(link, MEMBER_COUNT);
                room.Open(false);
                rooms.Add(room);
                lobbies.Add(CreateLobby(link));
            }
            for (int i = people - 1; i >= 0; i--) rooms[i].SayHello(new RoomGuest { name = "같은 이름", faction = FactionAt(i) });
        }

        // 그 순서의 종족을 준다
        private static EFaction FactionAt(int index)
        {
            List<FactionData> factions = LoadAll<FactionData>();
            return factions[index % factions.Count].Faction;
        }

        // 실제 데이터로 참가자 한 명의 방을 만든다, 기물 순서는 사람마다 섞는다
        private static OnlineLobby CreateLobby(IRoomLink link)
        {
            CastleData castleData = LoadAll<CastleData>()[0];
            List<FactionData> factions = LoadAll<FactionData>();
            RunContext player = new RunContext
            {
                Faction = FactionAt((int)link.LocalId),
                Factions = factions,
                Pieces = LoadAll<PieceData>().OrderBy(_ => Guid.NewGuid()).ToList(),
                Map = AssetDatabase.LoadAssetAtPath<RunMapData>(MAP_PATH),
                CastleData = castleData,
                Layout = castleData.CreateLayout(new EffectBank()),
                Wallet = new CurrencyContainer()
            };
            return new OnlineLobby(link, player, MEMBER_COUNT, new[] { MARKET_ROUND }, new[] { EDICT_ROUND }, LoadAll<EdictData>());
        }

        // 그 타입의 에셋을 모두 읽는다
        private static List<T> LoadAll<T>() where T : UnityEngine.Object
        {
            return AssetDatabase.FindAssets("t:" + typeof(T).Name).Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
        }

        // 메시지를 JSON으로 바꿔 바로 전해 주는 가짜 서버
        private class FakeServer
        {
            private readonly List<FakeLink> links = new List<FakeLink>();
            private int joined;        // 지금까지 들어온 사람 수
            private FakeLink late;     // 새 방장에게 아직 이어지지 않은 사람

            // 새 참가자의 연결을 만든다
            public IRoomLink Join()
            {
                FakeLink link = new FakeLink(this, (ulong)links.Count, $"player{joined++}");
                links.Add(link);
                return link;
            }

            // 방장에게 전한다
            public void Send(ulong sender, RoomMessage message)
            {
                links[0].Request(sender, Copy(message));
            }

            // 남에게 먼저, 방장에게 나중에 전한다
            public void Broadcast(RoomMessage message)
            {
                for (int i = links.Count - 1; i >= 0; i--) links[i].Receive(i == 0 ? message : Copy(message));
            }

            // 대결 장면을 방장에게 전한다
            public void SendFrame(ulong sender, byte[] frame)
            {
                links[0].RequestFrame(sender, frame);
            }

            // 대결 장면을 볼 사람에게만 전한다
            public void RelayFrame(byte[] frame, IReadOnlyList<ulong> targets)
            {
                foreach (ulong target in targets) links[(int)target].ReceiveFrame(frame);
            }

            // 마지막 참가자가 나간다
            public void Drop(ulong clientId)
            {
                links.RemoveAt((int)clientId);
                links[0].Leave(clientId);
            }

            // 방장이 나가고 그 순서의 사람이 새 방장이 되어, 늦는 한 명을 뺀 모두가 새 번호로 다시 이어진다
            public void LoseHost(int next, int lateIndex = -1)
            {
                FakeLink host = links[next];
                late = lateIndex >= 0 ? links[lateIndex] : null;
                links.RemoveAt(0);
                links.Remove(host);
                links.Insert(0, host);
                if (late != null) links.Remove(late);
                for (int i = 0; i < links.Count; i++) links[i].LocalId = (ulong)i;
                foreach (FakeLink link in links.ToList()) link.Relink();
            }

            // 늦던 사람이 뒤늦게 이어진다
            public void RelinkLast()
            {
                late.LocalId = (ulong)links.Count;
                links.Add(late);
                late.Relink();
            }

            // 그 사람에게 가는 방송을 막거나 연다
            public void SetDeaf(int index, bool isDeaf)
            {
                links[index].IsDeaf = isDeaf;
            }

            // 네트워크를 거친 것처럼 새로 만든다
            private static RoomMessage Copy(RoomMessage message)
            {
                return JsonUtility.FromJson<RoomMessage>(JsonUtility.ToJson(message));
            }
        }

        private class FakeLink : IRoomLink
        {
            private readonly FakeServer server;
            public ulong LocalId { get; set; }
            public string PlayerId { get; }
            public bool IsDeaf { get; set; }   // 방장의 방송을 놓치는지
            public bool IsHost => LocalId == 0;
            public event Action<ulong, RoomMessage> OnRequested;
            public event Action<RoomMessage> OnBroadcast;
            public event Action<ulong, byte[]> OnFrameRequested;
            public event Action<byte[]> OnFrame;
            public event Action<ulong> OnLeft;
            public event Action OnRelinked;

            public FakeLink(FakeServer server, ulong id, string playerId)
            {
                this.server = server;
                PlayerId = playerId;
                LocalId = id;
            }

            public void Send(RoomMessage message) => server.Send(LocalId, message);

            public void Broadcast(RoomMessage message) => server.Broadcast(message);

            public void SendFrame(byte[] frame) => server.SendFrame(LocalId, frame);

            public void RelayFrame(byte[] frame, IReadOnlyList<ulong> targets) => server.RelayFrame(frame, targets);

            public void RequestFrame(ulong sender, byte[] frame) => OnFrameRequested?.Invoke(sender, frame);

            public void ReceiveFrame(byte[] frame) => OnFrame?.Invoke(frame);

            public void Request(ulong sender, RoomMessage message) => OnRequested?.Invoke(sender, message);

            public void Receive(RoomMessage message)
            {
                if (!IsDeaf) OnBroadcast?.Invoke(message);
            }

            public void Relink() => OnRelinked?.Invoke();

            public void Leave(ulong clientId) => OnLeft?.Invoke(clientId);
        }
    }
}
