using DarkFantasy.Data;
using System;
using UnityEngine;

namespace DarkFantasy
{
    // 정식 구현은 검증된 서버 권한을 조회한다. 클라이언트 성공 여부를 지급 근거로 받지 않는다.
    public interface IPurchaseService
    {
        bool Request(string productId);
    }
    public sealed class MockPurchaseService:IPurchaseService
    {
        public static bool Available=>Application.isEditor || Debug.isDebugBuild;
        public bool Request(string productId)
        {
            if (!Available || !Campaign.InTown) return false;
            return Campaign.MockOrder(productId);
        }
    }

    public static partial class Campaign
    {
        internal static bool MockOrder(string id)
        {
            if(!MockPurchaseService.Available) return false;
            if (!InTown || string.IsNullOrEmpty(id)) return false;
            if(id.StartsWith("pass/"))
            {
                var data=Array.Find(Rules.passes,x=>x && "pass/"+x.id==id);
                if(!data || Record.Track(data).premium) return false;
                Record.Track(data).premium=true;
                Record.Track(data).Evaluate(data);
            }
            else if(id.StartsWith("skin/"))
                return BuySkin(Array.Find(Job.skins,x=>x && "skin/"+x.id==id));
            else
            {
                var fields=id.Split('/');
                if(fields.Length!=2 || !int.TryParse(fields[1],out int won) ||
                    won<=0 || Array.IndexOf(fields[0]=="diamond"?Rules.diamondPrices:Rules.moonPrices,won)<0) return false;
                if(fields[0]=="diamond") { if(!Credit(new TrackReward{diamonds=won/5})) return false; }
                else if(fields[0]=="moon" && Record.moonstones<=int.MaxValue-won/10) Record.moonstones+=won/10;
                else return false;
            }
            Notify();
            return true;

        }
    }
}
