using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 소환 연출을 되돌려 받아 다시 쓴다. 미궁에서는 방이 바뀌어도 남도록 관리자에 하나만 둔다.
    public sealed class SummonPool : MonoBehaviour
    {
        readonly Stack<SummonEffect> idle=new();
        // 지금까지 새로 만든 연출의 수와 재생 중인 수
        public int Created {get;private set;}
        public int Playing => Created-idle.Count;

        // 생성기가 만든 몬스터를 등급에 맞는 연출과 함께 소환한다. 설정이 없으면 바로 싸운다.
        internal static void Summon(EnemyController unit,Component origin)
        {
            var data=SummonData.Load();
            var rule=data?data.For(unit.Data.Grade):null;
            if(rule==null) return;
            unit.Summon(rule.seconds);
            if(!data.effect) return;
            var manager=origin.GetComponentInParent<LabyrinthManager>();
            var host=manager?manager.gameObject:origin.gameObject;
            if(!host.TryGetComponent<SummonPool>(out var pool)) pool=host.AddComponent<SummonPool>();
            pool.Take(data.effect).Play(unit,rule,pool);
        }

        SummonEffect Take(SummonEffect prefab)
        {
            if(idle.Count>0) return idle.Pop();
            Created++;
            return Instantiate(prefab,transform);
        }

        internal void Return(SummonEffect effect) => idle.Push(effect);
    }
}
