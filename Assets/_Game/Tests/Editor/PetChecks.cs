using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy.Tests
{
    // 펫 10종의 데이터와 태그 제공, 저장 기록을 검사한다.
    public static class PetChecks
    {
        [MenuItem("Tools/Dark Fantasy/Check Pets")]
        public static void Check()=>Debug.Log(Run());
        static void Require(bool ok,string what) { if(!ok) throw new Exception("펫 검사 실패: "+what); }

        public static string Run()
        {
            var pets=AssetDatabase.LoadAssetAtPath<GrowthData>("Assets/_Game/ScriptableObjects/TestGrowth.asset").pets;
            int elements=Enum.GetValues(typeof(ElementTag)).Length;
            Require(pets.Length==elements && pets.All(p=>p),"등록 수");
            Require(pets.Select(p=>p.id).Distinct().Count()==elements && pets.All(p=>!string.IsNullOrWhiteSpace(p.id)),"ID");
            Require(pets.Select(p=>p.icon).Distinct().Count()==elements && pets.All(p=>p.icon && p.boltSprite),"그림");
            Require(pets.All(p=>p.displayName.Length>0 && p.description.Length>5),"이름과 설명");
            Require(pets.All(p=>p.tags.elementTags.Count()==1 && !p.tags.attackTags.Any()) &&
                pets.Select(p=>p.tags.elementTags.First()).Distinct().Count()==elements,"속성마다 하나");
            var recount=typeof(TagCounter).GetMethod("Recount",BindingFlags.Instance|BindingFlags.NonPublic);
            foreach(var pet in pets)
            {
                var counter=new TagCounter();
                recount.Invoke(counter,new object[]{new ItemData[]{pet}});
                int key=TagCounter.Key(pet.tags.elementTags.First());
                Require(Enumerable.Range(0,TagCounter.Kinds).All(k=>counter.Count(k)==(k==key?1:0)),"태그 "+pet.id);
            }
            // 펫이 없던 시절의 기록도 그대로 읽고, 고른 펫은 저장 뒤에도 남는다.
            var old=JsonUtility.FromJson<ProgressRecord>("{\"mana\":5}");
            old.Upgrade();
            Require(old.petId=="" && old.pets.Count==0 && old.mana==5,"이전 기록");
            old.petId=pets[1].id;
            Require(JsonUtility.FromJson<ProgressRecord>(JsonUtility.ToJson(old)).petId==pets[1].id,"저장");
            var player=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player.prefab");
            // 핵심 컴포넌트는 씬에서 붙인다. 프리팹에 함께 있으면 두 개가 되어 전투가 망가진다.
            Require(!player.GetComponent<PetController>() && !player.GetComponent<Health>() && !player.GetComponent<SkillController>(),"플레이어 프리팹 중복");
            return $"PASS {pets.Length} pets, one per element, tags, save record, player prefab";
        }
    }
}
