using Pvp;
using TMPro;
using UnityEngine;

namespace SettingsSystem.UI
{
    // 지금 닉네임(이름#번호)을 보여 주고, 닉네임이 바뀌면 다시 그린다
    public class NicknameLabel : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;

        /// <summary>지금 닉네임을 그리고 변경을 구독한다.</summary>
        private void OnEnable()
        {
            PvpServer.OnNicknameChanged += HandleNicknameChanged;
            HandleNicknameChanged();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDisable()
        {
            PvpServer.OnNicknameChanged -= HandleNicknameChanged;
        }

        /// <summary>닉네임을 다시 그린다 (없으면 빈칸).</summary>
        private void HandleNicknameChanged()
        {
            text.text = PvpServer.Nickname != "" || PvpServer.TemporaryNickname == "" ? PvpServer.Nickname : $"{PvpServer.TemporaryNickname} (임시)";
        }
    }
}
