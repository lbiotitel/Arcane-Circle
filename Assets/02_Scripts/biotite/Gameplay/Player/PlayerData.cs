using Skills;
using Stats;
using UnityEngine;

// 플레이어 프리팹과 초기 스탯·기본 평타·시작 무기, PlayerFactory가 이걸로 플레이어를 만든다
[CreateAssetMenu(fileName = "PlayerData", menuName = "Player/Player Data")]
public class PlayerData : ScriptableObject
{
    [SerializeField] private Player prefab;
    [SerializeField] private StatBlock statBlock = new StatBlock();   // 플레이어 초기 스탯, 빠진 스탯은 공용 기본값
    [SerializeField] private BasicAttackSkillData basicAttack;        // 평타 슬롯이 비었을 때 끼울 기본 평타
    [SerializeField] private Weapon startWeapon;                      // 처음 드는 무기 프리팹

    [SerializeField] private string className = "마법사";   // 스탯 패널에 보일 클래스 이름
    [SerializeField] private Sprite classIcon;

    public Player Prefab => prefab;
    public StatBlock Stats => statBlock;
    public BasicAttackSkillData BasicAttack => basicAttack;
    public Weapon StartWeapon => startWeapon;
    public string ClassName => className;
    public Sprite ClassIcon => classIcon;
}
