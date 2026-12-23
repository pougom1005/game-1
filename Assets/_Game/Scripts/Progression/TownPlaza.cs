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

        public Bounds DistrictBounds=>new(district.transform.position,districtSize);
        void PreparePlaza()
        {
            playerGroup=player.GetComponent<SortingGroup>();
            if (!playerGroup) playerGroup=player.gameObject.AddComponent<SortingGroup>();
            hero=player.transform.Find("Visual").GetComponent<SpriteRenderer>();
            Camera.main.GetComponent<CameraFollow>().FollowTown(player.transform,DistrictBounds);
        }

        void LateUpdate()
        {
            playerGroup.sortingOrder=Depth(hero.bounds.min.y);
        }
    }
}
