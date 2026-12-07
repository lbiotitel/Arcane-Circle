using UISystem;
using UnityEngine;

namespace SkillTree.UI
{
    // 스킬 트리 시트, 열려 있는 동안만 줌·팬 입력을 뷰에 연결한다
    public class SkillTreeUI : UIBase
    {
        [SerializeField] private SkillTreeView view;

        private InputController input;

        /// <summary>런타임으로 트리를 그리고 입력 소스를 저장한다.</summary>
        /// <param name="runtime">표시할 스킬 트리 런타임</param>
        /// <param name="input">줌·팬 입력 소스</param>
        public void Init(SkillTreeRuntime runtime, InputController input)
        {
            this.input = input;
            view.Init(runtime);
        }

        /// <summary>트리 화면을 런타임 상태로 갱신한다.</summary>
        public void Refresh()
        {
            view.Refresh();
        }

        /// <summary>줌·팬 입력을 구독한다.</summary>
        protected override void OnOpen()
        {
            input.OnZoom += view.Zoom;
            input.OnPan += view.Pan;
        }

        /// <summary>줌·팬 입력 구독을 해제한다.</summary>
        protected override void OnClose()
        {
            input.OnZoom -= view.Zoom;
            input.OnPan -= view.Pan;
        }
    }
}
