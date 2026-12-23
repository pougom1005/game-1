using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkFantasy.Data
{
    // 종족마다 하나만 가질 수 있는 변이의 종류. Race는 직업과 무기, Element는 속성과 상태이상이 바뀐다.
    public enum VariantType { None, Race, Element }

    // 실제로 등장하는 모습 하나. 직업이나 속성이 달라도 데이터는 EnemyData 하나로 표현하므로 변이가 겹칠 수 없다.
    [Serializable] public sealed class EnemyForm
    {
        public EnemyData enemy;
        [Tooltip("정예 전용 데이터. 비워 두면 일반 데이터를 정예 등급으로 올려 쓴다.")] public EnemyData elite;
        [Min(0)] public float weight=1;
    }

    [CreateAssetMenu(menuName="Dark Fantasy/Enemy race",fileName="EnemyRace")]
    public sealed class EnemyRaceData : ScriptableObject
    {
        public string id, title;
        [Tooltip("변이하지 않은 기본 몬스터. 테마의 몬스터 목록에서 이 몬스터가 뽑히면 아래 변이 가운데 다시 고른다.")]
        public EnemyForm basic=new();
        [Tooltip("이 종족에 허용된 단 하나의 변이 종류. 다른 종류의 몬스터가 목록에 있어도 등장하지 않는다.")]
        public VariantType variantType;
        public EnemyForm[] variants=Array.Empty<EnemyForm>();
        [Tooltip("전투방 전체가 이 종족의 무리로 채워질 확률"),Range(0,1)] public float squad;

        // 속성이 있는 몬스터는 속성 변이로만, 없는 몬스터는 종족 변이로만 쓸 수 있다.
        public bool Allows(EnemyData enemy) => enemy && enemy.prefab && variantType switch
        {
            VariantType.Race=>enemy.Element==ElementTag.NonElemental,
            VariantType.Element=>enemy.Element!=ElementTag.NonElemental,
            _=>false
        };

        // 기본형과 변이 중 하나를 고른다. bias로 방 구성에 맞춰 비중을 낮추거나 뺄 수 있다.
        // 등급은 여기서 정하지 않는다.
        public EnemyForm Draw(DungeonThemeData theme,DungeonDifficultyData rules,System.Random rng,Func<EnemyData,float> bias=null)
        {
            var options=new List<(EnemyForm form,double weight)>();
            foreach(var form in variants)
            {
                if(form==null || !Allows(form.enemy)) continue;
                double weight=Mathf.Max(0,form.weight)*(bias?.Invoke(form.enemy) ?? 1);
                if(weight>0) options.Add((form,weight));
            }
            if(options.Count==0 || rng.NextDouble()>=rules.variantChance) return basic;
            // 테마 속성은 속성 변이에만 영향을 준다. 그 속성이 없는 종족은 가진 변이 안에서 고른다.
            if(variantType==VariantType.Element && theme.kind==DungeonKind.Elemental)
            {
                var favored=options.FindAll(x=>x.form.enemy.Element==theme.favored);
                if(favored.Count>0 && favored.Count<options.Count)
                    options=rng.NextDouble()<rules.favoredShare?favored:options.FindAll(x=>x.form.enemy.Element!=theme.favored);
            }
            double total=0;
            foreach(var option in options) total+=option.weight;
            double roll=rng.NextDouble()*total;
            foreach(var option in options) if((roll-=option.weight)<0) return option.form;
            return options[^1].form;
        }

        // 규칙에 맞지 않는 등록을 찾는다. 에디터에서 저장할 때와 테스트에서 함께 쓴다.
        public IEnumerable<string> Problems()
        {
            if(basic==null || !basic.enemy) { yield return $"{name}: 기본 몬스터가 없습니다."; yield break; }
            if(basic.enemy.Element!=ElementTag.NonElemental) yield return $"{name}: 기본 몬스터에 속성이 있습니다.";
            if(variantType==VariantType.None && variants.Length>0) yield return $"{name}: 변이 종류가 None인데 변이가 등록되어 있습니다.";
            var seen=new HashSet<EnemyData>{basic.enemy};
            foreach(var form in variants)
            {
                if(form==null || !form.enemy) { yield return $"{name}: 비어 있는 변이가 있습니다."; continue; }
                if(!seen.Add(form.enemy)) yield return $"{name}: {form.enemy.name}이(가) 두 번 등록되었습니다.";
                if(variantType!=VariantType.None && !Allows(form.enemy)) yield return $"{name}: {form.enemy.name}은(는) 허용되지 않은 종류의 변이입니다.";
                if(form.elite && form.elite.Element!=form.enemy.Element) yield return $"{name}: {form.elite.name}의 속성이 일반 몬스터와 다릅니다.";
                // 속성 변이는 전투 역할을 유지한다.
                if(variantType==VariantType.Element && form.enemy.Ranged!=basic.enemy.Ranged) yield return $"{name}: {form.enemy.name}의 전투 역할이 기본 몬스터와 다릅니다.";
            }
        }
#if UNITY_EDITOR
        void OnValidate()
        {
            foreach(var problem in Problems()) Debug.LogWarning(problem,this);
        }
#endif
    }
}
