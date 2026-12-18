namespace EditorTools.PieceSheet
{
    // 시트 '기본 수치' 글에서 읽은 값, 적히지 않은 값은 null
    public class PieceStats
    {
        public float? Attack { get; set; }
        public float? AttackSpeed { get; set; }
        public float? Range { get; set; }

        public float? UnitCooldown { get; set; }
        public int? UnitSquad { get; set; }
        public float? UnitScale { get; set; }

        public float? Hp { get; set; }   // 기물 체력
    }
}
