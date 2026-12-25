using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkFantasy.Data
{
    // 층마다 고를 수 있는 테마 목록. 새 테마는 에셋을 만들어 해당 층에 넣으면 문이 하나 늘어난다.
    [CreateAssetMenu(menuName="Dark Fantasy/Floor themes")]
    public sealed class FloorThemeData:ScriptableObject
    {
        public const int MaximumDoors=3;
        [Serializable] public sealed class Floor { public DungeonThemeData[] themes=Array.Empty<DungeonThemeData>(); }
        [Tooltip("1층부터 5층까지의 순서. 층마다 최대 3개이며, 비어 있는 층에는 기본 동굴 문만 나온다.")]
        public Floor[] floors=new Floor[5];
        public static FloorThemeData Load()=>Resources.Load<FloorThemeData>("Themes/FloorThemes");

        public List<DungeonThemeData> For(int floor)
        {
            var list=new List<DungeonThemeData>();
            if(floors!=null && floor>=1 && floor<=floors.Length && floors[floor-1]?.themes!=null)
                foreach(var theme in floors[floor-1].themes)
                    if(theme && !list.Contains(theme) && list.Count<MaximumDoors) list.Add(theme);
            if(list.Count==0 && DungeonThemeData.Load() is var basic && basic) list.Add(basic);
            return list;
        }

        // 저장된 ID를 그 층에 등록된 테마로 되돌린다.
        public DungeonThemeData Find(int floor,string id)=>string.IsNullOrEmpty(id)?null:For(floor).Find(x=>x.id==id);

        void OnValidate()
        {
            if(floors==null) return;
            foreach(var floor in floors)
                if(floor?.themes!=null && floor.themes.Length>MaximumDoors) Debug.LogWarning($"한 층의 테마는 {MaximumDoors}개까지만 나옵니다.",this);
        }
    }
}
