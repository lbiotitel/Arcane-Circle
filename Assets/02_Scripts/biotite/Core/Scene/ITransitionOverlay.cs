using Cysharp.Threading.Tasks;

namespace SceneSystem
{
    // 씬 전환 동안 화면을 가리는 오버레이 (로딩 화면)
    public interface ITransitionOverlay
    {
        /// <summary>오버레이를 표시하고 화면을 다 가릴 때까지 기다린다.</summary>
        public UniTask ShowAsync();

        /// <summary>오버레이를 숨기고 다 사라질 때까지 기다린다.</summary>
        public UniTask HideAsync();
    }
}
