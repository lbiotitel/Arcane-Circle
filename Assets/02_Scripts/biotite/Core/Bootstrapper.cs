using Cysharp.Threading.Tasks;
using SceneSystem;
using UnityEngine;

// Bootstrap 씬 진입점, Managers 초기화가 끝나면 첫 씬을 additive로 쌓는다
public class Bootstrapper : MonoBehaviour
{
    [SerializeField] private EScene firstScene = EScene.Title;
    [SerializeField] private FadeOverlay fadeOverlay;

    /// <summary>모든 Awake(Managers 초기화)가 끝난 뒤 오버레이를 등록하고 데이터·UI·오디오·프리팹 라벨을 로드해 첫 씬으로 전환한다.</summary>
    private void Start()
    {
        Managers.Scene.SetOverlay(fadeOverlay);
        Managers.Scene.NewTransition()
            .LoadResources(Defines.Resource.Label.DATA)
            .LoadResources(Defines.Resource.Label.UI)
            .LoadResources(Defines.Resource.Label.AUDIO)
            .LoadResources(Defines.Resource.Label.PREFAB)
            .LoadScene(firstScene)
            .RunAsync()
            .Forget();
    }
}
