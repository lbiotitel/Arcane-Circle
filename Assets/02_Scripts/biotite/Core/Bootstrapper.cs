using Cysharp.Threading.Tasks;
using SceneSystem;
using UnityEngine;
using CastleSystem;

// Bootstrap 씬 진입점, Managers 초기화가 끝나면 첫 씬을 additive로 쌓는다
public class Bootstrapper : MonoBehaviour
{
    [SerializeField] private EScene firstScene = EScene.Title;
    [SerializeField] private FadeOverlay fadeOverlay;

    /// <summary>모든 Awake(Managers 초기화)가 끝난 뒤 첫 씬을 띄우기 시작한다.</summary>
    private void Start()
    {
        LoadFirstScene().Forget();
    }

    /// <summary>오버레이를 등록하고 상태이상 데이터를 올린 뒤 첫 씬의 라벨을 로드해 전환한다.</summary>
    /// <returns>작업</returns>
    private async UniTaskVoid LoadFirstScene()
    {
        Managers.Scene.SetOverlay(fadeOverlay);
        await StatusFactory.LoadAsync();
        SceneTransitionBuilder transition = Managers.Scene.NewTransition();
        if (firstScene != EScene.Title) transition.LoadResources(Defines.Resource.Label.RUN_COMMON);   // 판 씬부터 시험할 때
        await transition
            .LoadResources(firstScene.ToString())   // 라벨 이름은 씬 이름과 같다
            .LoadScene(firstScene)
            .RunAsync();
    }
}
