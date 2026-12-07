using System.Collections.Generic;
using Currencies;
using UnityEngine;

// OnGUI로 받은 재화 보유량을 화면에 간단히 표시한다
public class CurrencyGUI : MonoBehaviour
{
    [SerializeField] private Rect area = new Rect(10f, 10f, 200f, 80f);

    private readonly Dictionary<ECurrencyType, double> amounts = new Dictionary<ECurrencyType, double>();

    /// <summary>표시할 재화 보유량을 저장한다.</summary>
    /// <param name="type">재화 종류</param>
    /// <param name="amount">보유량</param>
    public void SetCurrency(ECurrencyType type, double amount)
    {
        amounts[type] = amount;
    }

    /// <summary>저장된 재화 보유량을 박스 안에 그린다.</summary>
    private void OnGUI()
    {
        GUILayout.BeginArea(area, GUI.skin.box);
        foreach (KeyValuePair<ECurrencyType, double> pair in amounts)
        {
            GUILayout.Label($"{pair.Key}: {pair.Value:0}");
        }
        GUILayout.EndArea();
    }
}
