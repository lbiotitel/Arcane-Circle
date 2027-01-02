using System;
using System.Collections.Generic;
using System.Linq;
using CastleSystem;
using Currencies;
using RunSaving;
using RunStates;
using RunSystem;
using Sim;
using UnityEngine;
using Random = System.Random;

namespace OnlineSystem
{
    // 판 진행 단계, 방장이 정해 모두에게 알린다
    public enum EOnlinePhase { Waiting, Edict, Market, Prep, Duel, Result }

    // 온라인 방에 있는 한 명: 사람이거나 방장이 대신 움직이는 봇
    public class OnlineMember : LobbyMember
    {
        public bool IsBot { get; set; }
        public string PlayerId { get; }        // 방장이 바뀌어도 그대로인 번호, 처음부터 봇이면 빈 글
        public ulong ClientId { get; set; }    // 지금 방장에게 이어진 접속 번호, 방장만 믿고 쓴다
        public bool IsPlaying => !IsBot && IsAlive;   // 아직 겨루는 사람인지
        public bool IsReady { get; set; }      // 이번 판 대결 준비를 마쳤는지, 화면 표시에만 쓴다

        /// <summary>판 묶음과 소개를 받는다.</summary>
        /// <param name="context">이 사람의 판 묶음</param>
        /// <param name="guest">소개</param>
        public OnlineMember(RunContext context, RoomGuest guest) : base(context)
        {
            IsBot = guest.isBot;
            PlayerId = guest.playerId;
            ClientId = guest.clientId;
        }
    }

    // 대진 하나, 복사본이면 원정 쪽 주인은 하트를 잃지 않는다
    public class OnlineMatch
    {
        public OnlineMember Home { get; }
        public OnlineMember Away { get; }
        public bool IsCopy { get; }
        public OnlineMember Runner { get; }          // 싸움을 계산하는 사람, 봇끼리면 null
        public OnlineMember Rival { get; }           // 계산하는 사람의 상대, 봇끼리면 원정 쪽
        public EDuelOutcome? Outcome { get; set; }   // 홈 쪽 결과, 아직이면 null
        public IReadOnlyList<int> Report { get; set; }   // 상대가 대결에서 바뀐 골드와 준 피해, 계산하는 사람이 보낸다

        /// <summary>맞붙을 두 사람을 받는다.</summary>
        /// <param name="home">홈</param>
        /// <param name="away">원정</param>
        /// <param name="isCopy">원정이 복사본인지</param>
        public OnlineMatch(OnlineMember home, OnlineMember away, bool isCopy)
        {
            Home = home;
            Away = away;
            IsCopy = isCopy;
            if (!home.IsBot) Runner = home;
            else if (!away.IsBot && !isCopy) Runner = away;
            Rival = Runner == away ? home : away;
        }
    }

    // 사람과 봇이 섞인 방: 방장은 요청을 받아 단계·대진·하트·순위를 정해 뿌리고, 모두가 뿌린 것을 똑같이 적용한다
    public class OnlineLobby
    {
        private const int PAIR_TRIES = 10;         // 지난 상대를 피하려고 다시 섞는 최대 횟수
        private const int NUMBERS_PER_MATCH = 3;   // 대진 하나를 보낼 때 쓰는 숫자 수
        private const int EDICT_CHOICES = 3;       // 칙령 후보 수
        private const float BOT_DELAY = 0.9f;      // 시장에서 봇이 고를 때까지 (초)
        private const float BUILD_DELAY = 1.5f;    // 준비 때 봇이 한 명씩 성을 짓는 간격 (초), 한꺼번에 지으면 화면이 멈칫한다
        private const float MIN_BOT_DUEL = 40f;    // 대진 뒤 봇끼리의 대결이 끝날 때까지 (초), 먼저 끝난 사람이 구경할 틈을 준다
        private const float MAX_BOT_DUEL = 55f;
        private const float CLOSE_DELAY = 1.5f;    // 시장을 다 고른 뒤 보여 주는 시간 (초)
        private const ulong HOST_ID = 0;           // 방장의 접속 번호
        private const ulong AWAY_ID = ulong.MaxValue;   // 새 방장에게 아직 이어지지 않은 사람
        private const float RETURN_LIMIT = 15f;    // 새 방장이 남은 사람을 기다리는 최대 시간 (초), 넘기면 봇이 이어받는다
        private const int RECENT_COUNT = 12;       // 새 방장이 놓쳤을 수 있어 함께 보내는 최근 메시지 수
        private const int NUMBERS_PER_WALL = 3;    // 남은 성벽을 보낼 때 대진마다 쓰는 숫자 수

        private readonly IRoomLink link;
        private readonly RunContext player;
        private readonly int memberCount;
        private readonly IReadOnlyList<int> marketRounds;
        private readonly IReadOnlyList<int> edictRounds;
        private readonly IReadOnlyList<EdictData> edicts;
        private readonly List<PieceData> pieces;   // id 순, 컴퓨터마다 순서가 같아야 시장이 같다

        private readonly List<OnlineMember> members = new List<OnlineMember>();
        public IReadOnlyList<OnlineMember> Members => members;
        public OnlineMember Player { get; private set; }     // 나, 시작 전이면 null
        public OnlineMember Opponent { get; private set; }   // 이번 판 내 상대, 판이 열릴 때 정해진다
        public CastleSnapshot OpponentCastle { get; private set; }   // 상대 배치, 대결 전이면 null

        public EOnlinePhase Phase { get; private set; }
        public int Round { get; private set; } = 1;
        public Market Market { get; private set; }
        public EDuelOutcome? Decided { get; private set; }   // 내 대결의 확정 결과, 아직이면 null
        public bool IsStarted => Player != null;
        public bool IsMissed { get; private set; }           // 나를 빼고 시작했는지
        public bool IsRunOver => Player.Rank > 0;

        private readonly CastleSnapshot[] castles;   // 이번 판에 낸 배치
        private readonly CastleSnapshot[] seen;      // 마지막으로 알려진 배치, 짓는 중인 것도 담아 구경할 때 쓴다
        private readonly int[] golds;                // 이번 판 배치를 낼 때 가진 골드, 능력이 쓰거나 번다
        public int OpponentGold => golds[members.IndexOf(Opponent)];
        private readonly List<OnlineMatch> matches = new List<OnlineMatch>();
        private int seed;   // 모두가 함께 쓰는 난수 씨앗

        // 누구든 새 방장이 될 수 있어 모두가 지닌다
        private readonly List<RoomMessage> history = new List<RoomMessage>();   // 받은 메시지를 순번대로
        private int order;           // 마지막으로 받은 순번
        private int hostIndex = -1;  // 방장의 자리
        private List<string> backup = new List<string>();   // 봇의 골드·성·덱 예비본, 자리마다 하나 (사람 자리는 빈 글)
        private List<int> draw;      // 이번 판 대진: 대진마다 홈·원정·복사본 여부
        private int marketRound;     // 지금 시장이 열린 판
        private readonly HashSet<int> ready = new HashSet<int>();   // 이번 단계를 마친 사람
        private readonly Dictionary<int, (float left, float right)> walls = new Dictionary<int, (float left, float right)>();   // 대진마다 마지막으로 본 계산하는 사람과 상대의 성벽
        private RoomMessage lastRequest;   // 방장에게 마지막으로 낸 것, 새 방장에게 다시 낸다
        private RoomMessage lastWatch;     // 마지막으로 알린 구경할 대진

        // 새 방장이 이어받는 동안만 쓴다
        private bool isReturning;    // 남은 사람이 돌아오기를 기다리는 중인지
        private float returnLeft;    // 기다릴 남은 시간 (초)
        private int oldestOrder;     // 돌아온 사람 가운데 가장 뒤처진 순번
        private readonly Dictionary<string, ulong> returned = new Dictionary<string, ulong>();   // 돌아온 사람의 번호와 새 접속 번호
        private readonly List<(ulong sender, RoomMessage message)> waitings = new List<(ulong sender, RoomMessage message)>();   // 다 돌아온 뒤 처리할 요청

        // 방장만 쓴다
        private readonly Random random = new Random();
        private readonly Dictionary<int, int> watching = new Dictionary<int, int>();   // 구경하는 사람과 그 대진 번호
        private IRunBot bot;
        private float clock;        // 단계나 차례가 바뀐 뒤로 흐른 시간 (초)
        private float botSeconds;   // 이번 판에 봇끼리의 대결이 끝나는 시간 (초)

        public event Action OnStarted;   // 방 사람이 정해짐
        public event Action OnChanged;   // 사람·하트·순위·칙령이 바뀜
        public event Action<OnlineMember> OnCastleChanged;   // 그 사람의 알려진 배치가 바뀜
        public event Action<OnlineMatch> OnDecided;          // 대진 하나의 결과가 확정됨
        public event Action<DuelFrame> OnFrame;              // 내가 볼 대결의 장면이 옴
        public event Action OnRemoved;                       // 너무 늦게 돌아와 봇이 내 자리를 이어받음

        #region 방 만들기

        /// <summary>시작하지 않고 떠난 방에서 받은 것을 잊는다 (다른 방에 들어갈 때).</summary>
        public void ForgetRoom()
        {
            IsMissed = false;
            isReturning = false;
            order = 0;
            history.Clear();
        }

        /// <summary>연결과 규칙을 받고 메시지를 듣는다.</summary>
        /// <param name="link">방 연결</param>
        /// <param name="player">내 판 묶음</param>
        /// <param name="memberCount">방 인원</param>
        /// <param name="marketRounds">공동 시장이 열리는 판</param>
        /// <param name="edictRounds">칙령을 고르는 판</param>
        /// <param name="edicts">칙령 전체</param>
        public OnlineLobby(IRoomLink link, RunContext player, int memberCount, IReadOnlyList<int> marketRounds, IReadOnlyList<int> edictRounds, IReadOnlyList<EdictData> edicts)
        {
            this.link = link;
            this.player = player;
            this.memberCount = memberCount;
            this.marketRounds = marketRounds;
            this.edictRounds = edictRounds;
            this.edicts = edicts;
            pieces = player.Pieces.OrderBy(piece => piece.Id, StringComparer.Ordinal).ToList();
            castles = new CastleSnapshot[memberCount];
            seen = new CastleSnapshot[memberCount];
            golds = new int[memberCount];
            link.OnRequested += HandleRequest;
            link.OnBroadcast += Apply;
            link.OnLeft += HandleLeft;
            link.OnRelinked += HandleRelinked;
            link.OnFrameRequested += HandleFrame;
            link.OnFrame += ReceiveFrame;
        }

        /// <summary>방장이 빈자리를 봇으로 채워 시작한다.</summary>
        /// <param name="guests">대기실에 모인 사람</param>
        public void Begin(IReadOnlyList<RoomGuest> guests)
        {
            isReturning = false;
            List<FactionData> free = player.Factions.Where(faction => guests.All(guest => guest.faction != faction.Faction)).ToList();
            if (free.Count == 0) free.AddRange(player.Factions);
            Shuffle(free);
            RoomMessage start = new RoomMessage { kind = ERoomMessage.Start, value = random.Next() };
            start.guests.AddRange(guests);
            for (int i = 0; start.guests.Count < memberCount; i++)
            {
                FactionData faction = free[i % free.Count];
                start.guests.Add(new RoomGuest { name = $"{faction.DisplayName} 봇", faction = faction.Faction, isBot = true });
            }
            Publish(start);
            OpenRound();
        }

        /// <summary>확정된 사람으로 방을 채운다, 내가 빠졌으면 시작하지 않는다.</summary>
        /// <param name="start">시작 메시지</param>
        private void Fill(RoomMessage start)
        {
            if (IsStarted) return;
            IsMissed = !start.guests.Exists(guest => !guest.isBot && guest.playerId == link.PlayerId);
            if (IsMissed) return;
            seed = start.value;
            hostIndex = start.guests.FindIndex(guest => !guest.isBot && guest.clientId == HOST_ID);
            foreach (RoomGuest guest in start.guests)
            {
                bool isMine = !guest.isBot && guest.playerId == link.PlayerId;
                OnlineMember member = new OnlineMember(isMine ? player : CreateContext(guest), guest);
                if (isMine) player.PlayerName = guest.name;
                members.Add(member);
                if (isMine) Player = member;
            }
            OnStarted?.Invoke();
            OnChanged?.Invoke();
        }

        /// <summary>남의 판 묶음을 만든다, 누구든 방장이 될 수 있어 봇이 쓸 덱과 상점까지 갖춘다.</summary>
        /// <param name="guest">소개</param>
        /// <returns>판 묶음</returns>
        private RunContext CreateContext(RoomGuest guest)
        {
            RunContext context = new RunContext
            {
                PlayerName = guest.name,
                Faction = guest.faction,
                Factions = player.Factions,
                Map = player.Map,
                Pieces = player.Pieces,
                CastleData = player.CastleData,
                Layout = player.CastleData.CreateLayout(new EffectBank()),
                Wallet = new CurrencyContainer()
            };
            context.Deck = new RunDeck(player.Pieces, player.Map);
            context.Shop = new RunShop(context.Deck, context.Wallet, context.Layout);
            IReadOnlyList<PieceData> starters = context.Deck.Begin(player.FactionOf(guest.faction));
            if (guest.isBot) context.Layout.Reset(starters);
            return context;
        }

        #endregion

        #region 내가 하는 일

        /// <summary>아직 없는 칙령에서 자기 종족 것을 먼저 하나 넣고 나머지는 공용으로 채운다.</summary>
        /// <param name="member">고를 사람</param>
        /// <returns>후보</returns>
        public List<EdictData> DrawEdicts(OnlineMember member)
        {
            List<EdictData> own = edicts.Where(edict => edict.Faction == member.Context.Faction && !member.Edicts.Contains(edict)).ToList();
            List<EdictData> common = edicts.Where(edict => edict.Faction == EFaction.Common && !member.Edicts.Contains(edict)).ToList();
            Shuffle(own);
            Shuffle(common);
            return own.Take(1).Concat(common).Take(EDICT_CHOICES).ToList();
        }

        /// <summary>고른 칙령을 낸다.</summary>
        /// <param name="edict">칙령</param>
        public void PickEdict(EdictData edict)
        {
            Request(new RoomMessage { kind = ERoomMessage.Edict, text = edict.name });
        }

        /// <summary>시장에서 고른 칸을 낸다.</summary>
        /// <param name="index">칸 번호</param>
        public void PickMarket(int index)
        {
            Request(new RoomMessage { kind = ERoomMessage.MarketPick, value = index });
        }

        /// <summary>시장에 남은 가장 비싼 칸을 찾는다.</summary>
        /// <returns>칸 번호</returns>
        public int FindBestOffer()
        {
            int best = -1;
            for (int i = 0; i < Market.Offers.Count; i++) if (Market.TakerOf(i) == null && (best < 0 || Market.Offers[i].Price > Market.Offers[best].Price)) best = i;
            return best;
        }

        /// <summary>짓는 중인 내 배치를 구경하는 사람들에게 보낸다.</summary>
        /// <param name="castle">배치</param>
        public void ShareCastle(CastleSnapshot castle)
        {
            link.Send(new RoomMessage { kind = ERoomMessage.Build, text = JsonUtility.ToJson(castle) });
        }

        /// <summary>이번 판의 내 배치를 낸다.</summary>
        /// <param name="castle">배치</param>
        /// <param name="gold">지금 가진 골드</param>
        public void SubmitCastle(CastleSnapshot castle, int gold)
        {
            Request(new RoomMessage { kind = ERoomMessage.Castle, value = gold, text = JsonUtility.ToJson(castle) });
        }

        /// <summary>낸 배치를 거둔다 (매칭을 취소할 때).</summary>
        public void WithdrawCastle()
        {
            Request(new RoomMessage { kind = ERoomMessage.Withdraw });
        }

        /// <summary>내가 계산한 대결의 결과를 낸다, 계산하는 사람이 아니면 받아들여지지 않는다.</summary>
        /// <param name="outcome">내 결과</param>
        /// <param name="report">상대가 바뀐 골드와 준 피해</param>
        public void SendResult(EDuelOutcome outcome, IReadOnlyList<int> report)
        {
            RoomMessage result = new RoomMessage { kind = ERoomMessage.Result, value = (int)outcome };
            result.numbers.AddRange(report);
            Request(result);
        }

        /// <summary>내가 계산하는 대결을 볼 사람이 있을 수 있는지, 방장이 아니면 알 수 없어 늘 보낸다.</summary>
        /// <returns>장면을 보내야 하는지</returns>
        public bool NeedsFrames()
        {
            return !link.IsHost || FindAudience(FindMatch(Player)).Count > 0;
        }

        /// <summary>내가 계산한 대결의 장면을 보낸다.</summary>
        /// <param name="frame">장면</param>
        public void SendFrame(DuelFrame frame)
        {
            frame.Match = (byte)IndexOf(FindMatch(Player));
            link.SendFrame(frame.Write());
        }

        /// <summary>구경할 대진을 알린다, 그 대결의 장면이 오기 시작한다.</summary>
        /// <param name="match">대진, 그만 보면 null</param>
        public void Watch(OnlineMatch match)
        {
            lastWatch = new RoomMessage { kind = ERoomMessage.Watch, value = match != null ? IndexOf(match) : -1 };
            link.Send(lastWatch);
        }

        /// <summary>결과를 다 봤다고 알린다.</summary>
        public void SetReady()
        {
            Request(new RoomMessage { kind = ERoomMessage.Ready });
        }

        /// <summary>방장에게 내고, 방장이 바뀌면 다시 낼 수 있게 적어 둔다.</summary>
        /// <param name="message">요청</param>
        private void Request(RoomMessage message)
        {
            lastRequest = message;
            link.Send(message);
        }

        #endregion

        #region 뿌린 메시지 적용

        /// <summary>방장이 뿌린 메시지를 적용한다.</summary>
        /// <param name="message">메시지</param>
        private void Apply(RoomMessage message)
        {
            if (message.order > 0)
            {
                if (message.order <= order) return;   // 새 방장이 다시 보냈지만 이미 받은 것
                order = message.order;
                history.Add(message);
            }
            if (message.kind == ERoomMessage.Start) Fill(message);
            if (!IsStarted) return;
            switch (message.kind)
            {
                case ERoomMessage.Phase:
                    ApplyPhase((EOnlinePhase)message.value, message.round);
                    break;
                case ERoomMessage.Edict:
                    members[message.member].Edicts.Add(edicts.First(edict => edict.name == message.text));
                    ready.Add(message.member);
                    OnChanged?.Invoke();
                    break;
                case ERoomMessage.MarketPick:
                    clock = 0f;
                    Market.TryPick(message.value);
                    break;
                case ERoomMessage.Castle:
                    castles[message.member] = JsonUtility.FromJson<CastleSnapshot>(message.text);
                    golds[message.member] = message.value;
                    See(message.member, castles[message.member]);
                    break;
                case ERoomMessage.Build:
                    See(message.member, JsonUtility.FromJson<CastleSnapshot>(message.text));
                    break;
                case ERoomMessage.Draw:
                    ApplyDraw(message.numbers);
                    break;
                case ERoomMessage.Pairs:
                    backup = message.bundle;
                    ApplyPairs(message.numbers);
                    break;
                case ERoomMessage.Decided:
                    ApplyDecided(matches[message.member], (EDuelOutcome)message.value, message.numbers);
                    break;
                case ERoomMessage.Standing:
                    backup = message.bundle;
                    ApplyStanding(message.numbers);
                    break;
                case ERoomMessage.Left:
                    OnlineMember left = members[message.member];
                    left.IsBot = true;
                    left.Context.PlayerName += " (봇)";
                    OnChanged?.Invoke();
                    if (left == Player) OnRemoved?.Invoke();
                    break;
                case ERoomMessage.NewHost:
                    hostIndex = message.member;
                    break;
                case ERoomMessage.PrepReady:
                    members[message.member].IsReady = message.value == 1;
                    OnChanged?.Invoke();
                    break;
            }
        }

        /// <summary>새 단계를 열고 지난 단계의 것을 비운다.</summary>
        /// <param name="phase">단계</param>
        /// <param name="round">판 번호</param>
        private void ApplyPhase(EOnlinePhase phase, int round)
        {
            Phase = phase;
            Round = round;
            Decided = null;
            OpponentCastle = null;
            ready.Clear();
            members.ForEach(member => member.IsReady = false);
            Array.Clear(castles, 0, castles.Length);
            if (phase == EOnlinePhase.Market) marketRound = round;
            if (phase == EOnlinePhase.Market) Market = new Market(members.Where(member => member.IsAlive), pieces, player.Map, round, new Random(unchecked(seed + round)));
            OnChanged?.Invoke();
        }

        /// <summary>대진을 적고 내 상대를 찾는다, 다음 판에 되도록 피할 지난 상대도 적는다.</summary>
        /// <param name="numbers">대진마다 홈·원정·복사본 여부</param>
        private void ApplyDraw(List<int> numbers)
        {
            draw = numbers;
            matches.Clear();
            watching.Clear();
            walls.Clear();
            for (int i = 0; i < numbers.Count; i += NUMBERS_PER_MATCH) matches.Add(new OnlineMatch(members[numbers[i]], members[numbers[i + 1]], numbers[i + 2] == 1));
            foreach (OnlineMatch match in matches)
            {
                match.Home.LastOpponent = match.Away;
                if (!match.IsCopy) match.Away.LastOpponent = match.Home;
            }
            OnlineMatch mine = FindMatch(Player);
            Opponent = mine?.Home == Player ? mine.Away : mine?.Home;
        }

        /// <summary>대결을 시작하고 상대 배치를 꺼낸다, 준비 중에 나간 사람이 있을 수 있어 대진을 다시 적는다.</summary>
        /// <param name="numbers">대진마다 홈·원정·복사본 여부</param>
        private void ApplyPairs(List<int> numbers)
        {
            ApplyDraw(numbers);
            Phase = EOnlinePhase.Duel;
            if (Opponent != null) OpponentCastle = castles[members.IndexOf(Opponent)];
            OnChanged?.Invoke();
        }

        /// <summary>대진의 결과를 적고 내 대진이면 내 쪽 결과로 바꾼다.</summary>
        /// <param name="match">대진</param>
        /// <param name="outcome">홈 쪽 결과</param>
        /// <param name="report">상대가 바뀐 골드와 준 피해</param>
        private void ApplyDecided(OnlineMatch match, EDuelOutcome outcome, IReadOnlyList<int> report)
        {
            match.Outcome = outcome;
            match.Report = report;
            if (FindMatch(Player) == match) Decided = match.Home == Player ? outcome : Flip(outcome);
            OnDecided?.Invoke(match);
        }

        /// <summary>모두의 하트와 순위를 맞추고 결과 단계로 넘긴다.</summary>
        /// <param name="numbers">사람마다 하트·순위</param>
        private void ApplyStanding(IReadOnlyList<int> numbers)
        {
            for (int i = 0; i < members.Count; i++)
            {
                while (members[i].Hearts > numbers[i * 2]) members[i].Context.Record.Lose();
                members[i].Rank = numbers[i * 2 + 1];
            }
            ready.Clear();
            Phase = EOnlinePhase.Result;
            OnChanged?.Invoke();
        }

        /// <summary>그 사람이 직접 싸우는 대진을 찾는다 (복사본이 싸우는 것은 아니다).</summary>
        /// <param name="member">방 사람</param>
        /// <returns>대진, 없으면 null</returns>
        public OnlineMatch FindMatch(OnlineMember member)
        {
            return matches.Find(match => match.Home == member || match.Away == member && !match.IsCopy);
        }

        /// <summary>대진의 번호를 찾는다.</summary>
        /// <param name="match">대진</param>
        /// <returns>번호, 이번 판 대진이 아니면 -1</returns>
        public int IndexOf(OnlineMatch match)
        {
            return matches.IndexOf(match);
        }

        /// <summary>받은 장면을 풀어 알린다.</summary>
        /// <param name="bytes">장면</param>
        private void ReceiveFrame(byte[] bytes)
        {
            walls[DuelFrame.MatchOf(bytes)] = DuelFrame.WallsOf(bytes);
            OnFrame?.Invoke(DuelFrame.Read(bytes));
        }

        /// <summary>마지막으로 알려진 그 사람의 배치를 준다.</summary>
        /// <param name="member">방 사람</param>
        /// <returns>배치, 아직 없으면 null</returns>
        public CastleSnapshot CastleOf(OnlineMember member)
        {
            return seen[members.IndexOf(member)];
        }

        /// <summary>그 사람의 알려진 배치를 바꾸고 알린다.</summary>
        /// <param name="index">자리 번호</param>
        /// <param name="castle">배치</param>
        private void See(int index, CastleSnapshot castle)
        {
            seen[index] = castle;
            OnCastleChanged?.Invoke(members[index]);
        }

        /// <summary>상대 쪽에서 본 결과로 바꾼다.</summary>
        /// <param name="outcome">한쪽 결과</param>
        /// <returns>반대쪽 결과</returns>
        private static EDuelOutcome Flip(EDuelOutcome outcome)
        {
            if (outcome == EDuelOutcome.Draw) return EDuelOutcome.Draw;
            return outcome == EDuelOutcome.Win ? EDuelOutcome.Lose : EDuelOutcome.Win;
        }

        #endregion

        #region 방장: 요청과 단계

        /// <summary>순번을 붙여 모두에게 뿌린다, 새 방장이 놓친 사람에게 다시 보낼 수 있다.</summary>
        /// <param name="message">메시지</param>
        private void Publish(RoomMessage message)
        {
            message.order = order + 1;
            link.Broadcast(message);
        }

        /// <summary>참가자의 요청을 지금 단계에 맞을 때만 받아들인다.</summary>
        /// <param name="sender">보낸 사람</param>
        /// <param name="message">요청</param>
        private void HandleRequest(ulong sender, RoomMessage message)
        {
            if (message.kind == ERoomMessage.Rejoin)
            {
                Return(sender, message);
                return;
            }
            if (isReturning)
            {
                waitings.Add((sender, message));
                return;
            }
            int index = members.FindIndex(member => !member.IsBot && member.ClientId == sender);
            if (index < 0 || !members[index].IsAlive) return;
            switch (message.kind)
            {
                case ERoomMessage.Edict:
                    if (Phase != EOnlinePhase.Edict || ready.Contains(index)) return;
                    Publish(new RoomMessage { kind = ERoomMessage.Edict, member = index, text = message.text });
                    break;
                case ERoomMessage.MarketPick:
                    if (Phase != EOnlinePhase.Market || Market.Current != members[index] || Market.TakerOf(message.value) != null) return;
                    Publish(new RoomMessage { kind = ERoomMessage.MarketPick, value = message.value });
                    break;
                case ERoomMessage.Build:
                    if (Phase == EOnlinePhase.Prep) link.Broadcast(new RoomMessage { kind = ERoomMessage.Build, member = index, text = message.text });
                    return;
                case ERoomMessage.Castle:
                    if (Phase != EOnlinePhase.Prep) return;
                    castles[index] = JsonUtility.FromJson<CastleSnapshot>(message.text);
                    golds[index] = message.value;
                    ready.Add(index);
                    ShowPrepReady(index, true);
                    break;
                case ERoomMessage.Withdraw:
                    if (Phase != EOnlinePhase.Prep) return;
                    ready.Remove(index);
                    ShowPrepReady(index, false);
                    break;
                case ERoomMessage.Watch:
                    watching[index] = message.value;
                    return;
                case ERoomMessage.Result:
                    OnlineMatch match = FindMatch(members[index]);
                    if (Phase != EOnlinePhase.Duel || match.Runner != members[index]) return;   // 싸움을 계산한 사람의 결과만 받는다
                    EDuelOutcome outcome = (EDuelOutcome)message.value;
                    Decide(match, match.Home == members[index] ? outcome : Flip(outcome), message.numbers);
                    break;
                case ERoomMessage.Ready:
                    if (Phase == EOnlinePhase.Result) ready.Add(index);
                    break;
            }
            CheckReady();
        }

        /// <summary>대결 준비를 켜거나 끈 것을 모두에게 보인다.</summary>
        /// <param name="index">자리 번호</param>
        /// <param name="isReady">준비를 마쳤는지</param>
        private void ShowPrepReady(int index, bool isReady)
        {
            link.Broadcast(new RoomMessage { kind = ERoomMessage.PrepReady, member = index, value = isReady ? 1 : 0 });
        }

        /// <summary>대결을 계산하는 사람이 보낸 장면을 그 대결을 보는 사람에게만 전한다.</summary>
        /// <param name="sender">보낸 사람</param>
        /// <param name="bytes">장면</param>
        private void HandleFrame(ulong sender, byte[] bytes)
        {
            int index = DuelFrame.MatchOf(bytes);
            if (Phase != EOnlinePhase.Duel || index >= matches.Count) return;
            OnlineMatch match = matches[index];
            if (match.Runner == null || match.Runner.ClientId != sender || match.Outcome.HasValue) return;
            walls[index] = DuelFrame.WallsOf(bytes);
            List<ulong> audience = FindAudience(match);
            if (audience.Remove(link.LocalId)) ReceiveFrame(bytes);
            link.RelayFrame(bytes, audience);
        }

        /// <summary>그 대결을 계산하지 않고 보는 사람을 모은다: 맞붙은 상대와 구경하는 사람이다.</summary>
        /// <param name="match">대진</param>
        /// <returns>접속 번호</returns>
        private List<ulong> FindAudience(OnlineMatch match)
        {
            List<ulong> audience = new List<ulong>();
            int number = IndexOf(match);
            for (int i = 0; i < members.Count; i++)
            {
                bool isRival = members[i] == match.Rival && !match.IsCopy;
                bool isWatching = watching.TryGetValue(i, out int watched) && watched == number;
                if (!members[i].IsBot && members[i] != match.Runner && (isRival || isWatching)) audience.Add(members[i].ClientId);
            }
            return audience;
        }

        /// <summary>게임 중에 나간 사람을 봇이 이어받는다, 이어받는 중이면 돌아오지 않은 것으로 되돌린다.</summary>
        /// <param name="clientId">나간 사람</param>
        private void HandleLeft(ulong clientId)
        {
            if (isReturning)
            {
                foreach (string playerId in returned.Keys.Where(key => returned[key] == clientId).ToList()) returned.Remove(playerId);
                return;
            }
            int index = members.FindIndex(member => !member.IsBot && member.ClientId == clientId);
            if (index >= 0) Replace(index);
        }

        /// <summary>그 자리를 봇이 이어받는다, 그 사람이 계산하던 대결은 그 순간 성벽이 더 남은 쪽이 이긴다.</summary>
        /// <param name="index">자리 번호</param>
        private void Replace(int index)
        {
            Publish(new RoomMessage { kind = ERoomMessage.Left, member = index });
            if (!members[index].IsAlive) return;
            if (Phase == EOnlinePhase.Edict && !ready.Contains(index)) PickEdictFor(index);
            if (Phase == EOnlinePhase.Prep) castles[index] = null;   // 봇이 이어받아 새로 짓는다
            OnlineMatch stopped = Phase == EOnlinePhase.Duel ? matches.Find(match => match.Runner == members[index]) : null;
            if (stopped != null) Decide(stopped, Judge(stopped));
            CheckReady();
        }

        /// <summary>단계를 열어 알리고 봇이 할 일을 한다.</summary>
        /// <param name="phase">단계</param>
        private void OpenPhase(EOnlinePhase phase)
        {
            clock = 0f;
            Publish(new RoomMessage { kind = ERoomMessage.Phase, value = (int)phase, round = Round });
            if (phase == EOnlinePhase.Edict) PickBotEdicts();
        }

        /// <summary>아직 고르지 않은 봇의 칙령을 모두 고른다.</summary>
        private void PickBotEdicts()
        {
            for (int i = 0; i < members.Count; i++) if (members[i].IsBot && members[i].IsAlive && !ready.Contains(i)) PickEdictFor(i);
        }

        /// <summary>겨루는 사람이 모두 마쳤으면 다음으로 넘긴다.</summary>
        private void CheckReady()
        {
            bool isAnyone = false;
            for (int i = 0; i < members.Count; i++)
            {
                if (!members[i].IsPlaying) continue;
                isAnyone = true;
                if (!ready.Contains(i)) return;
            }
            if (!isAnyone) return;
            if (Phase == EOnlinePhase.Edict) OpenPhase(EOnlinePhase.Prep);
            else if (Phase == EOnlinePhase.Prep) StartDuel();
            else if (Phase == EOnlinePhase.Result) OpenNextRound();
        }

        /// <summary>다음 판으로 넘긴다.</summary>
        private void OpenNextRound()
        {
            Round++;
            OpenRound();
        }

        /// <summary>이번 판의 대진을 먼저 알리고 칙령·시장·준비 가운데 맞는 단계로 연다.</summary>
        private void OpenRound()
        {
            Draw();
            if (edictRounds.Contains(Round)) OpenPhase(EOnlinePhase.Edict);
            else if (marketRounds.Contains(Round)) OpenPhase(EOnlinePhase.Market);
            else OpenPhase(EOnlinePhase.Prep);
        }

        /// <summary>방장이 시간에 따라 봇의 할 일을 진행한다: 시장 차례, 성 짓기, 봇끼리의 대결.</summary>
        /// <param name="deltaTime">흐른 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (!link.IsHost) return;
            if (isReturning)
            {
                returnLeft -= deltaTime;
                if (returnLeft <= 0f) TakeOver();
                return;
            }
            if (!IsStarted) return;
            clock += deltaTime;
            if (Phase == EOnlinePhase.Market) TickMarket();
            else if (Phase == EOnlinePhase.Prep) TickBuild();
            else if (Phase == EOnlinePhase.Duel && clock >= botSeconds) DecideWithoutPeople();
        }

        /// <summary>시장에서 봇의 차례를 진행하고, 다 골랐으면 준비를 연다.</summary>
        private void TickMarket()
        {
            if (Market.Current == null)
            {
                if (clock >= CLOSE_DELAY) OpenPhase(EOnlinePhase.Prep);
                return;
            }
            OnlineMember current = (OnlineMember)Market.Current;
            if (current.IsBot && clock >= BOT_DELAY) Publish(new RoomMessage { kind = ERoomMessage.MarketPick, value = FindBestOffer() });
        }

        /// <summary>간격마다 아직 짓지 않은 봇 한 명이 성을 짓는다.</summary>
        private void TickBuild()
        {
            if (clock < BUILD_DELAY) return;
            clock = 0f;
            int next = members.FindIndex(member => member.IsBot && member.IsAlive && castles[members.IndexOf(member)] == null);
            if (next >= 0) BuildBot(next);
        }

        /// <summary>봇이 성을 짓고 구경하는 사람들에게 보낸다.</summary>
        /// <param name="index">자리 번호</param>
        private void BuildBot(int index)
        {
            castles[index] = PrepareBot(members[index]);
            link.Broadcast(new RoomMessage { kind = ERoomMessage.Build, member = index, text = JsonUtility.ToJson(castles[index]) });
        }

        /// <summary>봇의 칙령을 무작위로 골라 준다.</summary>
        /// <param name="index">자리 번호</param>
        private void PickEdictFor(int index)
        {
            List<EdictData> choices = DrawEdicts(members[index]);
            Publish(new RoomMessage { kind = ERoomMessage.Edict, member = index, text = choices[random.Next(choices.Count)].name });
        }

        #endregion

        #region 방장: 대진

        /// <summary>이번 판의 대진을 뽑아 뿌린다.</summary>
        private void Draw()
        {
            List<int> alive = Enumerable.Range(0, members.Count).Where(i => members[i].IsAlive).ToList();
            Publish(new RoomMessage { kind = ERoomMessage.Draw, numbers = DrawPairs(alive) });
        }

        /// <summary>아직 짓지 않은 봇이 마저 짓게 하고, 모두의 배치를 뿌려 뽑아 둔 대진으로 대결을 시작한다.</summary>
        private void StartDuel()
        {
            for (int i = 0; i < members.Count; i++)
            {
                if (!members[i].IsAlive) continue;
                if (members[i].IsBot && castles[i] == null) BuildBot(i);
                else if (!members[i].IsBot && members[i] != Player) Rebuild(members[i], castles[i]);
                castles[i].Name = members[i].Name;
                if (members[i].IsBot) golds[i] = (int)members[i].Context.Wallet.Get(ECurrencyType.Gold);
                Publish(new RoomMessage { kind = ERoomMessage.Castle, member = i, value = golds[i], text = JsonUtility.ToJson(castles[i]) });
            }
            clock = 0f;
            RollBotDuel();
            Publish(new RoomMessage { kind = ERoomMessage.Pairs, numbers = draw, bundle = CreateBackup() });
        }

        /// <summary>봇끼리의 대결이 끝날 시간을 정한다.</summary>
        private void RollBotDuel()
        {
            botSeconds = Mathf.Lerp(MIN_BOT_DUEL, MAX_BOT_DUEL, (float)random.NextDouble());
        }

        /// <summary>둘씩 짝짓는다, 되도록 지난 상대를 피하고 한 명이 남으면 다른 사람의 복사본과 붙인다.</summary>
        /// <param name="alive">살아 있는 자리 번호</param>
        /// <returns>대진마다 홈·원정·복사본 여부</returns>
        private List<int> DrawPairs(List<int> alive)
        {
            List<int> numbers = new List<int>();
            for (int tries = 0; tries < PAIR_TRIES; tries++)
            {
                Shuffle(alive);
                numbers.Clear();
                bool isRepeated = false;
                for (int i = 0; i < alive.Count; i += 2)
                {
                    bool isCopy = i + 1 == alive.Count;
                    int away = isCopy ? alive[random.Next(alive.Count - 1)] : alive[i + 1];
                    numbers.AddRange(new[] { alive[i], away, isCopy ? 1 : 0 });
                    isRepeated |= members[alive[i]].LastOpponent == members[away];
                }
                if (!isRepeated) break;
            }
            return numbers;
        }

        /// <summary>봇이 골드를 받고 땅을 넓히고 기물을 사서 놓는다.</summary>
        /// <param name="member">봇</param>
        /// <returns>완성한 배치</returns>
        private CastleSnapshot PrepareBot(OnlineMember member)
        {
            RunContext context = member.Context;
            while (context.Record.Round < Round) context.Record.NextRound();
            context.Wallet.Add(ECurrencyType.Gold, context.Map.Gold(Round) + context.PartGold);
            if (PrepState.IsLandRound(Round)) context.Layout.GrowLand();
            context.Shop.Roll(Round);
            bot ??= CreateBot();
            bot.PlayPrep(context, new PrepLog(context.Shop.Gold));
            CastleSnapshot castle = new CastleSnapshot { Name = member.Name, Faction = context.Faction, Round = Round };
            castle.Capture(context.Layout);
            return castle;
        }

        /// <summary>기물 값으로 판단하는 봇을 만든다.</summary>
        /// <returns>봇</returns>
        private IRunBot CreateBot()
        {
            ScoreWeights weights = ScoreWeights.Default;
            return new ScoreBot(new BoardEval(PieceValues.FromPrices(player.Pieces), weights, player.Map.Fusions), weights);
        }

        /// <summary>참가자가 낸 배치를 방장 쪽 조립판에 옮긴다 (나가면 봇이 여기서 이어받는다).</summary>
        /// <param name="member">참가자</param>
        /// <param name="castle">낸 배치</param>
        private void Rebuild(OnlineMember member, CastleSnapshot castle)
        {
            member.Context.Layout.Reset(Array.Empty<PieceData>());
            castle.Restore(member.Context.Layout, player.Pieces);
        }

        #endregion

        #region 방장: 결과와 순위

        /// <summary>계산하는 사람이 없는 대진은 놓인 기물 값의 비율로 승자를 뽑는다.</summary>
        private void DecideWithoutPeople()
        {
            foreach (OnlineMatch match in matches.ToList())
            {
                if (match.Runner == null) Decide(match, Estimate(match));
            }
        }

        /// <summary>대진의 결과를 처음 한 번만 확정해 뿌리고, 모두 정해졌으면 하트와 순위를 매긴다.</summary>
        /// <param name="match">대진</param>
        /// <param name="outcome">홈 쪽 결과</param>
        /// <param name="report">상대가 바뀐 골드와 준 피해, 싸우지 않았으면 null</param>
        private void Decide(OnlineMatch match, EDuelOutcome outcome, List<int> report = null)
        {
            if (match.Outcome.HasValue) return;
            RoomMessage decided = new RoomMessage { kind = ERoomMessage.Decided, member = matches.IndexOf(match), value = (int)outcome };
            if (report != null) decided.numbers.AddRange(report);
            PayRivalBot(match, decided.numbers);
            Publish(decided);
            if (matches.TrueForAll(other => other.Outcome.HasValue)) Settle();
        }

        /// <summary>계산하는 사람과 싸운 봇이 대결에서 얻거나 쓴 골드를 준다.</summary>
        /// <param name="match">대진</param>
        /// <param name="report">상대가 바뀐 골드와 준 피해</param>
        private static void PayRivalBot(OnlineMatch match, IReadOnlyList<int> report)
        {
            if (match.Rival.IsBot && !match.IsCopy) DuelReport.ApplyGold(report, match.Rival.Context.Wallet);
        }

        /// <summary>계산하던 사람이 나간 대결은 마지막으로 본 성벽이 더 남은 쪽이 이긴다, 아직 본 장면이 없으면 기물 값으로 뽑는다.</summary>
        /// <param name="match">대진</param>
        /// <returns>홈 쪽 결과</returns>
        private EDuelOutcome Judge(OnlineMatch match)
        {
            if (!walls.TryGetValue(IndexOf(match), out (float left, float right) wall)) return Estimate(match);
            EDuelOutcome runner = EDuelOutcome.Draw;
            if (wall.left != wall.right) runner = wall.left > wall.right ? EDuelOutcome.Win : EDuelOutcome.Lose;
            return match.Runner == match.Home ? runner : Flip(runner);
        }

        /// <summary>놓인 기물 값의 비율로 승자를 뽑는다.</summary>
        /// <param name="match">대진</param>
        /// <returns>홈 쪽 결과</returns>
        private EDuelOutcome Estimate(OnlineMatch match)
        {
            double home = GetWorth(match.Home);
            double total = home + GetWorth(match.Away);
            double chance = total > 0d ? home / total : 0.5d;
            return random.NextDouble() < chance ? EDuelOutcome.Win : EDuelOutcome.Lose;
        }

        /// <summary>성에 놓인 기물 값을 모두 더한다.</summary>
        /// <param name="member">방 사람</param>
        /// <returns>골드</returns>
        private static double GetWorth(OnlineMember member)
        {
            return member.Context.Layout.Placed.Sum(part => (double)part.Data.Price);
        }

        /// <summary>진 사람의 하트를 빼고 순위를 정해 뿌린다.</summary>
        private void Settle()
        {
            foreach (OnlineMatch match in matches)
            {
                EDuelOutcome home = match.Outcome.Value;
                SettleMember(match.Home, home);
                if (!match.IsCopy) SettleMember(match.Away, Flip(home));
            }
            int alive = members.Count(member => member.IsAlive);
            RoomMessage standing = new RoomMessage { kind = ERoomMessage.Standing };
            foreach (OnlineMember member in members)
            {
                int rank = member.Rank;
                if (!member.IsAlive && rank == 0) rank = alive + 1;
                else if (member.IsAlive && alive == 1) rank = 1;
                standing.numbers.Add(member.Hearts);
                standing.numbers.Add(rank);
            }
            standing.bundle = CreateBackup();
            Publish(standing);
        }

        /// <summary>지면 하트를 빼고, 봇이면 골드를 주고 기물을 키우고 합친다 (사람 몫은 자기 결과 상태가 한다).</summary>
        /// <param name="member">방 사람</param>
        /// <param name="outcome">그 사람의 결과</param>
        private static void SettleMember(OnlineMember member, EDuelOutcome outcome)
        {
            RunContext context = member.Context;
            if (outcome == EDuelOutcome.Lose) context.Record.Lose();
            if (!member.IsBot) return;
            context.PartGold = context.Layout.GetRoundGold(outcome == EDuelOutcome.Win);
            if (outcome == EDuelOutcome.Lose) context.Wallet.Add(ECurrencyType.Gold, context.Map.LoseGold);
            context.Layout.Grow();
            context.Layout.Evolve(context.Map.Fusions);
        }

        #endregion

        #region 방장이 바뀔 때

        /// <summary>봇의 골드·성·덱을 담는다, 새 방장이 여기서 이어간다.</summary>
        /// <returns>자리마다 하나, 사람이거나 탈락했으면 빈 글</returns>
        private List<string> CreateBackup()
        {
            return members.ConvertAll(member => member.IsBot && member.IsAlive ? JsonUtility.ToJson(new RunSave(member.Context, false, null, null)) : string.Empty);
        }

        /// <summary>새 방장과 이어지면 나를 다시 알리고 마지막으로 낸 것을 다시 낸다, 내가 새 방장이면 남은 사람을 기다린다.</summary>
        private void HandleRelinked()
        {
            isReturning = link.IsHost;
            returnLeft = RETURN_LIMIT;
            oldestOrder = order;
            returned.Clear();
            waitings.Clear();
            RoomMessage rejoin = new RoomMessage { kind = ERoomMessage.Rejoin, value = order, text = link.PlayerId };
            rejoin.bundle.AddRange(history.Skip(history.Count - RECENT_COUNT).Select(message => JsonUtility.ToJson(message)));
            foreach (KeyValuePair<int, (float left, float right)> wall in walls) rejoin.numbers.AddRange(new[] { wall.Key, Mathf.RoundToInt(wall.Value.left), Mathf.RoundToInt(wall.Value.right) });
            link.Send(rejoin);
            if (lastRequest != null) link.Send(lastRequest);
            if (lastWatch != null) link.Send(lastWatch);
        }

        /// <summary>돌아온 사람을 적고 내가 놓친 메시지가 있으면 받아 적용한다, 모두 돌아오면 이어받는다.</summary>
        /// <param name="sender">새 접속 번호</param>
        /// <param name="rejoin">돌아온 사람이 보낸 것</param>
        private void Return(ulong sender, RoomMessage rejoin)
        {
            if (!isReturning)
            {
                Resend(rejoin.value);   // 이미 이어받은 뒤라 봇이 자리를 대신한 것까지 알린다
                return;
            }
            foreach (string json in rejoin.bundle)
            {
                RoomMessage past = JsonUtility.FromJson<RoomMessage>(json);
                if (past.order == order + 1) Apply(past);
            }
            if (rejoin.value == order)
            {
                for (int i = 0; i < rejoin.numbers.Count; i += NUMBERS_PER_WALL) walls.TryAdd(rejoin.numbers[i], (rejoin.numbers[i + 1], rejoin.numbers[i + 2]));
            }
            oldestOrder = Mathf.Min(oldestOrder, rejoin.value);
            returned[rejoin.text] = sender;
            bool isEveryone = members.TrueForAll(member => member.IsBot || members[hostIndex] == member || returned.ContainsKey(member.PlayerId));
            if (IsStarted && isEveryone) TakeOver();
        }

        /// <summary>그 순번 뒤의 메시지를 다시 뿌린다, 이미 받은 사람은 무시한다.</summary>
        /// <param name="last">마지막으로 받은 순번</param>
        private void Resend(int last)
        {
            foreach (RoomMessage message in history.Where(message => message.order > last).ToList()) link.Broadcast(message);
        }

        /// <summary>새 방장이 하던 단계를 그대로 이어간다: 뒤처진 사람을 맞추고, 봇을 되살리고, 돌아오지 않은 자리는 봇이 맡는다.</summary>
        private void TakeOver()
        {
            isReturning = false;
            if (!IsStarted) return;   // 대기실은 WaitingRoom이 이어받는다
            Resend(oldestOrder);
            foreach (OnlineMember member in members) member.ClientId = returned.TryGetValue(member.PlayerId, out ulong clientId) ? clientId : AWAY_ID;
            Publish(new RoomMessage { kind = ERoomMessage.NewHost, member = members.IndexOf(Player) });
            RestoreMembers();
            clock = 0f;
            RollBotDuel();
            for (int i = 0; i < members.Count; i++) if (!members[i].IsBot && members[i].ClientId == AWAY_ID) Replace(i);
            foreach ((ulong sender, RoomMessage message) in waitings.ToList()) HandleRequest(sender, message);
            waitings.Clear();
            ResumePhase();
        }

        /// <summary>봇은 예비본으로, 사람은 마지막으로 본 성으로 판 묶음을 맞춘다 (사람이 나가면 봇이 여기서 이어받는다).</summary>
        private void RestoreMembers()
        {
            bool isMarketPicked = marketRound == Round && Phase < EOnlinePhase.Duel;   // 예비본을 뜬 뒤에 시장에서 받은 기물이 있는지
            for (int i = 0; i < members.Count; i++)
            {
                OnlineMember member = members[i];
                if (member == Player || !member.IsAlive) continue;
                if (i < backup.Count && backup[i] != string.Empty) RestoreBot(member.Context, backup[i]);
                else if (member.PlayerId != string.Empty && seen[i] != null) Rebuild(member, seen[i]);
                else continue;
                if (!isMarketPicked) continue;
                for (int offer = 0; offer < Market.Offers.Count; offer++) if (Market.TakerOf(offer) == member) member.Context.Layout.AddToStorage(Market.Offers[offer]);
            }
            foreach (OnlineMatch match in matches)
            {
                if (Phase == EOnlinePhase.Duel && match.Outcome.HasValue) PayRivalBot(match, match.Report);   // 예비본을 뜬 뒤에 끝난 대결
            }
        }

        /// <summary>봇의 판 묶음을 예비본으로 되돌린다.</summary>
        /// <param name="context">봇의 판 묶음</param>
        /// <param name="saved">예비본</param>
        private static void RestoreBot(RunContext context, string saved)
        {
            context.Wallet.TrySpend(ECurrencyType.Gold, context.Wallet.Get(ECurrencyType.Gold));
            JsonUtility.FromJson<RunSave>(saved).Restore(context);
        }

        /// <summary>옛 방장이 하다 만 것부터 이어간다.</summary>
        private void ResumePhase()
        {
            if (Phase == EOnlinePhase.Waiting) OpenRound();
            else if (Phase == EOnlinePhase.Duel && matches.TrueForAll(match => match.Outcome.HasValue)) Settle();
            else if (Phase == EOnlinePhase.Edict) PickBotEdicts();
            CheckReady();
        }

        #endregion

        /// <summary>목록을 무작위로 섞는다.</summary>
        /// <param name="items">섞을 목록</param>
        private void Shuffle<T>(List<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (items[i], items[other]) = (items[other], items[i]);
            }
        }
    }
}
