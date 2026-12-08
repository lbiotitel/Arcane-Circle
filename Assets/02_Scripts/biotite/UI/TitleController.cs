using Cysharp.Threading.Tasks;
using SceneSystem;
using UnityEngine;
using UnityEngine.UI;

// 타이틀 씬 진입점, 시작 버튼을 누르면 GameScene으로 전환한다
public class TitleController : MonoBehaviour
{
    [SerializeField] private Button gameStartButton;

    /// <summary>시작 버튼에 클릭 리스너를 코드로 연결한다.</summary>
    private void Awake()
    {
        gameStartButton.onClick.AddListener(OnGameStartClicked);
    }

    /// <summary>GameScene을 로드하고 Title을 언로드한다. 연타는 무시한다.</summary>
    private void OnGameStartClicked()
    {
        if (Managers.Scene.IsTransitioning)
        {
            return;
        }
        gameStartButton.interactable = false;
        Managers.Scene.NewTransition()
            .WithOverlay()
            .LoadScene(EScene.GameScene)
            .UnloadScene(EScene.Title)
            .RunAsync()
            .Forget();
    }
}
