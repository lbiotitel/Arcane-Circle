using Cysharp.Threading.Tasks;
using SceneSystem;
using UnityEngine;

// 씬 전환 동안 화면을 검게 덮는 페이드 오버레이, Bootstrap 씬에 둔다
public class FadeOverlay : MonoBehaviour, ITransitionOverlay
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private int holdMilliseconds = 500;

    /// <summary>시작할 때 투명하게 두고 입력을 막지 않게 한다.</summary>
    private void Awake()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
    }

    /// <summary>화면을 검게 덮고 잠시 기다린다.</summary>
    public async UniTask ShowAsync()
    {
        canvasGroup.blocksRaycasts = true;
        await FadeAsync(0f, 1f);
        await UniTask.Delay(holdMilliseconds, ignoreTimeScale: true, cancellationToken: destroyCancellationToken);
    }

    /// <summary>검은 화면을 걷어 내고 입력을 다시 받는다.</summary>
    public async UniTask HideAsync()
    {
        await FadeAsync(1f, 0f);
        canvasGroup.blocksRaycasts = false;
    }

    /// <summary>fadeDuration 동안 alpha를 from에서 to로 바꾼다.</summary>
    /// <param name="from">시작 alpha</param>
    /// <param name="to">끝 alpha</param>
    private async UniTask FadeAsync(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
            await UniTask.Yield(destroyCancellationToken);
        }
        canvasGroup.alpha = to;
    }
}
