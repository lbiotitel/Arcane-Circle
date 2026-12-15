namespace WagonSystem
{
    // 마차 부품에 딸려 피해를 주는 것 (포탑·병사·부품 자신), 준 피해를 그 부품 몫으로 센다
    public interface IPartAttacker
    {
        public PlacedPart Part { get; }   // 딸린 부품
    }
}
