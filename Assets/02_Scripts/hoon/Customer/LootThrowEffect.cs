using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Customer
{
    // 전리품 판매 연출: 플레이어 몸쪽에서 아이콘을 손님에게 촤라락 던지고, 닿을 때마다 손님 머리 위 골드 숫자를 올린다
    public class LootThrowEffect : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer iconTemplate;        // 복제해 던질 아이콘 빌보드 (꺼 둔다)
        [SerializeField] private TMP_Text goldLabel;                 // 손님 머리 위 골드 숫자 (꺼 둔다)
        [SerializeField] private Vector3 startOffset = new Vector3(0f, -0.4f, 0.5f);   // 카메라 기준 던지기 시작점
        [SerializeField] private float targetHeight = 1.1f;          // 손님 위치에서 아이콘이 닿을 높이
        [SerializeField] private float labelHeight = 2.0f;           // 손님 위치에서 골드 숫자 높이
        [SerializeField] private float throwDuration = 1.5f;         // 개수와 상관없이 모두 던지는 데 걸리는 시간 (초)
        [SerializeField] private Ease throwEase = Ease.OutQuad;      // 던지는 시각 분포, OutQuad면 처음엔 띄엄띄엄 갈수록 빠르게
        [SerializeField] private float flightDuration = 0.35f;
        [SerializeField] private float jumpPower = 0.5f;
        [SerializeField] private float totalHoldTime = 0.6f;         // 마지막에 합계를 보여 주는 시간
        [SerializeField] private string throwSfxKey;                 // 던질 때 효과음, 비우면 소리 없음
        [SerializeField] private string coinSfxKey;                  // 닿을 때 효과음, 비우면 소리 없음
        [SerializeField] private string totalSfxKey;                 // 합계 효과음, 비우면 소리 없음
        [SerializeField] private float sfxMinGap = 0.05f;            // 던짐·닿음 효과음을 다시 낼 최소 간격 (초)

        private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        private double shownGold;
        private float lastThrowSfxTime = float.MinValue;
        private float lastCoinSfxTime = float.MinValue;

        /// <summary>아이콘을 개수만큼 정해진 시간 안에 모두 던지고 닿을 때마다 몫을 알린 뒤, 합계를 보여 주고 끝낸다.</summary>
        /// <param name="icon">전리품 아이콘</param>
        /// <param name="count">던질 개수</param>
        /// <param name="gold">받을 골드 합계</param>
        /// <param name="target">손님</param>
        /// <param name="onGold">아이콘 하나가 닿을 때 받을 골드 몫</param>
        /// <returns>연출이 끝나면 완료되는 작업</returns>
        public async UniTask PlayAsync(Sprite icon, int count, double gold, Transform target, Action<double> onGold)
        {
            shownGold = 0d;
            goldLabel.transform.position = target.position + Vector3.up * labelHeight;
            goldLabel.text = "+0G";
            goldLabel.transform.localScale = Vector3.one;
            goldLabel.gameObject.SetActive(true);
            double share = Math.Floor(gold / count);
            List<UniTask> flights = new List<UniTask>(count);
            float elapsed = 0f;
            int thrown = 0;
            while (thrown < count)
            {
                // i번째 아이콘은 throwDuration × ease(i / count) 시각에 던진다, 한 프레임에 여러 개가 될 수 있다
                while (thrown < count && throwDuration * DOVirtual.EasedValue(0f, 1f, (float)thrown / count, throwEase) <= elapsed)
                {
                    double amount = thrown < count - 1 ? share : gold - share * (count - 1);   // 마지막 개가 남은 몫까지 받아 합계를 맞춘다
                    flights.Add(FlyAsync(icon, target, amount, onGold));
                    thrown++;
                }
                await UniTask.Yield(PlayerLoopTiming.Update, destroyCancellationToken);
                elapsed += Time.deltaTime;
            }
            await UniTask.WhenAll(flights);
            if (!string.IsNullOrEmpty(totalSfxKey))
            {
                Managers.Audio.PlaySfx(totalSfxKey);
            }
            goldLabel.transform.DOPunchScale(Vector3.one * 0.6f, 0.35f, 5);
            await UniTask.Delay(TimeSpan.FromSeconds(totalHoldTime), cancellationToken: destroyCancellationToken);
            goldLabel.gameObject.SetActive(false);
        }

        /// <summary>아이콘 하나를 플레이어 몸쪽에서 손님에게 포물선으로 던지고, 닿으면 몫을 알리고 숫자를 올린다.</summary>
        /// <param name="icon">전리품 아이콘</param>
        /// <param name="target">손님</param>
        /// <param name="amount">이 아이콘의 골드 몫</param>
        /// <param name="onGold">닿을 때 몫을 받을 곳</param>
        /// <returns>닿으면 완료되는 작업</returns>
        private async UniTask FlyAsync(Sprite icon, Transform target, double amount, Action<double> onGold)
        {
            SpriteRenderer piece = pool.Count > 0 ? pool.Pop() : Instantiate(iconTemplate, transform);
            piece.sprite = icon;
            Transform cam = Camera.main.transform;
            piece.transform.position = cam.TransformPoint(startOffset);
            piece.gameObject.SetActive(true);
            PlaySfx(throwSfxKey, ref lastThrowSfxTime);
            Tween jump = piece.transform.DOJump(target.position + Vector3.up * targetHeight, jumpPower, 1, flightDuration).SetEase(Ease.InQuad);
            await UniTask.WaitUntil(() => !jump.IsActive(), cancellationToken: destroyCancellationToken);
            piece.gameObject.SetActive(false);
            pool.Push(piece);
            onGold(amount);
            shownGold += amount;
            goldLabel.text = $"+{shownGold:N0}G";
            goldLabel.transform.DOKill(true);
            goldLabel.transform.DOPunchScale(Vector3.one * 0.2f, 0.12f, 4);
            target.DOKill(true);
            target.DOPunchScale(new Vector3(0.06f, -0.06f, 0f), 0.12f, 4);
            PlaySfx(coinSfxKey, ref lastCoinSfxTime);
        }

        /// <summary>키가 있고 마지막으로 낸 뒤 최소 간격이 지났으면 효과음을 낸다.</summary>
        /// <param name="key">효과음 키</param>
        /// <param name="lastTime">마지막으로 낸 시각, 내면 갱신한다</param>
        private void PlaySfx(string key, ref float lastTime)
        {
            if (string.IsNullOrEmpty(key) || Time.time - lastTime < sfxMinGap)
            {
                return;
            }
            lastTime = Time.time;
            Managers.Audio.PlaySfx(key);
        }
    }
}
