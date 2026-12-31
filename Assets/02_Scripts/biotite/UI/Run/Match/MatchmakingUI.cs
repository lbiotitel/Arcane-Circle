using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RunSystem;
using CastleSystem;

namespace UISystem
{
    // 매칭 팝업, 매칭을 누르면 화면을 덮어 맞댄 칼을 돌리고, 찾으면 두 성과 이름을 마주 세운다
    public class MatchmakingUI : UIBase
    {
        private const float SPIN_SPEED = 240f;     // 맞댄 칼이 도는 속도 (도/초)
        private const float LEFT_YAW = -45f;       // 우리 성을 찍는 각도, 앞(+x)이 화면 오른쪽 아래를 본다 (도)
        private const float RIGHT_YAW = 45f;       // 상대 성을 찍는 각도, 앞(-x)이 화면 왼쪽 아래를 본다 (도)
        private const float VS_DELAY = 0.3f;       // 매칭 완료 뒤 VS가 나타나기까지 (초)
        private const float VS_FADE = 0.2f;        // VS가 나타나는 시간 (초)

        [SerializeField] private GameObject searchingGroup;
        [SerializeField] private RectTransform swordIcon;   // 찾는 동안 세로축으로 도는 맞댄 칼
        [SerializeField] private Button cancelButton;

        [SerializeField] private GameObject foundGroup;
        [SerializeField] private Image leftEmblem;
        [SerializeField] private TMP_Text leftName;
        [SerializeField] private TMP_Text leftFaction;
        [SerializeField] private Image leftCorners;     // 명판 모서리 꺾쇠, 종족 색
        [SerializeField] private CastleCameraView leftView;
        [SerializeField] private Image rightEmblem;
        [SerializeField] private TMP_Text rightName;
        [SerializeField] private TMP_Text rightFaction;
        [SerializeField] private Image rightCorners;
        [SerializeField] private CastleCameraView rightView;
        [SerializeField] private CanvasGroup vsGroup;   // VS 글과 그림자

        public event Action OnCancelClicked;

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

        /// <summary>찾는 동안 맞댄 칼을 세로축으로 돌린다.</summary>
        private void Update()
        {
            if (searchingGroup.activeSelf) swordIcon.Rotate(0f, SPIN_SPEED * Time.unscaledDeltaTime, 0f);
        }

        /// <summary>화면을 덮고 맞댄 칼을 보여 주며 매칭 소리를 낸다.</summary>
        /// <param name="isCancellable">취소 버튼을 보이고 취소를 받을지</param>
        public void ShowSearching(bool isCancellable)
        {
            cancelButton.gameObject.SetActive(isCancellable);
            searchingGroup.SetActive(true);
            foundGroup.SetActive(false);
            swordIcon.localRotation = Quaternion.identity;
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_START_MATCHING);
        }

        /// <summary>두 성과 이름을 마주 세운다 (이때부터는 취소할 수 없다).</summary>
        /// <param name="mineName">우리 이름</param>
        /// <param name="mine">우리 종족</param>
        /// <param name="myCastle">우리 성</param>
        /// <param name="theirName">상대 이름</param>
        /// <param name="theirs">상대 종족</param>
        /// <param name="theirCastle">상대 성</param>
        public void ShowFound(string mineName, FactionData mine, CastleController myCastle, string theirName, FactionData theirs, CastleController theirCastle)
        {
            searchingGroup.SetActive(false);
            foundGroup.SetActive(true);
            ShowSide(leftEmblem, leftName, leftFaction, leftCorners, mineName, mine);
            ShowSide(rightEmblem, rightName, rightFaction, rightCorners, theirName, theirs);
            leftView.Show(myCastle, LEFT_YAW);
            rightView.Show(theirCastle, RIGHT_YAW);
            PlayVs();
        }

        /// <summary>닫히기 전에 카메라와 연출을 끈다.</summary>
        protected override void OnClose()
        {
            vsSequence?.Kill();
            leftView.Hide();
            rightView.Hide();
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

        /// <summary>클릭 소리를 내고 취소한다.</summary>
        private void HandleCancel()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            OnBack();
        }

        /// <summary>취소 버튼이 보일 때만 취소를 알린다 (상대를 찾은 뒤와 취소할 수 없는 매칭에서는 무시하고, 닫는 것은 연 쪽이 한다).</summary>
        protected internal override void OnBack()
        {
            if (cancelButton.isActiveAndEnabled) OnCancelClicked?.Invoke();
        }
    }
}
