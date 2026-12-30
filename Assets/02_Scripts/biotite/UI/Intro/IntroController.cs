using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using SceneSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

// 게임을 켜면 가장 먼저 나오는 팀 로고 연출, 끝나면 Bootstrap 씬을 연다
public class IntroController : MonoBehaviour
{
    private const float START_DELAY = 0.5f;      // 켜진 직후의 끊김이 지나가길 기다린다

    private const float FALL_HEIGHT = 11f;
    private const float FALL_SECONDS = 0.45f;
    private const float SHADOW_ALPHA = 0.55f;
    private const float SHADOW_FAR_SCALE = 0.3f;   // 로고가 높이 있을 때 그림자 크기 비율

    private const float SQUASH_SECONDS = 0.07f;
    private const float STRETCH_SECONDS = 0.13f;
    private const float SETTLE_SECONDS = 0.12f;
    private const float BOUNCE_HEIGHT = 0.7f;
    private const float BOUNCE_SECONDS = 0.34f;
    private const float SHAKE_SECONDS = 0.35f;
    private const float SHAKE_STRENGTH = 0.35f;
    private const int SHAKE_VIBRATO = 24;

    private const float SCREEN_DELAY = 0.2f;     // 자리를 잡고 화면이 켜지기까지
    private const float FLICKER_SECONDS = 0.06f;
    private const float FLICKER_ALPHA = 0.35f;
    private const int FLICKER_LOOPS = 4;         // 짝수여야 꺼진 화면에서 끝난다
    private const float SCREEN_ON_SECONDS = 0.2f;

    private const float HOLD_SECONDS = 1.3f;
    private const float FADE_SECONDS = 0.4f;

    private static readonly Vector3 SQUASH_SCALE = new Vector3(1.22f, 0.74f, 1f);
    private static readonly Vector3 STRETCH_SCALE = new Vector3(0.94f, 1.08f, 1f);

    [SerializeField] private Transform logo;                // 중심점이 바닥에 있는 로고
    [SerializeField] private SpriteRenderer screenCover;    // 꺼진 게임기 화면
    [SerializeField] private SpriteRenderer shadow;

    [SerializeField] private Transform shakeTarget;
    [SerializeField] private ParticleSystem dust;
    [SerializeField] private AudioSource landSound;

    [SerializeField] private SpriteRenderer fade;           // 화면을 덮는 검은 판

    private Sequence sequence;
    private IDisposable skipListener;
    private bool isSkipped;

    /// <summary>아무 버튼이나 누르면 건너뛰게 하고 연출을 시작한다.</summary>
    private void Start()
    {
        skipListener = InputSystem.onAnyButtonPress.CallOnce(_ => isSkipped = true);
        PlayAsync(destroyCancellationToken).Forget();
    }

    /// <summary>입력 구독과 남은 연출을 정리한다.</summary>
    private void OnDestroy()
    {
        skipListener?.Dispose();
        sequence?.Kill();
    }

    /// <summary>로고 연출이 끝나거나 건너뛰면 어두워진 뒤 Bootstrap 씬을 연다.</summary>
    /// <param name="token">멈출 토큰</param>
    /// <returns>작업</returns>
    private async UniTaskVoid PlayAsync(CancellationToken token)
    {
        sequence = BuildSequence();
        await UniTask.WaitUntil(() => isSkipped || !sequence.IsActive(), cancellationToken: token);
        sequence.Kill();
        Tween fadeOut = FadeTo(fade, 1f, FADE_SECONDS);
        await UniTask.WaitWhile(() => fadeOut.IsActive(), cancellationToken: token);
        SceneManager.LoadScene(EScene.Bootstrap.ToString());
    }

    #region 연출 만들기

    /// <summary>떨어짐, 착지, 화면 켜짐, 잠시 보여 주기를 차례로 잇는다.</summary>
    /// <returns>끝나면 스스로 사라지는 연출</returns>
    private Sequence BuildSequence()
    {
        Vector3 ground = logo.position;
        Vector3 shadowScale = shadow.transform.localScale;
        logo.position = ground + Vector3.up * FALL_HEIGHT;
        shadow.transform.localScale = shadowScale * SHADOW_FAR_SCALE;

        Sequence result = DOTween.Sequence();
        result.AppendInterval(START_DELAY);
        result.Append(logo.DOMoveY(ground.y, FALL_SECONDS).SetEase(Ease.InQuad));
        result.Join(FadeTo(shadow, SHADOW_ALPHA, FALL_SECONDS).SetEase(Ease.InQuad));
        result.Join(shadow.transform.DOScale(shadowScale, FALL_SECONDS).SetEase(Ease.InQuad));
        result.AppendCallback(Land);
        AppendLanding(result, ground.y);
        AppendScreenOn(result);
        result.AppendInterval(HOLD_SECONDS);
        return result;
    }

    /// <summary>납작하게 눌렸다가 한 번 튀어 오르고 자리를 잡는 부분을 잇는다.</summary>
    /// <param name="target">이을 연출</param>
    /// <param name="groundY">바닥 높이</param>
    private void AppendLanding(Sequence target, float groundY)
    {
        target.Append(logo.DOScale(SQUASH_SCALE, SQUASH_SECONDS).SetEase(Ease.OutQuad));
        target.Append(logo.DOScale(STRETCH_SCALE, STRETCH_SECONDS).SetEase(Ease.OutQuad));
        target.Join(logo.DOMoveY(groundY + BOUNCE_HEIGHT, BOUNCE_SECONDS / 2f).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));
        target.Append(logo.DOScale(Vector3.one, SETTLE_SECONDS).SetEase(Ease.OutBack));
    }

    /// <summary>게임기 화면이 깜빡이다 켜지는 부분을 잇는다.</summary>
    /// <param name="target">이을 연출</param>
    private void AppendScreenOn(Sequence target)
    {
        target.AppendInterval(SCREEN_DELAY);
        target.Append(FadeTo(screenCover, FLICKER_ALPHA, FLICKER_SECONDS).SetLoops(FLICKER_LOOPS, LoopType.Yoyo));
        target.Append(FadeTo(screenCover, 0f, SCREEN_ON_SECONDS));
    }

    /// <summary>땅에 닿는 순간 소리와 먼지를 내고 화면을 흔든다.</summary>
    private void Land()
    {
        landSound.Play();
        dust.Play();
        shakeTarget.DOShakePosition(SHAKE_SECONDS, SHAKE_STRENGTH, SHAKE_VIBRATO).SetLink(shakeTarget.gameObject);
    }

    /// <summary>그림의 투명도를 바꾼다.</summary>
    /// <param name="target">바꿀 그림</param>
    /// <param name="alpha">목표 투명도</param>
    /// <param name="duration">걸리는 시간 (초)</param>
    /// <returns>연출</returns>
    private static Tween FadeTo(SpriteRenderer target, float alpha, float duration)
    {
        return DOTween.ToAlpha(() => target.color, color => target.color = color, alpha, duration).SetLink(target.gameObject);
    }

    #endregion
}
