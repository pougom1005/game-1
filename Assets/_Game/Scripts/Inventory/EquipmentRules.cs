namespace DarkFantasy.Data
{
    // 미궁 입장 후에는 직업과 전용 무기를 변경하지 않는다.
    // 공용 스킬과 유물은 종류별 제한 없이 아래 슬롯을 나눠 쓴다.
    public static class EquipmentRules
    {
        public const int SharedSlotCount = 12;
        public const int StorageCount = 6;
        public const int TotalSlots = SharedSlotCount + StorageCount;
    }
}
