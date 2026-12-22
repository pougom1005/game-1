using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public static partial class Campaign
    {
        public static bool UnlockClass(ClassData job)
        {
            if(!InTown || !job || Rules.For(job)==null || Record.Hero(job.id).owned ||
                job.unlockPrice<0 || Record.diamonds<job.unlockPrice) return false;
            Record.diamonds-=job.unlockPrice;
            Record.Hero(job.id).owned=true;
            Notify();
            return true;
        }

        public static bool BuySkin(SkinData skin,bool ticket=false)
        {
            if(!InTown || !skin || !skin.job || string.IsNullOrWhiteSpace(skin.id) ||
                !Record.Hero(skin.job.id).owned || System.Array.IndexOf(skin.job.skins,skin)<0 ||
                Record.skins.Contains(skin.id) || skin.grade==SkinGrade.Pass) return false;
            if(ticket)
            {
                if(skin.grade!=SkinGrade.Rare || Record.rareTickets<1) return false;
                Record.rareTickets--;
            }
            else if(skin.Moon)
            {
                if(Record.moonstones<skin.Price) return false;
                Record.moonstones-=skin.Price;
            }
            else
            {
                if(Record.diamonds<skin.Price) return false;
                Record.diamonds-=skin.Price;
            }
            Record.skins.Add(skin.id);
            Notify();
            return true;
        }

        public static bool Dress(SkinData skin)
        {
            if(!InTown || (skin && (skin.job!=Job || !Record.skins.Contains(skin.id) ||
                System.Array.IndexOf(Job.skins,skin)<0))) return false;
            Record.Hero(Job.id).skin=skin?skin.id:"";
            Notify();
            return true;
        }
    }
}
