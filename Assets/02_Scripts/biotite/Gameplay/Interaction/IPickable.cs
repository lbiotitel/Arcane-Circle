using UnityEngine;

// 플레이어가 F로 들고 내려놓을 수 있는 물건
public interface IPickable
{
    public string DisplayName { get; }   // 들고 있을 때 화면에 보일 이름

    /// <summary>들기 위치로 옮겨 붙는다.</summary>
    /// <param name="holdPoint">들고 있을 위치</param>
    void PickUp(Transform holdPoint);

    /// <summary>지금 자리에 내려놓는다.</summary>
    void Drop();
}
