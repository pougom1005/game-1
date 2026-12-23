using UnityEngine;
using System.Linq;
namespace DarkFantasy.Data
{
    [CreateAssetMenu(menuName="Dark Fantasy/Cave theme")]
    public sealed class DungeonThemeData:ScriptableObject
    {
        public string id,title;
        public TagSet primary=new(), secondary=new();
        [Min(1)] public float mainWeight=3,extraWeight=1.5f;
        public EnvironmentHazardData[] hazards;
        public EnvironmentHazardData[] additionalHazards;
        [Range(0,4)] public int bossHazards;
        public EnemyVariantData[] variants;
        public Sprite floorTile,wallTile,decoration;
        public Color lighting=Color.white;
        [Header("지형 · 동굴 형태와 장식")]
        public CaveShapeData terrain=new();
        public AudioClip music,ambient;
        public EnemyData[] monsters,elites,bosses;
        [Range(0,1)] public float mutationChance=.7f;
        public float Weight(TagSet tags)
        {
            int mask=TagCounter.Mask(tags);
            float w=(mask&TagCounter.Mask(primary))!=0?mainWeight:1;
            return (mask&TagCounter.Mask(secondary))!=0?Mathf.Max(w,extraWeight):w;
        }
        public static DungeonThemeData[] Draw(int seed)
        {
            var pool=Resources.LoadAll<DungeonThemeData>("Themes").OrderBy(x=>x.id,System.StringComparer.Ordinal).ToArray();
            if (pool.Length<5) throw new System.InvalidOperationException("테마 5종 이상 필요");
            var rng=new System.Random(seed);
            for(int i=0;i<5;i++)
            {
                int j=rng.Next(i,pool.Length);
                (pool[i],pool[j])=(pool[j],pool[i]);
            }
            return pool.Take(5).ToArray();
        }
    }
}
