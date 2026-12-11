using Stats;
using UnityEngine;

// 플레이어 프리팹과 초기 스탯 값, PlayerFactory가 이걸로 플레이어를 만든다
[CreateAssetMenu(fileName = "PlayerData", menuName = "Player/Player Data")]
public class PlayerData : ScriptableObject
{
    [SerializeField] private Player prefab;
    [SerializeField] private StatBlock statBlock = new StatBlock();   // 플레이어 초기 스탯, 빠진 스탯은 공용 기본값

    public Player Prefab => prefab;
    public StatBlock Stats => statBlock;
}
