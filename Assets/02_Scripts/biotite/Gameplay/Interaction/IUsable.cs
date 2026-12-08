// 들고 있는 동안 마우스 왼쪽 클릭으로 사용할 수 있는 물건
public interface IUsable
{
    /// <summary>물건을 사용한다.</summary>
    /// <returns>사용해서 물건이 없어졌는지</returns>
    bool Use();
}
