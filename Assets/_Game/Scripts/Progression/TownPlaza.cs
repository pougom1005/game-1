using UnityEngine;
using UnityEngine.Rendering;

namespace DarkFantasy
{
    public sealed partial class TownController
    {
        public SpriteRenderer district;
        public Data.CommonSkillData[] skills;
        public Data.RelicData[] relics;
        public Data.EnemyData[] monsters;
        public Data.SynergyData[] synergies;
        SortingGroup playerGroup;
        SpriteRenderer hero;

        public static int Depth(float footY) => -Mathf.RoundToInt(footY*100);

        void PreparePlaza()
        {
            playerGroup=player.GetComponent<SortingGroup>();
            if (!playerGroup) playerGroup=player.gameObject.AddComponent<SortingGroup>();
            hero=player.transform.Find("Visual").GetComponent<SpriteRenderer>();
            Camera.main.GetComponent<CameraFollow>().FollowTown(player.transform,district.bounds);
            var caster=player.GetComponent<SkillController>();
            // 마을에서는 자동 시전과 무기 스킬을 모두 차단한다.
            if(caster) caster.enabled=false;
        }

        void LateUpdate()
        {
            playerGroup.sortingOrder=Depth(hero.bounds.min.y);
        }
    }
}
