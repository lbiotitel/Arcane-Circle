namespace CastleSystem
{
    // 포탑이 노리는 상대 (번호를 저장하므로 순서를 바꾸지 않는다)
    public enum ETurretRole
    {
        General = 0,    // 일반: 병사와 기물 모두
        Siege = 1,      // 공성: 기물만, 터져도 병사는 맞지 않는다
        AntiUnit = 2,   // 대인: 병사만, 관통해도 기물은 맞지 않는다
    }
}
