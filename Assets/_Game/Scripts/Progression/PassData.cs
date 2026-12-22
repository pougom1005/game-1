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
        [Header("테스트 경험치 설정")]
        [Min(1)] public int defaultRequired=1000;
        [Min(0)] public int killXP, roomXP, clearXP;
        public PassLevelRewardData[] levels=new PassLevelRewardData[50];
        public int Required(int i)=>Math.Max(1,levels[i].required>0?levels[i].required:defaultRequired);
        public bool ValidTotals()
        {
            if(levels.Length!=50 || levels[49].free.tickets!=1 || !levels[49].premium.skin) return false;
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
