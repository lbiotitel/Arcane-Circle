using Combat;
using UnityEngine;
using UnityEngine.Pool;

// 데미지 숫자를 풀에서 꺼내 띄우고 연출이 끝나면 돌려받는다
public class DamageTextSpawner : MonoBehaviour
{
    [SerializeField] private DamageText prefab;

    private ObjectPool<DamageText> pool;

    /// <summary>데미지 숫자 풀을 만든다.</summary>
    private void Awake()
    {
        pool = new ObjectPool<DamageText>(
            () => Instantiate(prefab, transform),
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

    /// <summary>위치에 피해 숫자를 띄운다.</summary>
    /// <param name="position">띄울 월드 위치</param>
    /// <param name="result">표시할 피해 결과</param>
    public void Show(Vector3 position, DamageResult result)
    {
        pool.Get().Play(position, result, Release);
    }

    /// <summary>연출이 끝난 숫자를 풀에 돌려준다.</summary>
    /// <param name="text">반납할 숫자</param>
    private void Release(DamageText text)
    {
        pool.Release(text);
    }
}
