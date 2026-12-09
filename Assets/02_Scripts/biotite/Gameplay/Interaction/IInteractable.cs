// 플레이어가 바라보고 F로 사용하는 고정 물체
public interface IInteractable
{
    public string PromptText => "상호작용";   // F 안내 문구, 구현하면 그 문구로 바뀐다

    /// <summary>물체와 상호작용한다.</summary>
    void Interact();
}
