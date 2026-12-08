using System;

// InteractionController와 InteractionPromptGUI를 잇는다: 대상 변경 → 안내 표시 여부 갱신
public class InteractionPromptPresenter : IDisposable
{
    private readonly InteractionController interaction;
    private readonly InteractionPromptGUI view;

    /// <summary>안내를 숨긴 채 시작하고 대상 변경을 구독한다.</summary>
    /// <param name="interaction">대상을 찾는 상호작용 컨트롤러</param>
    /// <param name="view">안내를 그리는 뷰</param>
    public InteractionPromptPresenter(InteractionController interaction, InteractionPromptGUI view)
    {
        this.interaction = interaction;
        this.view = view;
        view.SetVisible(false);
        interaction.OnTargetChanged += view.SetVisible;
    }

    /// <summary>대상 변경 구독을 해제한다.</summary>
    public void Dispose()
    {
        if (interaction != null)
        {
            interaction.OnTargetChanged -= view.SetVisible;
        }
    }
}
