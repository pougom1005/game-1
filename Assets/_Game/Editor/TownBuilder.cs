using System;
using System.Linq;
using DarkFantasy.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DarkFantasy.EditorTools
{
    public static class TownBuilder
    {
        static T[] Catalog<T>() where T:ScriptableObject =>
            AssetDatabase.FindAssets("t:"+typeof(T).Name,new[]{"Assets/_Game/ScriptableObjects"})
                .Select(guid=>AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(x=>x).OrderBy(x=>x.name,StringComparer.Ordinal).ToArray();

        public static void Bake()
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Game/Scenes/Town.unity");
            var town=Object.FindAnyObjectByType<TownController>();
            foreach(var f in town.facilities)
            {
                f.transform.SetParent(town.transform);
                f.onMap=false;
                f.transform.localPosition=Vector3.zero;
                f.interactionOffset=Vector2.zero;
            }
            foreach(string name in new[]{"Central Square","Town District"})
            {
                var old=town.transform.Find(name);
                if(old) Object.DestroyImmediate(old.gameObject);
            }
            var map=new TownPixels(town);
            // 무기 고유 스킬은 공용 스킬 도감에 넣지 않는다.
            var unique=Catalog<WeaponData>().Select(x=>x.uniqueAbility).ToArray();
            town.skills=Catalog<CommonSkillData>().Where(x=>!unique.Contains(x)).ToArray();
            town.relics=Catalog<RelicData>();
            town.monsters=Catalog<EnemyData>();
            town.synergies=Catalog<SynergyData>();
            void Facility(FacilityKind kind,int x,int y)
            {
                var f=town.facilities.Single(item=>item.kind==kind);
                f.onMap=true;
                f.transform.position=map.At(x,y);
                f.radius=1.42f;
            }
            Facility(FacilityKind.Gate,835,300);
            Facility(FacilityKind.Forge,366,434);
            Facility(FacilityKind.Library,1443,782);
            Facility(FacilityKind.Wardrobe,1290,442);
            Facility(FacilityKind.Shop,270,800);
            Facility(FacilityKind.Guild,600,824);
            Facility(FacilityKind.Plaza,837,690);
            town.startPoint.position=map.At(837,768);
            town.returnPoint.position=map.At(837,760);
            town.player.transform.position=town.startPoint.position;
            var cam=Camera.main;
            cam.GetComponent<CameraFollow>().enabled=true;
            cam.orthographic=true;
            cam.orthographicSize=Mathf.Sqrt(.27f*1671*941*9/16)/70;
            cam.transform.position=town.startPoint.position+Vector3.back*10;

            // 계단은 걸어 오를 수 있게 비워 둔다.
            map.Box("Gate west",672,180,764,336);
            map.Box("Gate east",903,180,998,336);
            map.Box("Gate threshold",764,60,903,240);
            map.Box("Forge",158,330,532,406);
            map.Box("Wardrobe",1146,340,1434,412);
            map.Box("Shop",168,700,412,772);
            map.Box("Library",1223,690,1402,796);
            map.Box("Library",1484,690,1577,796);
            map.Box("Library",1402,690,1484,752);
            // 숲과 절벽, 울타리 너머는 막는다.
            map.Box("North",0,0,1671,92);
            map.Box("West",0,0,62,941);
            map.Box("East",1602,0,1671,941);
            map.Box("South",0,900,1671,941);
            map.Box("South bank",0,854,738,900);
            map.Box("South bank",937,854,1671,900);
            map.Box("Cliff",500,92,690,236);
            map.Box("Cliff",980,92,1182,236);
            map.Objects();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new Exception("Town save failed");
            Debug.Log("Town bake OK");
        }
    }
}
