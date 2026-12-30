using System;
using System.Collections.Generic;
using DG.Tweening;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 결과 창, 화면을 가로지르는 띠에 이기면 트로피가 하나 더 박히고 지면 하트 하나가 깨지며, 판이 끝나면 같은 띠로 정산을 보인다 (ResultState·RunEndState가 직접 부른다)
    public class DuelOutcomeUI : MonoBehaviour
    {
        private const float OPEN_DURATION = 0.3f;   // 띠가 펼쳐지는 시간 (초)
        private static readonly Color WinColor = new Color(1f, 0.84f, 0.3f, 1f);
        private static readonly Color LoseColor = new Color(1f, 0.38f, 0.38f, 1f);
        private static readonly Color DrawColor = new Color(0.75f, 0.8f, 0.9f, 1f);
        private static readonly Color EmptyCupColor = new Color(0.16f, 0.18f, 0.26f, 1f);

        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform band;                       // 가운데 가로 띠
        [SerializeField] private List<Image> accents = new List<Image>();   // 띠 위아래 선, 결과 색으로 물든다
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private TMP_Text gainText;    // 얻은 것 칸의 글 (초록)
        [SerializeField] private TMP_Text lossText;    // 잃은 것 칸의 글 (빨강)
        [SerializeField] private Rank.UI.RankResultView rankResult;   // 정산 때 이번 도전으로 바뀐 RP, RP가 없는 모드의 씬에는 없다
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextText;

        [SerializeField] private GameObject trophyGroup;
        [SerializeField] private List<Image> trophies = new List<Image>();   // 왼쪽부터 차례로 찬다
        [SerializeField, Min(0.01f)] private float popDuration = 0.45f;      // 새 트로피가 박히는 시간 (초)

        [SerializeField] private GameObject heartGroup;
        [SerializeField] private List<Image> hearts = new List<Image>();   // 왼쪽부터 차례로 남는다
        [SerializeField] private Sprite fullHeart;
        [SerializeField] private Sprite emptyHeart;
        [SerializeField] private Image leftHalf;    // 깨진 하트의 왼쪽 반 (가로 채움 0.5)
        [SerializeField] private Image rightHalf;   // 깨진 하트의 오른쪽 반
        [SerializeField, Min(0.01f)] private float shakeDuration = 0.5f;   // 깨지기 전에 흔들리는 시간 (초)
        [SerializeField, Min(0.01f)] private float fallDuration = 0.8f;    // 두 쪽이 떨어지는 시간 (초)
        [SerializeField] private Vector2 fallDistance = new Vector2(50f, 170f);   // 두 쪽이 벌어지고 떨어지는 거리

        private Sequence sequence;

        public event Action OnNextClicked;   // 결과를 다 봄

        #region 준비와 정리

        /// <summary>다음 버튼을 구독한다.</summary>
        private void Awake()
        {
            nextButton.onClick.AddListener(Next);
        }

        /// <summary>연출을 멈추고 구독을 푼다.</summary>
        private void OnDestroy()
        {
            sequence?.Kill();
            nextButton.onClick.RemoveListener(Next);
        }

        #endregion

        #region 결과 화면 열고 닫기

        /// <summary>이긴 결과를 띄우고 새 트로피를 박는다.</summary>
        /// <param name="record">트로피를 더한 뒤의 성적</param>
        public void ShowWin(RunRecord record)
        {
            Open("승리", WinColor, record.IsCleared ? string.Empty : $"우승까지 {RunRecord.GOAL_TROPHIES - record.Trophies}승", "다음", true);
            SetChanges("트로피 +1", string.Empty);
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_VICTORY);
            DrawTrophies(record.Trophies);
            Image gained = trophies[record.Trophies - 1];
            gained.color = new Color(1f, 1f, 1f, 0f);
            gained.rectTransform.localScale = Vector3.one * 2.6f;
            sequence.AppendInterval(0.1f)
                .Append(gained.rectTransform.DOScale(1f, popDuration).SetEase(Ease.InBack))
                .Join(DOTween.To(() => 0f, alpha => gained.color = new Color(1f, 1f, 1f, alpha), 1f, popDuration * 0.5f))
                .AppendCallback(() => Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_RESOURCE_GET))
                .Append(gained.rectTransform.DOPunchScale(Vector3.one * 0.35f, 0.3f, 6, 0.6f));
        }

        /// <summary>판 전체의 정산을 띄운다.</summary>
        /// <param name="record">끝난 판 성적</param>
        public void ShowEnd(RunRecord record)
        {
            string title = record.IsCleared ? "우승" : "도전 끝";
            Open(title, record.IsCleared ? WinColor : LoseColor, $"{record.Round}판 동안 트로피 {record.Trophies}개", "타이틀로", true);
            DrawTrophies(record.Trophies);
            rankResult.Show();
            for (int i = 0; i < record.Trophies; i++)
            {
                trophies[i].rectTransform.localScale = Vector3.zero;
                sequence.Insert(OPEN_DURATION + i * 0.07f, trophies[i].rectTransform.DOScale(1f, 0.3f).SetEase(Ease.OutBack));
            }
        }

        /// <summary>진 결과를 띄우고 잃은 하트를 깨뜨린다.</summary>
        /// <param name="record">하트를 뺀 뒤의 성적</param>
        /// <param name="gold">위로금</param>
        public void ShowLose(RunRecord record, double gold)
        {
            Open("패배", LoseColor, string.Empty, "다음", false);
            SetChanges($"골드 +{gold:0}", "생명 -1");
            for (int i = 0; i < hearts.Count; i++)
            {
                hearts[i].sprite = i <= record.Hearts ? fullHeart : emptyHeart;
                hearts[i].rectTransform.localRotation = Quaternion.identity;
            }
            Image lost = hearts[record.Hearts];
            leftHalf.gameObject.SetActive(false);
            rightHalf.gameObject.SetActive(false);
            sequence.AppendInterval(0.25f)
                .Append(lost.rectTransform.DOShakeRotation(shakeDuration, new Vector3(0f, 0f, 22f), 18, 90f, false))
                .AppendCallback(() => Crack(lost))
                .Append(Fall(leftHalf, -1f))
                .Join(Fall(rightHalf, 1f));
        }

        /// <summary>두 성벽이 함께 무너져 비긴 결과를 띄운다, 트로피와 생명은 그대로다.</summary>
        /// <param name="record">지금 성적</param>
        public void ShowDraw(RunRecord record)
        {
            Open("무승부", DrawColor, "두 성벽이 함께 무너졌다", "다음", true);
            SetChanges(string.Empty, string.Empty);
            DrawTrophies(record.Trophies);
        }

        /// <summary>트로피와 하트 없이 제목과 한 줄만 띄운다 (실시간 모드의 결과와 순위).</summary>
        /// <param name="title">제목</param>
        /// <param name="detail">제목 아래 한 줄</param>
        /// <param name="next">버튼 글자</param>
        /// <param name="isGood">좋은 결과 색으로 물들일지</param>
        public void ShowStanding(string title, string detail, string next, bool isGood)
        {
            Open(title, isGood ? WinColor : LoseColor, detail, next, true);
            trophyGroup.SetActive(false);
        }

        /// <summary>창을 닫는다.</summary>
        public void Hide()
        {
            sequence?.Kill();
            gameObject.SetActive(false);
        }

        /// <summary>글과 색을 바꾸고 띠를 펼치며 창을 띄운다.</summary>
        /// <param name="title">제목</param>
        /// <param name="color">제목과 선 색</param>
        /// <param name="detail">제목 아래 한 줄</param>
        /// <param name="next">버튼 글자</param>
        /// <param name="showTrophies">트로피를 보일지, 아니면 하트를 보인다</param>
        private void Open(string title, Color color, string detail, string next, bool showTrophies)
        {
            titleText.text = title;
            titleText.color = color;
            detailText.text = detail;
            SetChanges(string.Empty, string.Empty);
            if (rankResult != null) rankResult.Hide();
            nextText.text = next;
            foreach (Image accent in accents) accent.color = color;
            trophyGroup.SetActive(showTrophies);
            heartGroup.SetActive(!showTrophies);
            gameObject.SetActive(true);
            sequence?.Kill();
            group.alpha = 0f;
            band.localScale = new Vector3(1f, 0f, 1f);
            sequence = DOTween.Sequence().SetUpdate(true)
                .Append(DOTween.To(() => group.alpha, value => group.alpha = value, 1f, OPEN_DURATION))
                .Join(band.DOScaleY(1f, OPEN_DURATION).SetEase(Ease.OutCubic));
        }

        /// <summary>클릭 소리를 내고 다음을 알린다.</summary>
        public void Next()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            OnNextClicked?.Invoke();
        }

        #endregion

        #region 하트와 트로피

        /// <summary>얻은 것과 잃은 것을 칸에 쓰고 빈 칸은 숨긴다.</summary>
        /// <param name="gain">얻은 것</param>
        /// <param name="loss">잃은 것</param>
        private void SetChanges(string gain, string loss)
        {
            gainText.text = gain;
            lossText.text = loss;
            gainText.transform.parent.gameObject.SetActive(gain.Length > 0);
            lossText.transform.parent.gameObject.SetActive(loss.Length > 0);
        }

        /// <summary>모은 만큼 트로피를 채우고 나머지는 어둡게 그린다.</summary>
        /// <param name="count">모은 수</param>
        private void DrawTrophies(int count)
        {
            for (int i = 0; i < trophies.Count; i++)
            {
                trophies[i].color = i < count ? Color.white : EmptyCupColor;
                trophies[i].rectTransform.localScale = Vector3.one;
            }
        }

        /// <summary>하트를 빈 하트로 바꾸고 그 자리에 깨진 두 쪽을 놓는다.</summary>
        /// <param name="lost">잃은 하트</param>
        private void Crack(Image lost)
        {
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_DEAD);
            lost.sprite = emptyHeart;
            lost.rectTransform.localRotation = Quaternion.identity;
            foreach (Image half in new[] { leftHalf, rightHalf })
            {
                half.rectTransform.position = lost.rectTransform.position;
                half.rectTransform.localRotation = Quaternion.identity;
                half.color = Color.white;
                half.gameObject.SetActive(true);
            }
        }

        /// <summary>깨진 한 쪽이 옆으로 벌어지며 돌고 떨어져 사라지게 한다.</summary>
        /// <param name="half">깨진 한 쪽</param>
        /// <param name="side">왼쪽 -1, 오른쪽 1</param>
        /// <returns>떨어지는 트윈</returns>
        private Tween Fall(Image half, float side)
        {
            Vector3 start = Vector3.zero;
            return DOTween.To(() => 0f, t =>
                {
                    half.rectTransform.localPosition = start + new Vector3(side * fallDistance.x * t, 40f * t - (fallDistance.y + 40f) * t * t, 0f);
                    half.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -side * 50f * t);
                    half.color = new Color(1f, 1f, 1f, 1f - t * t);
                }, 1f, fallDuration)
                .SetEase(Ease.Linear)
                .OnStart(() => start = half.rectTransform.localPosition);
        }

        #endregion
    }
}
