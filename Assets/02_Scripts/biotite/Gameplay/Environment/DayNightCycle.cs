using System;
using GameEvents;
using UnityEngine;

// 하루 시각을 흘려 해 회전·색·강도와 주변광을 바꾸고, 밤에는 등불을 켜며 UI에 시각을 알린다. 파괴의 방 안에서는 고정된 밝은 조명을 쓴다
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

    [SerializeField] private Vector3 roomSunRotation = new Vector3(60f, -30f, 0f);   // 파괴의 방 안 해 각도
    [SerializeField] private Color roomSunColor = Color.white;
    [SerializeField] private float roomSunIntensity = 1.2f;
    [SerializeField] private Color roomSkyColor = new Color(0.85f, 0.85f, 0.9f);
    [SerializeField] private Color roomEquatorColor = new Color(0.75f, 0.75f, 0.8f);
    [SerializeField] private Color roomGroundColor = new Color(0.6f, 0.6f, 0.65f);
    private bool inRoom;                 // 파괴의 방 안이라 고정 조명을 쓸지
    private LightShadows sunShadows;     // 방을 나갈 때 되돌릴 해 그림자 설정
    private EventManager events;         // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)

    private bool? wasDay;   // 등불을 바꿀 때만 켜고 끄려고 기억

    public float TimeOfDay { get; private set; }   // 하루 진행도 (0 = 자정, 0.5 = 정오)
    public int DaysPassed { get; private set; }    // 지난 날 수

    public event Action OnOneDayFinished;   // 자정을 넘어 하루가 끝남

    /// <summary>해 그림자 설정을 기억하고 파괴의 방 출입 이벤트를 구독한다.</summary>
    private void OnEnable()
    {
        sunShadows = sun.shadows;
        events = Managers.Event;
        events.Subscribe<DestructionRoomChangedEvent>(HandleRoomChanged);
    }

    /// <summary>이벤트 구독을 해제하고 해 그림자를 되돌린다.</summary>
    private void OnDisable()
    {
        events?.Unsubscribe<DestructionRoomChangedEvent>(HandleRoomChanged);
        events = null;
        if (sun != null) sun.shadows = sunShadows;
    }

    /// <summary>시작 시각으로 맞추고 바로 적용한다.</summary>
    private void Start()
    {
        TimeOfDay = Mathf.Repeat(startHour / 24f, 1f);
        Apply();
    }

    /// <summary>방 안이면 해 그림자를 끄고(천장을 통과해 방 전체를 밝힌다), 나가면 되돌린 뒤 바로 적용한다.</summary>
    /// <param name="e">파괴의 방 출입 이벤트</param>
    private void HandleRoomChanged(DestructionRoomChangedEvent e)
    {
        inRoom = e.IsInside;
        sun.shadows = inRoom ? LightShadows.None : sunShadows;
        Apply();
    }

    /// <summary>시각을 흘리고 자정을 넘으면 하루가 끝났다고 알린 뒤 적용한다.</summary>
    private void Update()
    {
        float next = TimeOfDay + Time.deltaTime / dayDuration;
        TimeOfDay = Mathf.Repeat(next, 1f);
        if (next >= 1f)
        {
            DaysPassed++;
            OnOneDayFinished?.Invoke();
        }
        Apply();
    }

    /// <summary>지금 시각에 맞춰 해·주변광·등불을 바꾸고 UI에 알린다. 방 안이면 해·주변광은 고정값을 쓴다.</summary>
    private void Apply()
    {
        float t = TimeOfDay;
        if (inRoom) ApplyRoomLight();
        else ApplyDayLight(t);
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

    /// <summary>파괴의 방 고정 조명으로 해와 주변광을 맞춘다.</summary>
    private void ApplyRoomLight()
    {
        sun.transform.rotation = Quaternion.Euler(roomSunRotation);
        sun.color = roomSunColor;
        sun.intensity = roomSunIntensity;
        RenderSettings.ambientSkyColor = roomSkyColor;
        RenderSettings.ambientEquatorColor = roomEquatorColor;
        RenderSettings.ambientGroundColor = roomGroundColor;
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
