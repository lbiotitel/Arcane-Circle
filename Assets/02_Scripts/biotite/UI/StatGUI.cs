using System.Collections.Generic;
using Stats;
using UnityEngine;

// OnGUI로 받은 스탯 값을 화면에 간단히 표시한다, 화면을 넘으면 스크롤된다
public class StatGUI : MonoBehaviour
{
    private const float SCREEN_MARGIN = 10f;   // 화면 아래 여백

    [SerializeField] private Rect area = new Rect(10f, 100f, 220f, 440f);

    private readonly Dictionary<EStatType, double> values = new Dictionary<EStatType, double>();
    private Vector2 scrollPosition;

    /// <summary>표시할 스탯 값을 저장한다.</summary>
    /// <param name="type">스탯 종류</param>
    /// <param name="value">스탯 값</param>
    public void SetStat(EStatType type, double value)
    {
        values[type] = value;
    }

    /// <summary>화면 높이에 맞춘 박스 안에 저장된 스탯 값을 스크롤 뷰로 그린다.</summary>
    private void OnGUI()
    {
        Rect fitted = area;
        fitted.height = Mathf.Min(area.height, Screen.height - area.y - SCREEN_MARGIN);
        GUILayout.BeginArea(fitted, GUI.skin.box);
        scrollPosition = GUILayout.BeginScrollView(scrollPosition);
        foreach (KeyValuePair<EStatType, double> pair in values)
        {
            GUILayout.Label($"{pair.Key}: {pair.Value:0.##}");
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
