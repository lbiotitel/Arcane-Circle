namespace CastleSystem
{
    // 병사가 어떤 병사인지 (번호를 저장하므로 순서를 바꾸지 않는다)
    public enum EUnitType
    {
        Melee,      // 근접
        Ranged,     // 원거리
        Mage,       // 마법
        Tank,       // 탱커
        Cavalry,    // 기병
        Assassin,   // 암살
        Bomber,     // 폭탄
        Support,    // 지원
        Giant,      // 거대: 밀리거나 던져지지 않고, 제물로 바쳐지지 않는다
    }
}
