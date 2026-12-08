// 들고 왼쪽 클릭으로 사용하는 마법서
public class Spellbook : PickableItem, IUsable
{
    /// <summary>마법서를 사용한다 (지금은 로그만 남긴다).</summary>
    public void Use()
    {
        Logger.Log("[Spellbook] 사용");
    }
}
