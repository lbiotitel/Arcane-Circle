using GameEvents;
using Stats.UI;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace SkillTree.UI
{
    // 패시브 트리 시트, 열려 있는 동안만 줌·팬 입력을 뷰에 연결하고 오른쪽 위에 스탯 패널을 두며 닫기·스킬 등록·몬스터 도감 탭 버튼을 가진다
    public class SkillTreeUI : UIBase
    {
        [SerializeField] private SkillTreeView view;
        [SerializeField] private StatPanel statPanel;

        [SerializeField] private Button closeButton;
        [SerializeField] private Button skillTabButton;   // 스킬 등록 탭으로 바꾸는 버튼
        [SerializeField] private Button bestiaryTabButton;   // 몬스터 도감 탭으로 바꾸는 버튼

        private InputController input;

        public SkillTreeView View => view;
        public StatPanel StatPanel => statPanel;

        /// <summary>닫기·탭 버튼을 연결한다.</summary>
        private void Awake()
        {
            closeButton.onClick.AddListener(CloseSelf);
            skillTabButton.onClick.AddListener(HandleSkillTabClicked);
            bestiaryTabButton.onClick.AddListener(HandleBestiaryTabClicked);
        }

        /// <summary>닫기·탭 버튼 연결을 해제한다.</summary>
        private void OnDestroy()
        {
            closeButton.onClick.RemoveListener(CloseSelf);
            skillTabButton.onClick.RemoveListener(HandleSkillTabClicked);
            bestiaryTabButton.onClick.RemoveListener(HandleBestiaryTabClicked);
        }

        /// <summary>레이아웃으로 트리를 생성하고 입력 소스를 저장한다.</summary>
        /// <param name="layout">그릴 트리 레이아웃</param>
        /// <param name="input">줌·팬 입력 소스</param>
        public void Init(SkillTreeAsset layout, InputController input)
        {
            this.input = input;
            view.Build(layout);
        }

        /// <summary>줌·팬 입력을 구독한다.</summary>
        protected override void OnOpen()
        {
            input.OnScroll += view.Zoom;
            input.OnPan += view.Pan;
        }

        /// <summary>줌·팬 입력 구독을 해제한다.</summary>
        protected override void OnClose()
        {
            input.OnScroll -= view.Zoom;
            input.OnPan -= view.Pan;
        }

        /// <summary>스킬 등록 탭으로 바꿔 달라고 요청한다.</summary>
        private void HandleSkillTabClicked()
        {
            Managers.Event.Publish(new SkillUIOpenRequestedEvent());
        }

        /// <summary>몬스터 도감 탭으로 바꿔 달라고 요청한다.</summary>
        private void HandleBestiaryTabClicked()
        {
            Managers.Event.Publish(new BestiaryOpenRequestedEvent());
        }
    }
}
