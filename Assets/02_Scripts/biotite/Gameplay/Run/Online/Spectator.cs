using System;
using CastleSystem;
using RunSystem;
using UnityEngine;

namespace OnlineSystem
{
    // 참가자 이름을 누르면 준비 중에는 그 사람의 성을, 내 대결이 끝난 뒤에는 그 사람의 대결을 무대에 올린다
    public class Spectator
    {
        // 지금 무엇을 구경할 수 있는지
        private enum EMode
        {
            Closed,
            Castle,
            Duel
        }

        private readonly RunContext context;
        private readonly OnlineLobby lobby;
        private readonly OnlineLobbyUI lobbyUI;
        private readonly SpectateStage stage;

        private EMode mode;
        private OnlineMember watched;     // 구경하는 사람, 없으면 null
        private OnlineMatch match;        // 구경하는 대진, 없으면 null
        private bool isCastleShown;       // 그 사람의 성을 이미 세웠는지
        private float duelStart;          // 이번 판 대결이 시작한 때 (실제 초)

        /// <summary>방과 화면, 무대를 받아 이름을 누르는 것을 듣는다.</summary>
        /// <param name="context">내 판 묶음</param>
        /// <param name="lobby">방</param>
        /// <param name="lobbyUI">참가자 목록</param>
        /// <param name="stage">구경 무대</param>
        public Spectator(RunContext context, OnlineLobby lobby, OnlineLobbyUI lobbyUI, SpectateStage stage)
        {
            this.context = context;
            this.lobby = lobby;
            this.lobbyUI = lobbyUI;
            this.stage = stage;
            lobbyUI.OnMemberClicked += HandleMemberClicked;
            lobby.OnCastleChanged += HandleCastleChanged;
            lobby.OnDecided += HandleDecided;
            lobby.OnFrame += HandleFrame;
            stage.OnFinished += HandleFinished;
        }

        #region 열고 닫기

        /// <summary>준비 중 남의 성을 볼 수 있게 한다.</summary>
        public void OpenCastles()
        {
            mode = EMode.Castle;
        }

        /// <summary>이번 판 대결이 시작한 때를 적는다, 봇끼리의 대결을 구경할 때 여기까지 따라잡는다.</summary>
        public void MarkDuelStart()
        {
            duelStart = Time.unscaledTime;
        }

        /// <summary>내 대결이 끝나 남의 대결을 볼 수 있게 한다.</summary>
        public void OpenDuels()
        {
            mode = EMode.Duel;
        }

        /// <summary>구경을 끝내고 더 볼 수 없게 한다.</summary>
        public void Close()
        {
            Return();
            mode = EMode.Closed;
        }

        /// <summary>내 화면으로 돌아간다 (구경 중이 아니면 무시한다).</summary>
        private void Return()
        {
            if (watched == null) return;
            if (match != null) lobby.Watch(null);
            watched = null;
            match = null;
            stage.Hide();
            lobbyUI.ShowWatched(null, string.Empty);
            Managers.UI.BackHandler = null;
            if (mode == EMode.Castle)
            {
                context.Camera.SetPrepView();
                context.PrepPanel.Show("매칭");
            }
            else context.Camera.SetDuelView(context.Duel.Center, context.Duel.Width);
        }

        /// <summary>뒤로를 누르면 내 화면으로 돌아간다.</summary>
        /// <returns>늘 받는다</returns>
        private bool HandleBack()
        {
            Return();
            return true;
        }

        #endregion

        #region 구경하기

        /// <summary>누른 사람을 구경한다, 나를 누르면 돌아간다.</summary>
        /// <param name="member">누른 사람</param>
        private void HandleMemberClicked(OnlineMember member)
        {
            if (mode == EMode.Closed || member == watched) return;
            if (member == lobby.Player) Return();
            else if (mode == EMode.Castle) WatchCastle(member);
            else WatchDuel(member);
        }

        /// <summary>준비 화면을 접고 그 사람이 짓는 성을 본다.</summary>
        /// <param name="member">볼 사람</param>
        private void WatchCastle(OnlineMember member)
        {
            if (!member.IsAlive) return;
            context.PrepPanel.Hide();
            Begin(member, $"{member.Name}의 성");
            isCastleShown = false;
            HandleCastleChanged(member);
        }

        /// <summary>그 사람의 이번 판 대결을 본다 (내가 싸운 대결이면 무시한다), 사람의 대결은 받아 보고 봇끼리의 대결은 여기서 재생한다.</summary>
        /// <param name="member">볼 사람</param>
        private void WatchDuel(OnlineMember member)
        {
            OnlineMatch found = lobby.FindMatch(member);
            if (found == null || found == lobby.FindMatch(lobby.Player)) return;
            match = found;
            Begin(member, $"{match.Home.Name}  대  {match.Away.Name}");
            lobby.Watch(match);
            if (match.Runner == null)
            {
                stage.PlayDuel(lobby.CastleOf(match.Home), match.Home.Traits, lobby.CastleOf(match.Away), match.Away.Traits, duelStart);
                return;
            }
            stage.MirrorDuel(lobby.CastleOf(match.Runner), lobby.CastleOf(match.Rival));
            if (match.Outcome.HasValue) ShowOutcome();   // 이미 끝난 대결은 다시 볼 장면이 없다
        }

        /// <summary>보는 사람을 적고 안내를 띄우며 뒤로를 받는다.</summary>
        /// <param name="member">볼 사람</param>
        /// <param name="title">안내 제목</param>
        private void Begin(OnlineMember member, string title)
        {
            watched = member;
            lobbyUI.ShowWatched(member, title);
            Managers.UI.BackHandler = HandleBack;
        }

        #endregion

        #region 바뀐 것 따라가기

        /// <summary>보고 있는 사람의 성이 바뀌면 다시 세운다.</summary>
        /// <param name="member">성이 바뀐 사람</param>
        private void HandleCastleChanged(OnlineMember member)
        {
            if (mode != EMode.Castle || member != watched) return;
            CastleSnapshot castle = lobby.CastleOf(member);
            if (castle == null) return;   // 아직 아무것도 짓지 않았다, 지으면 다시 불린다
            stage.ShowCastle(castle, !isCastleShown);
            isCastleShown = true;
        }

        /// <summary>보고 있는 대진의 장면이 오면 무대에 넘긴다.</summary>
        /// <param name="frame">장면</param>
        private void HandleFrame(DuelFrame frame)
        {
            if (match != null && !match.Outcome.HasValue && frame.Match == lobby.IndexOf(match)) stage.Receive(frame);
        }

        /// <summary>보고 있는 대진의 실제 결과가 나오면 재생을 멈추고 결과를 보인다.</summary>
        /// <param name="decided">결과가 나온 대진</param>
        private void HandleDecided(OnlineMatch decided)
        {
            if (match == null || decided != match) return;
            stage.StopDuel();
            ShowOutcome();
        }

        /// <summary>재생이 먼저 끝나면 실제 결과가 나와 있을 때만 결과를 보인다.</summary>
        /// <param name="outcome">재생한 결과, 실제와 다를 수 있어 쓰지 않는다</param>
        private void HandleFinished(EDuelOutcome outcome)
        {
            if (match != null && match.Outcome.HasValue) ShowOutcome();
        }

        /// <summary>보고 있는 대진의 실제 승자를 보인다.</summary>
        private void ShowOutcome()
        {
            string result = "무승부";
            if (match.Outcome == EDuelOutcome.Win) result = $"{match.Home.Name} 승리";
            else if (match.Outcome == EDuelOutcome.Lose) result = $"{match.Away.Name} 승리";
            lobbyUI.ShowWatched(watched, result);
        }

        #endregion
    }
}
