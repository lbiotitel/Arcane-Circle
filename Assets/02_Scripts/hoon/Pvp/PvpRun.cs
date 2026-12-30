using System;
using System.Collections.Generic;
using Rank;
using UnityEngine;

namespace Pvp
{
    // 도전 하나와 서버의 연결: RP로 셀지, 만난 상대, 서버에 마지막으로 쓴 상태 (저장 파일을 옛것으로 되돌렸는지 가린다)
    [Serializable]
    public class PvpRun
    {
        [SerializeField] private string userId = "";   // 도전을 시작한 계정, 서버에 붙기 전이면 빈 문자열
        [SerializeField] private bool isRanked;
        [SerializeField] private PlayerState known;     // 마지막으로 확인한 서버 상태
        [SerializeField] private PlayerState sending;   // 보냈지만 답을 못 받은 쓰기가 들어갔을 때의 상태, 없으면 날짜가 비어 있다
        [SerializeField] private List<string> facedPlayers = new List<string>();   // 이번 도전에서 만난 플레이어
        [SerializeField] private List<string> facedEntries = new List<string>();   // 이번 도전에서 본 배치 (CastleEntry.Key)
        [SerializeField] private string opponentId = "";
        [SerializeField] private string castleJson = "";   // 대결 결과와 함께 보낼 이번 판 내 배치, 없으면 빈 문자열
        [SerializeField] private int castleRound;
        [SerializeField] private int castleTrophies;

        public string UserId => userId;
        public bool IsRanked { get => isRanked; set => isRanked = value; }   // 지난 도전을 정산했고 빠진 승패가 없을 때만 RP로 센다
        public List<string> FacedPlayers => facedPlayers;
        public List<string> FacedEntries => facedEntries;
        public string OpponentId { get => opponentId; set => opponentId = value; }   // 이번 대결 상대, 서버에서 못 받았으면 빈 문자열
        public string CastleJson => castleJson;
        public int CastleRound => castleRound;
        public int CastleTrophies => castleTrophies;

        public bool IsSettled { get; private set; }      // 끝난 뒤 정산을 해 봤는지 (저장하지 않는다)
        public RankEntry Before { get; private set; }    // 정산 전 내 줄, 몰랐으면 null
        public RankEntry After { get; private set; }     // 정산한 내 줄, 연결이 안 돼 못 했으면 null
        public event Action OnSettled;

        /// <summary>도전이 끝난 뒤 정산한 결과를 알린다.</summary>
        /// <param name="before">정산 전 내 줄</param>
        /// <param name="after">정산한 내 줄, 못 했으면 null</param>
        public void Settle(RankEntry before, RankEntry after)
        {
            IsSettled = true;
            Before = before;
            After = after;
            OnSettled?.Invoke();
        }

        /// <summary>대결 결과와 함께 보낼 내 배치를 맡아 둔다 (저장되므로 대결 중에 나갔다 와도 남는다).</summary>
        /// <param name="json">배치 JSON, 비우려면 빈 문자열</param>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">트로피 수</param>
        public void HoldCastle(string json, int round, int trophies)
        {
            castleJson = json;
            castleRound = round;
            castleTrophies = trophies;
        }

        /// <summary>지난 도전을 정산해 이 도전을 RP로 세기 시작한다.</summary>
        /// <param name="userId">내 아이디</param>
        /// <param name="state">지금 서버 상태</param>
        public void StartRanked(string userId, PlayerState state)
        {
            this.userId = userId;
            known = state;
            sending = null;
            isRanked = true;
        }

        /// <summary>서버 상태가 이 도전이 마지막으로 남긴 그대로인지 본다.</summary>
        /// <param name="userId">내 아이디</param>
        /// <param name="state">서버 상태</param>
        /// <returns>그대로인지</returns>
        public bool Matches(string userId, PlayerState state)
        {
            return this.userId == userId && (known != null && known.IsSame(state) || sending != null && !string.IsNullOrEmpty(sending.Day) && sending.IsSame(state));
        }

        /// <summary>서버에 쓰기 직전에 적어 둔다 (쓰다가 꺼져도 앞뒤 상태를 모두 알아본다).</summary>
        /// <param name="userId">내 아이디</param>
        /// <param name="from">지금 서버 상태</param>
        /// <param name="next">쓰기가 들어가면 될 상태</param>
        /// <returns>적었는지 (이 도전에 이어지는 상태가 아니면 false)</returns>
        public bool BeginWrite(string userId, PlayerState from, PlayerState next)
        {
            if (!Matches(userId, from))
            {
                return false;
            }
            known = from;
            sending = next;
            return true;
        }

        /// <summary>쓰기가 서버에 들어갔음을 적는다.</summary>
        /// <param name="next">들어간 상태</param>
        /// <returns>적었는지 (이 도전이 보낸 쓰기가 아니면 false)</returns>
        public bool EndWrite(PlayerState next)
        {
            if (sending == null || !sending.IsSame(next))
            {
                return false;
            }
            known = next;
            sending = null;
            return true;
        }
    }
}
