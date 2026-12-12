using UnityEngine;

// 플레이어가 든 무기를 만들어 화면 오른쪽에 붙이고, 전투 중에만 보이며 평타마다 휘두르게 한다
[RequireComponent(typeof(Player))]
public class WeaponController : MonoBehaviour
{
    [SerializeField] private Transform mount;   // 카메라 자식, 무기가 붙는 자리

    private Player player;

    public Weapon Current { get; private set; }
    public Transform CastPoint => Current != null ? Current.Tip : null;   // 무기가 없으면 null (발밑에서 시전)

    /// <summary>플레이어를 가져온다.</summary>
    private void Awake()
    {
        player = GetComponent<Player>();
    }

    /// <summary>전투 모드와 평타 알림을 구독한다 (시전기는 Player.Init에서 만들어진다).</summary>
    private void Start()
    {
        player.OnBattleChanged += HandleBattleChanged;
        player.Caster.OnBasicAttacked += HandleBasicAttacked;
        HandleBattleChanged(player.IsBattle);
    }

    /// <summary>구독을 푼다.</summary>
    private void OnDestroy()
    {
        player.OnBattleChanged -= HandleBattleChanged;
        if (player.Caster != null) player.Caster.OnBasicAttacked -= HandleBasicAttacked;
    }

    /// <summary>들고 있던 무기를 버리고 새 무기를 만들어 붙인다. 지금 모드에 맞춰 보이거나 숨긴다.</summary>
    /// <param name="prefab">들 무기 프리팹, null이면 맨손</param>
    public void Equip(Weapon prefab)
    {
        if (Current != null) Destroy(Current.gameObject);
        Current = prefab != null ? Instantiate(prefab, mount, false) : null;
        if (Current != null) HandleBattleChanged(player.IsBattle);
    }

    /// <summary>전투 중에만 무기를 보이고, 끌 때는 제자리로 돌린다.</summary>
    /// <param name="battle">전투 모드인지</param>
    private void HandleBattleChanged(bool battle)
    {
        if (Current == null) return;
        Current.ResetPose();
        Current.gameObject.SetActive(battle);
    }

    /// <summary>평타를 칠 때 무기를 휘두른다.</summary>
    private void HandleBasicAttacked()
    {
        if (Current != null && Current.gameObject.activeSelf) Current.PlayAttack();
    }
}
