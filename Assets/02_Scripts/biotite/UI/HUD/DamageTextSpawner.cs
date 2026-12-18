using Combat;
using UnityEngine;
using UnityEngine.Pool;

// 맞은 월드 위치를 화면 좌표로 바꿔 데미지 숫자를 풀에서 꺼내 띄우고 연출이 끝나면 돌려받는다
public class DamageTextSpawner : MonoBehaviour
{
    [SerializeField] private DamageText prefab;
    [SerializeField] private RectTransform root;   // 숫자를 붙일 화면 공간 부모 (HUD 캔버스 아래)

    [SerializeField, Range(0.1f, 1f)] private float smallScale = 0.55f;   // 병사 피해와 화상·독 숫자의 크기 비율

    private ObjectPool<DamageText> pool;

    /// <summary>데미지 숫자 풀을 만든다.</summary>
    private void Awake()
    {
        pool = new ObjectPool<DamageText>(
            () => Instantiate(prefab, root, false),
            text => text.gameObject.SetActive(true),
            text => text.gameObject.SetActive(false),
            text =>
            {
                if (text != null)
                {
                    Destroy(text.gameObject);   // 씬 종료로 먼저 파괴됐으면 건너뛴다
                }
            });
    }

    /// <summary>풀을 비우고 숫자 오브젝트를 없앤다.</summary>
    private void OnDestroy()
    {
        pool?.Dispose();
    }

    /// <summary>맞은 월드 위치의 화면 좌표에 피해 숫자를 띄운다. 카메라 뒤면 띄우지 않는다.</summary>
    /// <param name="worldPosition">맞은 월드 위치</param>
    /// <param name="result">표시할 피해 결과</param>
    /// <param name="playerHit">우리 편이 맞은 피해인지</param>
    /// <param name="small">작게 띄울지 (화상·독은 늘 작다)</param>
    public void Show(Vector3 worldPosition, DamageResult result, bool playerHit = false, bool small = false)
    {
        Vector3 screen = Camera.main.WorldToScreenPoint(worldPosition);
        if (screen.z <= 0f)
        {
            return;
        }
        ShowOnScreen(screen, result, playerHit, small || result.Kind != EDamageKind.Normal ? smallScale : 1f);
    }

    /// <summary>화면 좌표에 바로 피해 숫자를 띄운다.</summary>
    /// <param name="screenPosition">띄울 화면 좌표 (px)</param>
    /// <param name="result">표시할 피해 결과</param>
    /// <param name="playerHit">플레이어가 맞은 피해인지</param>
    /// <param name="scale">숫자 크기 비율</param>
    public void ShowOnScreen(Vector2 screenPosition, DamageResult result, bool playerHit, float scale = 1f)
    {
        pool.Get().Play(screenPosition, result, playerHit, scale, Release);
    }

    /// <summary>연출이 끝난 숫자를 풀에 돌려준다.</summary>
    /// <param name="text">반납할 숫자</param>
    private void Release(DamageText text)
    {
        pool.Release(text);
    }
}
