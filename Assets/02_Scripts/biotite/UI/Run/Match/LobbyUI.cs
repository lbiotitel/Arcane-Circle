using System.Collections.Generic;
using System.Linq;
using System.Text;
using RunSystem;
using TMPro;
using UnityEngine;

namespace UISystem
{
    // 실시간 모드에서 방 사람들의 이름·하트·순위와 남은 준비 시간을 보인다 (시제품)
    public class LobbyUI : MonoBehaviour
    {
        public const string PLAYER_COLOR = "#FFD64D";   // 내 줄 색
        private const string FALLEN_COLOR = "#7A8299";   // 탈락한 사람 줄 색

        private const string EDICT_COLOR = "#8FD3E8";    // 고른 칙령 글자 색
        private const int EDICT_SIZE = 16;               // 고른 칙령 글자 크기

        [SerializeField] private TMP_Text memberText;
        [SerializeField] private TMP_Text timeText;

        private Lobby lobby;

        /// <summary>방을 이어 하트와 순위가 바뀔 때마다 다시 그린다.</summary>
        /// <param name="lobby">방</param>
        public void Show(Lobby lobby)
        {
            this.lobby = lobby;
            lobby.OnChanged += Refresh;
            HideTime();
            Refresh();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (lobby != null) lobby.OnChanged -= Refresh;
        }

        /// <summary>남은 준비 시간을 초로 보인다.</summary>
        /// <param name="seconds">남은 시간 (초)</param>
        public void ShowTime(float seconds)
        {
            timeText.text = $"준비 {Mathf.CeilToInt(seconds)}초";
        }

        /// <summary>남은 시간을 지운다.</summary>
        public void HideTime()
        {
            timeText.text = string.Empty;
        }

        /// <summary>하트가 많은 사람부터, 탈락한 사람은 순위대로 한 줄씩 쓴다.</summary>
        private void Refresh()
        {
            List<LobbyMember> sorted = new List<LobbyMember>(lobby.Members);
            sorted.Sort((a, b) => a.Hearts != b.Hearts ? b.Hearts.CompareTo(a.Hearts) : a.Rank.CompareTo(b.Rank));
            StringBuilder text = new StringBuilder();
            foreach (LobbyMember member in sorted)
            {
                string state = member.IsAlive ? $"생명 {member.Hearts}" : $"{member.Rank}위 탈락";
                string line = $"{member.Name}  {state}";
                if (!member.IsAlive) line = $"<color={FALLEN_COLOR}>{line}</color>";
                else if (member == lobby.Player) line = $"<color={PLAYER_COLOR}>{line}</color>";
                text.AppendLine(line);
                if (member.IsAlive && member.Edicts.Count > 0) text.AppendLine($"<size={EDICT_SIZE}><color={EDICT_COLOR}>  {string.Join(" · ", member.Edicts.Select(edict => edict.DisplayName))}</color></size>");
            }
            memberText.text = text.ToString();
        }
    }
}
