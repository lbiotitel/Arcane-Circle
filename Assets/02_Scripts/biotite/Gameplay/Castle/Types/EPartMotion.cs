namespace CastleSystem
{
    // 포탑이 쏠 때 부위가 움직이는 방식
    public enum EPartMotion
    {
        Swing,   // 축으로 휘둘렀다 돌아옴 (투석기 팔)
        Slide,   // 밀렸다 돌아옴 (포신 반동·사출)
        Spin,    // 쏠 때마다 축으로 돎 (총열)
        Pulse,   // 크기가 변했다 돌아옴 (구슬·활시위)
        Hide,    // 사라졌다가 다시 생김 (장전된 탄)
    }
}
