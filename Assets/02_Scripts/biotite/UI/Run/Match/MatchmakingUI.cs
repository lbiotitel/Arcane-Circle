using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RunSystem;
using WagonSystem;

namespace UISystem
{
    // 매칭을 누르면 화면을 덮어 찾는 중을 보여 주고, 찾으면 두 요새와 이름을 마주 세운다
    public class MatchmakingUI : MonoBehaviour
    {
        private const float DOT_INTERVAL = 0.4f;   // 찾는 중 점이 늘어나는 간격 (초)
        private const float VS_DELAY = 0.3f;       // 매칭 완료 뒤 VS가 나타나기까지 (초)
        private const float VS_FADE = 0.2f;        // VS가 나타나는 시간 (초)

        [SerializeField] private GameObject searchingGroup;
        [SerializeField] private TMP_Text searchingText;
        [SerializeField] private Button cancelButton;

        [SerializeField] private GameObject foundGroup;
        [SerializeField] private Image leftEmblem;
        [SerializeField] private TMP_Text leftName;
        [SerializeField] private TMP_Text leftFaction;
        [SerializeField] private Image leftCorners;     // 명판 모서리 꺾쇠, 종족 색
        [SerializeField] private FortressCameraView leftView;
        [SerializeField] private Image rightEmblem;
        [SerializeField] private TMP_Text rightName;
        [SerializeField] private TMP_Text rightFaction;
        [SerializeField] private Image rightCorners;
        [SerializeField] private FortressCameraView rightView;
        [SerializeField] private CanvasGroup vsGroup;   // VS 글과 그림자

        public event Action OnCancelClicked;

        private float dotTimer;
        private int dots;
        private Sequence vsSequence;

        /// <summary>취소 버튼을 연결한다.</summary>
        private void Awake()
        {
            cancelButton.onClick.AddListener(HandleCancel);
        }

        /// <summary>취소 버튼 연결을 풀고 연출을 멈춘다.</summary>
        private void OnDestroy()
        {
            vsSequence?.Kill();
            cancelButton.onClick.RemoveListener(HandleCancel);
        }

        /// <summary>찾는 중 글의 점을 움직인다.</summary>
        private void Update()
        {
            if (!searchingGroup.activeSelf) return;
            dotTimer += Time.unscaledDeltaTime;
            if (dotTimer < DOT_INTERVAL) return;
            dotTimer = 0f;
            dots = (dots + 1) % 4;
            searchingText.text = "매칭 기다리는 중" + new string('.', dots);
        }

        /// <summary>화면을 덮고 찾는 중을 보여 준다.</summary>
        public void ShowSearching()
        {
            gameObject.SetActive(true);
            searchingGroup.SetActive(true);
            foundGroup.SetActive(false);
            dots = 0;
            dotTimer = 0f;
            searchingText.text = "매칭 기다리는 중";
        }

        /// <summary>두 요새와 이름을 마주 세운다 (이때부터는 취소할 수 없다).</summary>
        /// <param name="mineName">우리 이름</param>
        /// <param name="mine">우리 종족</param>
        /// <param name="myWagon">우리 요새</param>
        /// <param name="theirName">상대 이름</param>
        /// <param name="theirs">상대 종족</param>
        /// <param name="theirWagon">상대 요새</param>
        public void ShowFound(string mineName, FactionData mine, RunnerWagon myWagon, string theirName, FactionData theirs, RunnerWagon theirWagon)
        {
            searchingGroup.SetActive(false);
            foundGroup.SetActive(true);
            ShowSide(leftEmblem, leftName, leftFaction, leftCorners, mineName, mine);
            ShowSide(rightEmblem, rightName, rightFaction, rightCorners, theirName, theirs);
            leftView.Show(myWagon);
            rightView.Show(theirWagon);
            PlayVs();
        }

        /// <summary>카메라와 연출을 끄고 닫는다.</summary>
        public void Hide()
        {
            vsSequence?.Kill();
            leftView.Hide();
            rightView.Hide();
            gameObject.SetActive(false);
        }

        /// <summary>VS를 잠시 뒤 제자리에서 나타나게 한다 (움직이지 않는다).</summary>
        private void PlayVs()
        {
            vsSequence?.Kill();
            vsGroup.alpha = 0f;
            vsSequence = DOTween.Sequence().SetUpdate(true)
                .AppendInterval(VS_DELAY)
                .Append(DOTween.To(() => vsGroup.alpha, alpha => vsGroup.alpha = alpha, 1f, VS_FADE));
        }

        /// <summary>한쪽의 얼굴·이름·종족·배치를 그린다.</summary>
        /// <param name="emblem">얼굴 그림</param>
        /// <param name="nameText">이름 글</param>
        /// <param name="factionText">종족 글</param>
        /// <param name="corners">명판 꺾쇠</param>
        /// <param name="playerName">이름</param>
        /// <param name="faction">종족, 모르면 null</param>
        private static void ShowSide(Image emblem, TMP_Text nameText, TMP_Text factionText, Image corners, string playerName, FactionData faction)
        {
            nameText.text = playerName;
            factionText.text = faction != null ? faction.DisplayName : string.Empty;
            factionText.color = corners.color = faction != null ? FactionStyle.GetColor(faction.Faction) : Color.white;
            emblem.sprite = faction != null ? faction.Emblem : null;
            emblem.enabled = emblem.sprite != null;
        }

        /// <summary>찾는 중일 때만 취소를 알린다.</summary>
        private void HandleCancel()
        {
            if (searchingGroup.activeSelf) OnCancelClicked?.Invoke();
        }
    }
}
