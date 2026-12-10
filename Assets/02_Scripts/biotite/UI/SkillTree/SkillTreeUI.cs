using UISystem;
using UnityEngine;

namespace SkillTree.UI
{
    // 스킬 트리 시트, 열려 있는 동안만 줌·팬 입력을 뷰에 연결한다
    public class SkillTreeUI : UIBase
    {
        [SerializeField] private SkillTreeView view;

        private InputController input;

        public SkillTreeView View => view;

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
    }
}
