

namespace WagonSystem
{
    // 마차 기물 종류, 판자는 바닥층이고 나머지는 바닥 위에 놓는다
    public enum EWagonPartKind
    {
        Plank,    // 판자 (바닥을 넓힘)
        Turret,   // 포탑 (스스로 쏨)
        Armor,    // 장갑판
        Engine,   // 엔진
        Cargo,    // 짐칸
        Support,  // 지원 장치 (범위 안 기물을 돕는다)
        Rune,     // 룬석 (구간마다 쌓여 강해진다)
        Barracks = 8, // 유닛 막사 (쿨타임마다 병사 소환)
    }
}
