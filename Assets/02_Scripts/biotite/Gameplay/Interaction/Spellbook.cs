using Items;
using UnityEngine;
using UnityEngine.UI;

// 들고 왼쪽 클릭으로 사용하는 마법서, 표지에 담긴 스킬의 아이콘을 보여 준다
public class Spellbook : PickableItem, IUsable
{
    [SerializeField] private Image coverIcon;   // 표지 윗면 중앙의 아이콘 (World Space Canvas)
    [SerializeField] private GameObject learnEffect;     // 익힐 때 책 자리에서 낼 파티클
    [SerializeField] private float learnEffectLifetime = 2f;   // 파티클을 지울 때까지의 시간 (초)

    /// <summary>표지 아이콘을 데이터의 스킬 아이콘으로 맞춘다.</summary>
    private void Start()
    {
        RefreshCover();
    }

    /// <summary>에디터에서 데이터를 바꿔도 표지 아이콘이 바로 보이게 한다.</summary>
    private void OnValidate()
    {
        RefreshCover();
    }

    /// <summary>담긴 스킬을 익히고 파티클을 낸 뒤 마법서를 없앤다. 이미 익혔거나 스킬이 없으면 그대로 둔다.</summary>
    /// <returns>익혀서 마법서가 없어졌는지</returns>
    public bool Use()
    {
        if (!(Data is SpellBookData book) || book.Skill == null)
        {
            Logger.LogWarning($"[Spellbook] {name} has no skill.");
            return false;
        }
        if (!Managers.Player.Skills.TryLearn(book.Skill))
        {
            Logger.Log($"[Spellbook] {book.Skill.DisplayName} is already learned.");
            return false;
        }
        if (learnEffect != null)
        {
            GameObject effect = Instantiate(learnEffect, transform.position, Quaternion.identity);
            Destroy(effect, learnEffectLifetime);
        }
        Destroy(gameObject);
        return true;
    }

    /// <summary>스킬 아이콘이 있으면 표지에 붙이고, 없으면 숨긴다.</summary>
    private void RefreshCover()
    {
        if (coverIcon == null)
        {
            return;
        }
        Sprite icon = Data is SpellBookData book && book.Skill != null ? book.Skill.Icon : null;
        coverIcon.sprite = icon;
        coverIcon.enabled = icon != null;
    }
}
