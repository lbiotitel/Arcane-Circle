using System;
using GameEvents;
using UnityEngine;

// 하루 시각을 흘려 해 회전·색·강도와 주변광을 바꾸고, 밤에는 등불을 켜며 UI에 시각을 알린다 (전투 중에는 멈춘다)
public class DayNightCycle : MonoBehaviour
{
    [SerializeField] private float dayDuration = 600f;   // 하루가 지나는 실제 시간 (초)
    [SerializeField] private float startHour = 8f;       // 시작 시각 (0~24)
    [SerializeField] private float sunriseHour = 6f;
    [SerializeField] private float sunsetHour = 18f;

    [SerializeField] private Light sun;
    [SerializeField] private float sunYaw = 160f;              // 해가 지나가는 방위각
    [SerializeField] private Gradient sunColor;
    [SerializeField] private AnimationCurve sunIntensity;      // 하루(0~1)에 따른 해 강도

    [SerializeField] private Gradient skyColor;      // 주변광 하늘색
    [SerializeField] private Gradient equatorColor;  // 주변광 지평선색
    [SerializeField] private Gradient groundColor;   // 주변광 바닥색

    [SerializeField] private Light[] nightLights;    // 밤에만 켜는 등불

    [SerializeField] private DayNightUI ui;

    private bool? wasDay;   // 등불을 바꿀 때만 켜고 끄려고 기억
    private bool battle;    // 전투 중이면 시각을 멈춘다
    private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)

    public float TimeOfDay { get; private set; }   // 하루 진행도 (0 = 자정, 0.5 = 정오)
    public int DaysPassed { get; private set; }    // 지난 날 수

    public event Action OnOneDayFinished;   // 자정을 넘어 하루가 끝남

    /// <summary>전투 모드 이벤트를 구독하고 시작 시각으로 맞춰 바로 적용한다.</summary>
    private void Start()
    {
        events = Managers.Event;
        events.Subscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
        TimeOfDay = Mathf.Repeat(startHour / 24f, 1f);
        Apply();
    }

    /// <summary>구독을 해제한다.</summary>
    private void OnDestroy()
    {
        events?.Unsubscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
    }

    /// <summary>전투 중인지 기억한다.</summary>
    /// <param name="evt">전투 모드 변경 이벤트</param>
    private void HandleBattleModeChanged(BattleModeChangedEvent evt)
    {
        battle = evt.IsBattle;
    }

    /// <summary>전투 중이 아니면 시각을 흘리고 자정을 넘으면 하루가 끝났다고 알린 뒤 적용한다.</summary>
    private void Update()
    {
        if (battle) return;
        float next = TimeOfDay + Time.deltaTime / dayDuration;
        TimeOfDay = Mathf.Repeat(next, 1f);
        if (next >= 1f)
        {
            DaysPassed++;
            OnOneDayFinished?.Invoke();
        }
        Apply();
    }

    /// <summary>시각을 바로 바꾸고 적용한다 (날짜는 그대로).</summary>
    /// <param name="hour">바꿀 시각 (0~24)</param>
    public void SetHour(float hour)
    {
        TimeOfDay = Mathf.Repeat(hour / 24f, 1f);
        Apply();
    }

    /// <summary>시각은 두고 하루를 넘겨 하루가 끝났다고 알린다.</summary>
    public void SkipDay()
    {
        DaysPassed++;
        OnOneDayFinished?.Invoke();
        Apply();
    }

    /// <summary>지금 시각에 맞춰 해·주변광·등불을 바꾸고 UI에 알린다.</summary>
    private void Apply()
    {
        float t = TimeOfDay;
        ApplyDayLight(t);
        float hour = t * 24f;
        bool isDay = hour >= sunriseHour && hour < sunsetHour;
        if (wasDay != isDay) SetNightLights(!isDay);
        wasDay = isDay;
        if (ui != null) ui.Show(t, isDay, DaysPassed);
    }

    /// <summary>시각에 맞춰 해 회전·색·강도와 주변광을 바꾼다.</summary>
    /// <param name="t">하루 진행도 (0~1)</param>
    private void ApplyDayLight(float t)
    {
        sun.transform.rotation = Quaternion.Euler(t * 360f - 90f, sunYaw, 0f);   // 06시 지평선, 12시 머리 위
        sun.color = sunColor.Evaluate(t);
        sun.intensity = sunIntensity.Evaluate(t);
        RenderSettings.ambientSkyColor = skyColor.Evaluate(t);
        RenderSettings.ambientEquatorColor = equatorColor.Evaluate(t);
        RenderSettings.ambientGroundColor = groundColor.Evaluate(t);
    }

    /// <summary>등불을 모두 켜거나 끈다.</summary>
    /// <param name="on">켤지</param>
    private void SetNightLights(bool on)
    {
        foreach (Light light in nightLights)
        {
            if (light != null) light.enabled = on;
        }
    }
}
