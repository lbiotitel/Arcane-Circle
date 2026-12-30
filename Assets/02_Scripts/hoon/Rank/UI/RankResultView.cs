using Pvp;
using TMPro;
using UnityEngine;

namespace Rank.UI
{
    // 정산 창의 RP 줄: 이번 도전으로 바뀐 RP와 티어를 보인다 (서버 정산이 늦으면 끝난 뒤 바뀐다)
    public class RankResultView : MonoBehaviour
    {
        private const string PENDING_TEXT = "RP 정산 중…";
        private const string FAILED_TEXT = "연결이 끊겨 RP는 다음에 접속할 때 정산합니다";
        private const string UNRANKED_TEXT = "RP가 반영되지 않는 도전입니다";
        private const string GAIN_COLOR = "#5CCB6A";
        private const string LOSS_COLOR = "#E0505A";

        [SerializeField] private TMP_Text text;

        private PvpRun run;   // 보여 주는 도전

        /// <summary>지금 도전의 RP 변화를 보인다.</summary>
        public void Show()
        {
            Release();
            run = PvpServer.Run;
            run.OnSettled += HandleSettled;
            gameObject.SetActive(true);
            HandleSettled();
        }

        /// <summary>줄을 숨긴다.</summary>
        public void Hide()
        {
            Release();
            gameObject.SetActive(false);
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            Release();
        }

        /// <summary>보던 도전의 구독을 푼다.</summary>
        private void Release()
        {
            if (run != null)
            {
                run.OnSettled -= HandleSettled;
                run = null;
            }
        }

        /// <summary>정산이 어디까지 됐는지에 맞게 다시 그린다.</summary>
        private void HandleSettled()
        {
            text.text = !run.IsRanked ? UNRANKED_TEXT : !run.IsSettled ? PENDING_TEXT : run.After == null ? FAILED_TEXT : ChangeText(run.Before, run.After);
        }

        /// <summary>RP와 티어가 어떻게 바뀌었는지 글로 만든다.</summary>
        /// <param name="before">정산 전 줄, 모르면 null</param>
        /// <param name="after">정산한 줄</param>
        /// <returns>"골드 512 → 531 RP (+19)", 티어가 바뀌면 뒤쪽에 새 티어도 쓴다</returns>
        public static string ChangeText(RankEntry before, RankEntry after)
        {
            if (before == null)
            {
                return $"{RankStyle.Tag(after.Tier)} {after.Rp} RP";
            }
            int delta = after.Rp - before.Rp;
            string tier = after.Tier != before.Tier ? RankStyle.Tag(after.Tier) + " " : "";
            string change = delta == 0 ? "(±0)" : $"<color={(delta > 0 ? GAIN_COLOR : LOSS_COLOR)}>({delta:+0;-0})</color>";
            return $"{RankStyle.Tag(before.Tier)} {before.Rp} → {tier}{after.Rp} RP {change}";
        }
    }
}
