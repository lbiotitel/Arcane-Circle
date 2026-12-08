namespace Skills
{
    // 스킬 VFX의 움직임 방식
    public enum ESkillMotionType
    {
        Straight,   // 시작점에서 적까지 직선
        Bezier,     // 시작점에서 적까지 곡선
        Impact,     // 시작점에 생성되어 제자리
        Beam,       // 시작점에 머물며 대상을 바라보고 지속 시간 동안 여러 번 때림
    }
}
