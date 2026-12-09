using GameEvents;
using UnityEngine;

// 스킬 UI를 여는 책상, F로 상호작용하면 열기 요청 이벤트를 보낸다
public class SkillDesk : MonoBehaviour, IInteractable
{
    public string PromptText => "스킬 등록";

    /// <summary>스킬 UI 열기 요청을 보낸다.</summary>
    public void Interact()
    {
        Managers.Event.Publish(new SkillUIOpenRequestedEvent());
    }
}
