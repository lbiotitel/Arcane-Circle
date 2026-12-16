using System.Collections.Generic;
using Combat;
using UnityEngine;
using UnityEngine.Pool;

// 맞은 월드 위치를 화면 좌표로 바꿔 데미지 숫자를 풀에서 꺼내 띄우고 연출이 끝나면 돌려받는다, 같은 대상의 피해는 잠깐 모아 한 번에 띄운다
public class DamageTextSpawner : MonoBehaviour
{
    [SerializeField] private DamageText prefab;
    [SerializeField] private RectTransform root;   // 숫자를 붙일 화면 공간 부모 (HUD 캔버스 아래)

    [SerializeField, Min(0f)] private float gatherTime = 0.5f;   // 같은 대상의 피해를 모으는 시간 (초)
    private readonly List<GatheredDamage> gathered = new List<GatheredDamage>();

    private ObjectPool<DamageText> pool;

    // 한 대상에게 모으는 중인 피해
    private class GatheredDamage
    {
        public Transform Target;
        public Vector3 Position;   // 대상이 사라져도 띄울 마지막 위치
        public bool PlayerHit;
        public double Amount;
        public bool IsCritical;
        public float TimeLeft;
    }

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

    /// <summary>다 모은 피해를 띄운다.</summary>
    private void Update()
    {
        for (int i = gathered.Count - 1; i >= 0; i--)
        {
            GatheredDamage entry = gathered[i];
            if (entry.Target != null) entry.Position = entry.Target.position;
            entry.TimeLeft -= Time.deltaTime;
            if (entry.TimeLeft > 0f) continue;
            gathered.RemoveAt(i);
            Show(entry.Position, new DamageResult(entry.Amount, entry.IsCritical, false), entry.PlayerHit);
        }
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
    /// <param name="scale">숫자 크기 비율</param>
    public void Show(Vector3 worldPosition, DamageResult result, bool playerHit = false, float scale = 1f)
    {
        Vector3 screen = Camera.main.WorldToScreenPoint(worldPosition);
        if (screen.z <= 0f)
        {
            return;
        }
        ShowOnScreen(screen, result, playerHit, scale);
    }

    /// <summary>같은 대상이 받은 피해를 모아 두었다가 한 번에 띄운다.</summary>
    /// <param name="target">맞은 기물이나 요새의 위치</param>
    /// <param name="result">받은 피해</param>
    /// <param name="playerHit">우리 편이 맞은 피해인지</param>
    public void Gather(Transform target, DamageResult result, bool playerHit)
    {
        GatheredDamage entry = gathered.Find(damage => damage.Target == target);
        if (entry == null)
        {
            entry = new GatheredDamage { Target = target, Position = target.position, PlayerHit = playerHit, TimeLeft = gatherTime };
            gathered.Add(entry);
        }
        entry.Amount += result.Amount;
        entry.IsCritical |= result.IsCritical;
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
