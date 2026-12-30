using System;
using System.Collections.Generic;
using System.Linq;
using CastleSystem;
using Currencies;
using RunStates;
using Sim;
using UnityEngine;
using Random = System.Random;

namespace RunSystem
{
    // 방에 있는 한 명: 자기 판 묶음(성·상점·골드·하트)과 순위
    public class LobbyMember
    {
        public RunContext Context { get; }
        public string Name => Context.PlayerName;
        public int Hearts => Context.Record.Hearts;
        public bool IsAlive => Hearts > 0;
        public int Rank { get; set; }   // 정해진 순위, 아직 겨루는 중이면 0

        public List<EdictData> Edicts { get; } = new List<EdictData>();   // 고른 칙령
        public IReadOnlyList<TriggerAbility> Traits => Edicts.SelectMany(edict => edict.Abilities).ToList();   // 대결 내내 걸리는 능력

        public LobbyMember LastOpponent { get; set; }   // 지난 판 상대, 연달아 만나지 않게 한다

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">이 사람의 판 묶음</param>
        public LobbyMember(RunContext context)
        {
            Context = context;
        }
    }

    // 여럿이 겨루는 방: 봇의 준비, 판마다의 대진, 하트와 순위를 맡는다
    public class Lobby
    {
        // 대진 하나, 복사본이면 원정 쪽 주인은 하트를 잃지 않는다
        private struct Match
        {
            public LobbyMember Home;
            public LobbyMember Away;
            public bool IsCopy;
        }

        private const int PAIR_TRIES = 10;   // 지난 상대를 피하려고 다시 섞는 최대 횟수
        private static readonly Vector2Int[] ExpandSides = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };   // 봇이 땅을 넓히는 순서

        private readonly Random random;
        private readonly List<LobbyMember> members = new List<LobbyMember>();
        public IReadOnlyList<LobbyMember> Members => members;
        public LobbyMember Player { get; }
        public LobbyMember Opponent { get; private set; }   // 이번 판 내 상대

        private readonly IRunBot bot;

        private readonly List<Match> matches = new List<Match>();
        private int pairedRound;   // 대진을 짠 판 번호

        private readonly IReadOnlyList<int> marketRounds;   // 준비 전에 공동 시장이 열리는 판

        private const int EDICT_CHOICES = 3;   // 칙령 후보 수
        private readonly IReadOnlyList<int> edictRounds;   // 준비 전에 칙령을 고르는 판
        private readonly IReadOnlyList<EdictData> edicts;   // 칙령 전체

        public int AliveCount => members.FindAll(member => member.IsAlive).Count;
        public bool IsOver => Player.Rank > 0;

        public event Action OnChanged;   // 하트나 순위가 바뀜

        #region 방 만들기

        /// <summary>플레이어와 종족이 서로 다른 봇으로 방을 채운다.</summary>
        /// <param name="player">플레이어 판 묶음</param>
        /// <param name="memberCount">방 인원 (나 포함)</param>
        /// <param name="marketRounds">공동 시장이 열리는 판</param>
        /// <param name="edictRounds">칙령을 고르는 판</param>
        /// <param name="edicts">칙령 전체</param>
        /// <param name="seed">난수 씨앗</param>
        public Lobby(RunContext player, int memberCount, IReadOnlyList<int> marketRounds, IReadOnlyList<int> edictRounds, IReadOnlyList<EdictData> edicts, int seed)
        {
            this.edictRounds = edictRounds;
            this.edicts = edicts;
            this.marketRounds = marketRounds;
            random = new Random(seed);
            Player = new LobbyMember(player);
            members.Add(Player);
            ScoreWeights weights = ScoreWeights.Default;
            bot = new ScoreBot(new BoardEval(PieceValues.FromPrices(player.Pieces), weights, player.Map.Fusions), weights);
            List<FactionData> factions = new List<FactionData>(player.Factions);
            Shuffle(factions);
            for (int i = 0; i < memberCount - 1; i++) members.Add(CreateBot(player, factions[i % factions.Count]));
        }

        /// <summary>시작 기물을 가진 봇 한 명을 만든다.</summary>
        /// <param name="player">데이터를 함께 쓸 플레이어 판 묶음</param>
        /// <param name="faction">봇 종족</param>
        /// <returns>봇</returns>
        private static LobbyMember CreateBot(RunContext player, FactionData faction)
        {
            RunContext context = new RunContext
            {
                PlayerName = $"{faction.DisplayName} 봇",
                Faction = faction.Faction,
                Factions = player.Factions,
                Map = player.Map,
                Pieces = player.Pieces,
                CastleData = player.CastleData,
                Deck = new RunDeck(player.Pieces, player.Map),
                Layout = player.CastleData.CreateLayout(new EffectBank()),
                Wallet = new CurrencyContainer()
            };
            context.Shop = new RunShop(context.Deck, context.Wallet, context.Layout);
            context.Layout.Reset(context.Deck.Begin(faction));
            return new LobbyMember(context);
        }

        #endregion

        #region 준비와 대진

        /// <summary>이번 판의 내 상대 배치를 준다, 처음 부르면 봇들이 준비를 마치고 대진을 짠다.</summary>
        /// <returns>상대 배치</returns>
        public CastleSnapshot FindOpponent()
        {
            int round = Player.Context.Record.Round;
            if (pairedRound != round)
            {
                pairedRound = round;
                foreach (LobbyMember member in members) if (member != Player && member.IsAlive) Prepare(member.Context);
                Pair();
            }
            Match mine = matches.Find(IsPlayerMatch);
            LobbyMember opponent = mine.Home == Player ? mine.Away : mine.Home;
            Opponent = opponent;
            CastleSnapshot snapshot = new CastleSnapshot { Name = opponent.Name, Faction = opponent.Context.Faction, Round = round };
            snapshot.Capture(opponent.Context.Layout);
            return snapshot;
        }

        /// <summary>봇이 골드와 확장권을 받아 땅을 넓히고 기물을 사서 놓는다.</summary>
        /// <param name="context">봇의 판 묶음</param>
        private void Prepare(RunContext context)
        {
            context.Record.NextRound();
            int round = context.Record.Round;
            context.Wallet.Add(ECurrencyType.Gold, context.Map.Gold(round) + context.PartGold);
            if (round % PrepState.LAND_TICKET_GAP == 0) context.Layout.AddLandTicket();
            int first = round / PrepState.LAND_TICKET_GAP;   // 네 쪽을 돌아가며 넓힌다
            for (int i = 0; i < ExpandSides.Length && context.Layout.LandTickets > 0; i++) context.Layout.TryExpand(ExpandSides[(first + i) % ExpandSides.Length]);
            context.Shop.Roll(round);
            bot.PlayPrep(context, new PrepLog(context.Shop.Gold));
        }

        /// <summary>살아 있는 사람을 둘씩 짝짓는다, 되도록 지난 상대를 피하고 한 명이 남으면 다른 사람의 복사본과 붙인다.</summary>
        private void Pair()
        {
            List<LobbyMember> alive = members.FindAll(member => member.IsAlive);
            for (int i = 0; i < PAIR_TRIES; i++)
            {
                Shuffle(alive);
                FillMatches(alive);
                if (!matches.Exists(match => match.Home.LastOpponent == match.Away)) break;
            }
            foreach (Match match in matches)
            {
                match.Home.LastOpponent = match.Away;
                if (!match.IsCopy) match.Away.LastOpponent = match.Home;
            }
        }

        /// <summary>늘어선 순서대로 대진을 만든다.</summary>
        /// <param name="alive">살아 있는 사람</param>
        private void FillMatches(List<LobbyMember> alive)
        {
            matches.Clear();
            for (int i = 0; i + 1 < alive.Count; i += 2) matches.Add(new Match { Home = alive[i], Away = alive[i + 1] });
            if (alive.Count % 2 == 1) matches.Add(new Match { Home = alive[alive.Count - 1], Away = alive[random.Next(alive.Count - 1)], IsCopy = true });
        }

        /// <summary>내가 직접 싸우는 대진인지 본다 (내 복사본이 싸우는 것은 아니다).</summary>
        /// <param name="match">대진</param>
        /// <returns>내 대진인지</returns>
        private bool IsPlayerMatch(Match match)
        {
            return match.Home == Player || match.Away == Player && !match.IsCopy;
        }

        #endregion

        #region 공동 시장

        /// <summary>그 판의 준비 전에 공동 시장이 열리는지 본다.</summary>
        /// <param name="round">판 번호</param>
        /// <returns>열리는지</returns>
        public bool IsMarketRound(int round)
        {
            return marketRounds.Contains(round);
        }

        /// <summary>살아 있는 사람들로 다음 판의 공동 시장을 연다.</summary>
        /// <returns>시장</returns>
        public Market OpenMarket()
        {
            RunContext player = Player.Context;
            return new Market(members.FindAll(member => member.IsAlive), player.Pieces, player.Map, player.Record.Round + 1, random);
        }

        #endregion

        #region 칙령

        /// <summary>그 판의 준비 전에 칙령을 고르는지 본다.</summary>
        /// <param name="round">판 번호</param>
        /// <returns>고르는지</returns>
        public bool IsEdictRound(int round)
        {
            return edictRounds.Contains(round);
        }

        /// <summary>봇이 칙령을 하나씩 고르게 하고 내 후보를 준다.</summary>
        /// <returns>내 후보</returns>
        public IReadOnlyList<EdictData> OpenEdicts()
        {
            foreach (LobbyMember member in members)
            {
                if (member == Player || !member.IsAlive) continue;
                List<EdictData> choices = DrawEdicts(member);
                TakeEdict(member, choices[random.Next(choices.Count)]);
            }
            return DrawEdicts(Player);
        }

        /// <summary>아직 없는 칙령에서 자기 종족 것을 먼저 하나 넣고 나머지는 공용으로 채운다.</summary>
        /// <param name="member">고를 사람</param>
        /// <returns>후보</returns>
        private List<EdictData> DrawEdicts(LobbyMember member)
        {
            List<EdictData> own = edicts.Where(edict => edict.Faction == member.Context.Faction && !member.Edicts.Contains(edict)).ToList();
            List<EdictData> common = edicts.Where(edict => edict.Faction == EFaction.Common && !member.Edicts.Contains(edict)).ToList();
            Shuffle(own);
            Shuffle(common);
            return own.Take(1).Concat(common).Take(EDICT_CHOICES).ToList();
        }

        /// <summary>고른 칙령을 그 사람에게 준다.</summary>
        /// <param name="member">고른 사람</param>
        /// <param name="edict">칙령</param>
        public void TakeEdict(LobbyMember member, EdictData edict)
        {
            member.Edicts.Add(edict);
            OnChanged?.Invoke();
        }

        #endregion

        #region 결과와 순위

        /// <summary>내 대결 결과를 받고 나머지 대결을 판정해 하트와 순위를 매긴다.</summary>
        /// <param name="outcome">내 대결 결과</param>
        public void Finish(EDuelOutcome outcome)
        {
            foreach (Match match in matches)
            {
                EDuelOutcome home = Estimate(match);
                if (IsPlayerMatch(match)) home = match.Home == Player ? outcome : Flip(outcome);
                Settle(match.Home, home);
                if (!match.IsCopy) Settle(match.Away, Flip(home));
            }
            RankFallen();
            OnChanged?.Invoke();
        }

        /// <summary>보이지 않는 대결의 승자를 놓인 기물 값의 비율로 뽑는다.</summary>
        /// <param name="match">대진</param>
        /// <returns>홈 쪽 결과</returns>
        private EDuelOutcome Estimate(Match match)
        {
            double home = GetWorth(match.Home);
            double total = home + GetWorth(match.Away);
            double chance = total > 0d ? home / total : 0.5d;
            return random.NextDouble() < chance ? EDuelOutcome.Win : EDuelOutcome.Lose;
        }

        /// <summary>성에 놓인 기물 값을 모두 더한다.</summary>
        /// <param name="member">방 사람</param>
        /// <returns>골드</returns>
        private static double GetWorth(LobbyMember member)
        {
            double worth = 0d;
            foreach (PlacedPart part in member.Context.Layout.Placed) worth += part.Data.Price;
            return worth;
        }

        /// <summary>지면 하트를 빼고, 봇이면 골드를 주고 기물을 키우고 합친다 (플레이어 몫은 결과 상태가 한다).</summary>
        /// <param name="member">방 사람</param>
        /// <param name="outcome">그 사람의 결과</param>
        private void Settle(LobbyMember member, EDuelOutcome outcome)
        {
            RunContext context = member.Context;
            if (outcome == EDuelOutcome.Lose) context.Record.Lose();
            if (member == Player) return;
            context.PartGold = context.Layout.GetRoundGold(outcome == EDuelOutcome.Win);
            if (outcome == EDuelOutcome.Lose) context.Wallet.Add(ECurrencyType.Gold, context.Map.LoseGold);
            context.Layout.Grow();
            context.Layout.Evolve(context.Map.Fusions, context.Deck.DrawOf);
        }

        /// <summary>이번에 탈락한 사람에게 같은 순위를 주고, 한 명만 남으면 1위로 정한다.</summary>
        private void RankFallen()
        {
            int alive = AliveCount;
            foreach (LobbyMember member in members)
            {
                if (!member.IsAlive && member.Rank == 0) member.Rank = alive + 1;
                else if (member.IsAlive && alive == 1) member.Rank = 1;
            }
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
