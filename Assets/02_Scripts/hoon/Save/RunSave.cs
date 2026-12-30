using System;
using System.Collections.Generic;
using CastleSystem;
using Currencies;
using Pvp;
using Rank;
using RunSystem;
using UnityEngine;

namespace RunSaving
{
    // 저장한 도전 하나: 판 성적, 골드, 성과 창고, 덱과 상점 진열, 이미 찾은 상대, 서버와 맞춰 볼 값
    [Serializable]
    public class RunSave
    {
        [SerializeField] private string version;
        [SerializeField] private bool isRoundOver;   // 결과까지 반영해 다음 판으로 넘어가면 되는지, 아니면 준비를 이어한다
        [SerializeField] private EFaction faction;
        [SerializeField] private int round;
        [SerializeField] private int hearts;
        [SerializeField] private int trophies;
        [SerializeField] private double gold;
        [SerializeField] private double partGold;   // 다음 준비 때 받을 기물 골드
        [SerializeField] private List<string> deck = new List<string>();   // 덱 기물 id
        [SerializeField] private CastleSnapshot castle = new CastleSnapshot();
        [SerializeField] private List<StoredSave> storage = new List<StoredSave>();
        [SerializeField] private int landTickets;
        [SerializeField] private List<string> offers = new List<string>();   // 진열 기물 id, 팔린 칸은 빈 문자열
        [SerializeField] private List<int> prices = new List<int>();
        [SerializeField] private List<bool> locks = new List<bool>();
        [SerializeField] private bool hasOpponent;
        [SerializeField] private CastleSnapshot opponent;   // 이번 판에 이미 찾은 상대, 대결 중에 나갔다 와도 같은 상대와 싸운다
        [SerializeField] private PvpRun server;

        public string Version => version;
        public bool IsRoundOver => isRoundOver;
        public EFaction Faction => faction;
        public int Trophies => trophies;
        public int Losses => RunRecord.MAX_HEARTS - hearts;
        public CastleSnapshot Opponent => hasOpponent ? opponent : null;   // 아직 찾지 않았으면 null
        public PvpRun Server => server;

        public bool IsOver => trophies >= RunRecord.GOAL_TROPHIES || hearts <= 0;   // 결과까지 나온 도전, 정산만 남았다
        public int ForfeitCost => RankServer.Mine != null && server.UserId != "" && (hasOpponent || round > 1) ? -RankRules.Delta(RankServer.Mine.Rp, 0, 0) : 0;   // 포기하면 잃을 RP, 대결을 한 번도 안 했으면 0

        /// <summary>지금 판을 옮겨 적는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="isRoundOver">결과까지 반영했는지</param>
        /// <param name="opponent">이번 판에 찾은 상대, 없으면 null</param>
        /// <param name="server">서버와 맞춰 볼 값</param>
        public RunSave(RunContext context, bool isRoundOver, CastleSnapshot opponent, PvpRun server)
        {
            version = Application.version;
            this.isRoundOver = isRoundOver;
            faction = context.Faction;
            round = context.Record.Round;
            hearts = context.Record.Hearts;
            trophies = context.Record.Trophies;
            gold = context.Wallet.Get(ECurrencyType.Gold);
            partGold = context.PartGold;
            foreach (PieceData piece in context.Deck.Pieces)
            {
                deck.Add(piece.Id);
            }
            castle.Capture(context.Layout);
            foreach (StoredPart stored in context.Layout.Storage)
            {
                storage.Add(new StoredSave(stored));
            }
            landTickets = context.Layout.LandTickets;
            for (int i = 0; i < context.Shop.Offers.Count; i++)
            {
                offers.Add(context.Shop.Offers[i] != null ? context.Shop.Offers[i].Id : "");
                prices.Add(context.Shop.PriceOf(i));
                locks.Add(context.Shop.IsLocked(i));
            }
            hasOpponent = opponent != null;
            this.opponent = opponent;
            this.server = server;
        }

        /// <summary>적어 둔 판을 새로 연 판에 되살린다 (지갑은 비어 있어야 한다).</summary>
        /// <param name="context">판 묶음</param>
        public void Restore(RunContext context)
        {
            Dictionary<string, PieceData> pieces = new Dictionary<string, PieceData>();
            foreach (PieceData piece in context.Pieces)
            {
                pieces[piece.Id] = piece;
            }
            context.Record.Restore(round, hearts, trophies);
            context.PartGold = partGold;
            context.Wallet.Add(ECurrencyType.Gold, gold);
            context.Deck.Restore(faction, Find(pieces, deck).FindAll(piece => piece != null));
            List<StoredPart> stored = new List<StoredPart>();
            foreach (StoredSave part in storage)
            {
                if (pieces.TryGetValue(part.PieceId, out PieceData piece))
                {
                    stored.Add(new StoredPart(piece, part.Growth, part.Boosts));
                }
            }
            int lost = context.Layout.Restore(castle, context.Pieces, stored, landTickets) + storage.Count - stored.Count;
            if (lost > 0)
            {
                Debug.LogWarning($"[Save] 저장한 기물 {lost}개를 되살리지 못함");
            }
            context.Shop.Restore(round, Find(pieces, offers), prices, locks);
        }

        /// <summary>id 순서대로 기물을 찾는다.</summary>
        /// <param name="pieces">id로 찾을 기물</param>
        /// <param name="ids">기물 id들</param>
        /// <returns>같은 순서의 기물, 없는 id는 null</returns>
        private static List<PieceData> Find(Dictionary<string, PieceData> pieces, List<string> ids)
        {
            return ids.ConvertAll(id => pieces.TryGetValue(id, out PieceData piece) ? piece : null);
        }
    }
}
