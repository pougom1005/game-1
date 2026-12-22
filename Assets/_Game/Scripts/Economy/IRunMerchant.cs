using System.Collections.Generic;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 이벤트방 배치 및 거래 실행은 후속 단계에서 연결한다.
    public interface ISkillMerchant
    {
        bool Used { get; }
        // 장착·보관 스킬 N개를 같은 수만큼 교환한 경우에만 이용 완료로 처리한다.
        bool TryExchange(IReadOnlyList<SharedSlots.Entry> skills, IReadOnlyList<CommonSkillData> replacements);
    }

    public interface IRelicExchange
    {
        bool TryExchange(SharedSlots.Entry owned, RelicData sameGradeReplacement);
    }

    public interface IImpMerchant
    {
        IReadOnlyList<RelicData> SpecialStock { get; }
        bool TryPurchase(RelicData relic);
    }
}
