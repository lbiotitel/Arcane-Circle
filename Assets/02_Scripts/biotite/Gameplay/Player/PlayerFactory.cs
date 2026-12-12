using UnityEngine;
using UnityEngine.SceneManagement;

// 플레이어 데이터를 읽어 플레이어를 월드에 만들고 초기화한다
public static class PlayerFactory
{
    /// <summary>PlayerData의 프리팹을 position에 만들고 초기 스탯으로 초기화한 뒤 생성 이벤트를 보낸다.</summary>
    /// <param name="position">발 기준 생성 위치</param>
    /// <param name="rotation">생성 회전</param>
    /// <param name="scene">플레이어를 둘 씬 (그 씬이 내려갈 때 함께 사라진다)</param>
    /// <returns>만든 플레이어</returns>
    public static Player Create(Vector3 position, Quaternion rotation, Scene scene)
    {
        PlayerData data = Managers.Resource.Get<PlayerData>(Defines.Resource.Data.PLAYER_DATA);
        Player player = Object.Instantiate(data.Prefab, position, rotation);
        SceneManager.MoveGameObjectToScene(player.gameObject, scene);   // 활성 씬(Bootstrap)에 남지 않게
        player.name = data.Prefab.name;
        player.Init(data);
        Managers.Event.Publish(new GameEvents.PlayerSpawnedEvent { Player = player });
        return player;
    }
}
