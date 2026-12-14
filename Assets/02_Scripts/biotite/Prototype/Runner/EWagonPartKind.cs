namespace Prototype.Runner
{
    // 마차 부품 종류, 판자는 바닥층이고 성은 마부 자리, 마법은 놓인 부품에 걸며, 나머지(건물·유닛)는 판자 위에 놓는다
    public enum EWagonPartKind
    {
        Plank,    // 판자 (바닥을 넓힘)
        Turret,   // 포탑 (스스로 쏨)
        Armor,    // 장갑판
        Engine,   // 엔진
        Cargo,    // 짐칸
        Support,  // 지원 장치 (범위 안 부품을 돕는다)
        Rune,     // 룬석 (구간마다 쌓여 강해진다)
        Castle,   // 성 (마부 자리 전용, 플레이어 평타 강화)
        Barracks, // 유닛 막사 (쿨타임마다 호위병 소환)
        Spell,    // 마법 (놓인 부품 하나에 걸고 사라짐)
    }
}
