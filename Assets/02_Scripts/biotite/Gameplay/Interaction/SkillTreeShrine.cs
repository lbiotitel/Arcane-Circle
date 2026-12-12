using GameEvents;
using UnityEngine;

// 패시브 트리를 여는 마나 구슬 받침대, F로 상호작용하면 열기 요청 이벤트를 보낸다
public class SkillTreeShrine : MonoBehaviour, IInteractable
{
    public string PromptText => "패시브 트리";

    /// <summary>패시브 트리 열기 요청을 보낸다.</summary>
    public void Interact()
    {
        Managers.Event.Publish(new SkillTreeOpenRequestedEvent());
    }
}
