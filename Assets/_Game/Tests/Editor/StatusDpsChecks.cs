using System;
using System.Linq;
using System.Reflection;
using System.Text;
using DarkFantasy.Data;
using UnityEditor;
using UnityEngine;

namespace DarkFantasy.Tests
{
    // 상태이상 5종의 평균 DPS를 게임이 쓰는 데이터와 중첩 관리 코드로 시뮬레이션한다. 플레이 모드가 필요 없다.
    // 조건: 10단계, 최대 중첩에서 시작, 추가 중첩 없음, 방어력 0, 다른 피해 보너스 없음, 감전은 시작하자마자 평타로 한 번 발동
    public static class StatusDpsChecks
    {
        const BindingFlags Any=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        const string Folder="Assets/_Game/ScriptableObjects/";
        static readonly (string status,string synergy,float total)[] cases=
            {("Burn","Fire",100000),("Poison","Nature",100000),("Freeze","Ice",100000),("Shock","Lightning",150000),("Pressure","Water",150000)};
        static readonly float[] windows={10,30,60};

        [MenuItem("Tools/Dark Fantasy/Measure Status DPS")]
        public static void Check()=>Debug.Log(Run());
        static void Require(bool value,string label) { if(!value) throw new InvalidOperationException(label); }
        static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Any).Invoke(o,args);

        // 측정 시간 끝과 같은 시각에 들어온 피해까지 센다. ticks에는 (시각, 피해)를 담는다.
        public static (float time,float damage)[] Simulate(string status,string synergy,int tier)
        {
            var data=AssetDatabase.LoadAssetAtPath<StatusEffectData>(Folder+"StatusEffects/"+status+".asset");
            var source=AssetDatabase.LoadAssetAtPath<SynergyData>(Folder+"Synergies/"+synergy+".asset");
            var mods=(SynergyModifiers)Activator.CreateInstance(typeof(SynergyModifiers),Any,null,new object[]{null},null);
            Call(mods,"Replace",source,null,source.tiers.Single(t=>t.tier==tier));
            var effect=(StatusEffectInstance)Activator.CreateInstance(typeof(StatusEffectInstance),Any,null,new object[]{data,null},null);
            Call(effect,"Add",new StatusEffectContext(new DamageInfo(null,null,Faction.Player,new TagSet(),1,1,0,1,snapshot:mods)),1000000);
            float Damage(float amount)=>DamageCalculator.Calculate(new DamageInfo(null,null,Faction.Player,new TagSet(),amount,1+effect.DamageBonus,0,1,data,snapshot:mods),0,0).FinalDamage;
            if(data.interval<=0) return new[]{(data.trigger==EffectTrigger.OnExpire?effect.Duration:0,Damage(data.amount*effect.Stacks))};
            var ticks=new System.Collections.Generic.List<(float,float)>();
            for(int i=0;effect.Stacks>0;i++)
            {
                Require(i<10000,"끝나지 않는 피해 "+status);
                ticks.Add((data.firstTick+i*effect.Interval,Damage(effect.TickDamage)));
                Call(effect,"Remove",effect.TickStacks);
            }
            return ticks.ToArray();
        }

        // 에셋과 코드를 쓰지 않고 규칙만으로 따로 계산한 값. 시뮬레이션과 서로 맞는지 비교한다.
        static long Expected(string status,int milliseconds)
        {
            if(status=="Shock") return 150000;
            if(status is "Pressure" or "Freeze") return milliseconds<(status=="Freeze"?3000:5000)?0:status=="Freeze"?100000:150000;
            int stacks=1000,step=status=="Burn"?200:500,part=status=="Burn"?20:10;
            long sum=0;
            for(int at=1000;at<=milliseconds && stacks>0;at+=step)
            {
                int used=(stacks+part-1)/part;
                stacks-=used;
                sum+=used*100;
            }
            return sum;
        }

        public static string Run()
        {
            var text=new StringBuilder("PASS status DPS, tier 10, 1000 stacks\n");
            foreach(var (status,synergy,total) in cases)
            {
                var ticks=Simulate(status,synergy,10);
                Require(ticks.Sum(t=>t.damage)==total,$"총 피해 {status} {ticks.Sum(t=>t.damage)}");
                text.Append($"{status,-9} total {total:0}  hits {ticks.Length}  last {ticks[^1].time:0.0}s ");
                foreach(float window in windows)
                {
                    float dealt=ticks.Where(t=>t.time<=window+.001f).Sum(t=>t.damage);
                    Require(dealt==Expected(status,Mathf.RoundToInt(window*1000)),$"{status} {window}초 {dealt}");
                    if(window>=30) Require(Mathf.Abs(dealt/window-total/window)<.01f,$"목표 DPS {status} {window}초 {dealt/window}");
                    text.Append($" | {window:0}s {dealt:0} = {dealt/window:0.00} DPS");
                }
                text.Append('\n');
            }
            return text.ToString();
        }
    }
}
