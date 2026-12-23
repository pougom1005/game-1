using System;
using System.Linq;
using UnityEngine;
namespace DarkFantasy.Data
{
    [Serializable] public struct TrackReward
    {
        [Min(0)] public int diamonds,mana,awakening,tickets;
        public SkinData skin;
        public bool Present=>diamonds>0 || mana>0 || awakening>0 || tickets>0 || skin;
        public bool Valid=>diamonds>=0 && mana>=0 && awakening>=0 && tickets>=0 && (!skin ||
            (skin.grade==SkinGrade.Pass && !string.IsNullOrWhiteSpace(skin.id) && skin.job && Array.IndexOf(skin.job.skins,skin)>=0));
        public override string ToString()=>!Present?"미지정":$"다이아 {diamonds}   마석 {mana}   각성석 {awakening}   선택권 {tickets}   {(skin?skin.title:"")}";
    }

    [Serializable] public struct PassLevelRewardData
    {
        [Min(0),Tooltip("0이면 기본 필요 경험치 사용")] public int required;
        public TrackReward free,premium;
    }
    [CreateAssetMenu(menuName="Dark Fantasy/Pass")]
    public sealed class PassData:ScriptableObject
    {
        public string id,title;
        public const int Price=12000;
        [Header("출시 목표 간격 · 구매 후 만료 없음")]
        [Min(1)] public int releaseIntervalMonths=3;
        [Min(1)] public int defaultRequired=1000;
        [Header("반복 퀘스트 · 일반, 엘리트, 보스, 상자, 스킬, 유물, 정복")]
        public int[] targets={100,10,10,10,30,30,3};
        public int[] experience={500,1000,1000,500,500,500,2000};
        public PassLevelRewardData[] levels=new PassLevelRewardData[50];
        public int Required(int i)=>Math.Max(1,levels[i].required>0?levels[i].required:defaultRequired);
        public bool ValidTotals()
        {
            if(levels.Length!=50 || Enumerable.Range(0,50).Any(i=>Required(i)!=1000)) return false;
            bool Check(TrackReward[] rows,int diamond,int mana,int awakening,int tickets,int skins)=>
                rows.All(x=>x.Valid) && rows.Sum(x=>(long)x.diamonds)==diamond && rows.Sum(x=>(long)x.mana)==mana &&
                rows.Sum(x=>(long)x.awakening)==awakening && rows.Sum(x=>(long)x.tickets)==tickets && rows.Count(x=>x.skin)==skins;
            return Check(levels.Select(x=>x.free).ToArray(),500,10000,100000,1,0) &&
                Check(levels.Select(x=>x.premium).ToArray(),2000,50000,300000,0,1);
        }
        [ContextMenu("패스 보상 합계 검사")]
        void Audit()=>Debug.Log(ValidTotals()?"패스 합계 일치":"레벨별 보상표 미완성 또는 합계 불일치",this);
    }
}
