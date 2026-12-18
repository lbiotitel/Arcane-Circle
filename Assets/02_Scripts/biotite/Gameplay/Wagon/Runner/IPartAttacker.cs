namespace WagonSystem
{
    // 마차 기물에 딸려 피해를 주는 것 (포탑·병사·기물 자신), 준 피해를 그 기물 몫으로 센다
    public interface IPartAttacker
    {
        public PlacedPart Part { get; }   // 딸린 기물
    }
}
