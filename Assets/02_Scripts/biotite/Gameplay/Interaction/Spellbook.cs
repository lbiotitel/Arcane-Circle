using Items;
using UnityEngine;

// 들고 왼쪽 클릭으로 사용하는 마법서, 표지에 담긴 스킬의 아이콘을 보여 준다
public class Spellbook : PickableItem, IUsable
{
    [SerializeField] private SpriteRenderer coverIcon;   // 표지 윗면 중앙의 아이콘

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

    /// <summary>마법서를 사용한다 (지금은 로그만 남긴다).</summary>
    public void Use()
    {
        Logger.Log("[Spellbook] 사용");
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
