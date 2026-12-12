using Cysharp.Threading.Tasks;
using Enemies;
using Maps.UI;
using SceneSystem;
using UISystem;
using UnityEngine;

// 배틀씬 진입점, 오두막의 플레이어를 받아 전장을 연결해 던전 지도에서 고른 던전으로 판을 시작하고, 전투가 끝나면 배틀씬을 내린다 (M키 지도도 맡는다)
public class BattleController : MonoBehaviour
{
    [SerializeField] private StageController stage;   // 지도 진행과 단계
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private RewardSpawner rewardSpawner;

    private Player player;   // 오두막 씬에 있는 플레이어 (위치만 전장으로 옮겨 쓴다)

    private MapPresenter mapPresenter;   // M키로 열 때마다 새로 만든다
    private MapUI mapUI;

    /// <summary>오두막의 플레이어를 찾아 단계·스포너에 넘기고 입력·전투 모드를 구독한 뒤 고른 던전으로 판을 시작한다.</summary>
    private void Start()
    {
        player = FindFirstObjectByType<Player>();
        stage.Init(player);   // 스포너가 적을 세우기 전에 첫 단계를 넘긴다
        enemySpawner.Init(player);
        rewardSpawner.Init(player);
        player.Input.OnMapToggle += OnMapToggle;
        player.OnBattleChanged += HandleBattleChanged;
        stage.StartRun(Managers.Player.SelectedDungeon);
    }

    /// <summary>구독을 해제하고 열어 둔 지도를 닫는다.</summary>
    private void OnDestroy()
    {
        mapPresenter?.Dispose();
        if (mapUI != null && mapUI.IsOpen) Managers.UI?.Sheet.Close(mapUI);
        if (player == null) return;
        player.Input.OnMapToggle -= OnMapToggle;
        player.OnBattleChanged -= HandleBattleChanged;
    }

    /// <summary>전투에서 나오면(정산 후 복귀) 배틀씬을 내린다.</summary>
    /// <param name="battle">전투 모드인지</param>
    private void HandleBattleChanged(bool battle)
    {
        if (battle) return;
        UnloadAsync().Forget();
    }

    /// <summary>진행 중인 전환이 끝나기를 기다린 뒤 배틀씬을 내린다.</summary>
    private async UniTaskVoid UnloadAsync()
    {
        await UniTask.WaitUntil(() => !Managers.Scene.IsTransitioning);
        Managers.Scene.NewTransition().UnloadScene(EScene.BattleScene).RunAsync().Forget();
    }

    /// <summary>전투 중이고 지도가 있으면 지도 시트를 보기 전용으로 열고, 열려 있으면 닫는다.</summary>
    private void OnMapToggle()
    {
        if (mapUI != null && mapUI.IsOpen)
        {
            Managers.UI.Sheet.Close(mapUI);
            return;
        }
        if (stage.Map == null || !player.IsBattle) return;
        mapPresenter?.Dispose();
        mapUI = Managers.UI.Sheet.Open<MapUI>();
        mapUI.SetClosable(true);
        mapPresenter = new MapPresenter(stage.Map, mapUI);
    }
}
