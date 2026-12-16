using Cysharp.Threading.Tasks;
using SceneSystem;
using UnityEngine;

// Bootstrap 씬 진입점, Managers 초기화가 끝나면 첫 씬을 additive로 쌓는다
public class Bootstrapper : MonoBehaviour
{
    [SerializeField] private EScene firstScene = EScene.Title;
    [SerializeField] private FadeOverlay fadeOverlay;

    /// <summary>모든 Awake(Managers 초기화)가 끝난 뒤 오버레이를 등록하고 첫 씬의 라벨을 로드해 전환한다.</summary>
    private void Start()
    {
        Managers.Scene.SetOverlay(fadeOverlay);
        Managers.Scene.NewTransition()
            .LoadResources(firstScene.ToString())   // 라벨 이름은 씬 이름과 같다
            .LoadScene(firstScene)
            .RunAsync()
            .Forget();
    }
}
