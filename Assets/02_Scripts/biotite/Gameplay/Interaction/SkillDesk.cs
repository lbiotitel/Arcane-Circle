using GameEvents;
using UnityEngine;

// 패시브 트리·스킬 등록 시트를 여는 책상, F로 상호작용하면 패시브 트리 탭부터 열어 달라고 요청한다
public class SkillDesk : MonoBehaviour, IInteractable
{
    public string PromptText => "스킬 · 패시브 트리";

    /// <summary>패시브 트리 탭 열기 요청을 보낸다.</summary>
    public void Interact()
    {
        Managers.Event.Publish(new SkillTreeOpenRequestedEvent());
    }
}
