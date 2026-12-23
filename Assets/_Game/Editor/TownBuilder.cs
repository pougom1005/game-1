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
            Facility(FacilityKind.Gate,835,299);
            Facility(FacilityKind.Forge,280,309);
            Facility(FacilityKind.Library,1356,295);
            Facility(FacilityKind.Wardrobe,441,532);
            Facility(FacilityKind.Shop,1250,550);
            Facility(FacilityKind.Guild,839,794);
            Facility(FacilityKind.Plaza,836,498);
            town.startPoint.position=map.At(836,555);
            town.returnPoint.position=map.At(837,522);
            town.player.transform.position=town.startPoint.position;
            var cam=Camera.main;
            cam.GetComponent<CameraFollow>().enabled=true;
            cam.orthographic=true;
            cam.orthographicSize=Mathf.Sqrt(.27f*1671*941*9/16)/70;
            cam.transform.position=town.startPoint.position+Vector3.back*10;

            map.Box("Gate west",634,74,759,268);
            map.Box("Gate east",914,74,1036,268);
            map.Box("Gate threshold",754,74,916,228);
            map.Slice("Gate",1,816,850,59,707,964,68,635,1036,230,635,1036);
            map.Box("Forge",138,212,454,281);
            map.Slice("Forge",80,271,282,108,185,390,197,127,458,281,135,450);
            map.Box("Library",1246,210,1533,267);
            map.Slice("Library",64,1353,1372,107,1271,1469,198,1231,1548,267,1245,1534);
            map.Box("Wardrobe",279,443,541,508);
            map.Slice("Wardrobe",298,391,403,318,301,497,431,270,550,508,279,539);
            map.Box("Shop",1148,455,1394,520);
            map.Slice("Shop",335,1295,1306,353,1178,1371,426,1143,1403,520,1148,1394);
            map.Box("Guild",692,714,987,757);
            map.Slice("Guild",593,836,846,613,752,939,687,673,1007,768,685,997);
            map.Box("Crystal",768,426,902,476);
            map.Slice("Crystal",363,834,839,386,819,854,401,819,854,407,795,876,425,768,901,457,768,901,478,800,872);
            map.Prop("Well",1063,572,64,82,31);

            // The perimeter follows the inside of the ramparts and the north housing row.
            map.Box("North",0,0,1671,57);
            map.Box("West",0,0,49,941);
            map.Box("East",1621,0,1671,941);
            map.Box("South",0,826,1671,941);
            map.Box("West bastion",0,728,176,821);
            map.Box("East bastion",1529,721,1671,821);
            map.Box("South bridge west",638,798,719,823);
            map.Box("South bridge east",958,798,1034,823);
            map.Box("Western wall",0,307,143,351);
            map.Box("Eastern wall",1380,294,1671,313);
            map.Box("Chapel steps",1316,299,1330,323);
            map.Box("Side wall",249,335,268,458);
            map.Box("Side wall",524,350,541,404);
            map.Box("Side wall",1406,365,1422,460);

            foreach(var (l,t,r,b) in new (int,int,int,int)[]{
                (44,143,123,226),(87,28,222,147),(345,0,490,105),(512,0,644,67),
                (465,134,568,249),(530,257,631,353),(1061,0,1207,126),(1132,0,1259,72),
                (1037,133,1103,218),(1153,204,1251,302),(1041,254,1151,363),(1506,63,1612,161),
                (132,294,252,437),(1460,315,1556,400),(1420,370,1526,467),(1530,355,1611,453),
                (38,461,139,554),(114,523,212,604),(0,553,161,669),(246,534,414,672),
                (480,551,624,677),(1093,574,1210,684),(1288,550,1426,673),(1509,469,1635,590),
                (1551,596,1671,681),(246,717,346,816),(403,687,517,798),(1110,704,1218,804),
                (1317,717,1429,811),(1412,681,1509,788)})
                map.House(l,t,r,b);
            foreach(var (x,y,w,h) in new (int,int,int,int)[]{
                (35,103,70,94),(299,105,111,105),(473,170,80,83),(49,451,73,94),
                (126,388,70,80),(510,354,57,67),(556,478,58,82),(104,705,94,86),
                (194,781,121,101),(506,649,75,94),(657,750,68,74),(1015,109,98,109),
                (1190,247,68,87),(1616,249,108,104),(1456,346,65,71),(1414,417,80,86),
                (1608,516,77,90),(1544,659,93,101),(1084,679,83,79),(1024,726,59,80)})
                map.Tree(x,y,w,h);
            foreach(var (x,y) in new (int,int)[]{
                (552,166),(493,299),(653,375),(1125,216),(1570,289),(1036,400),
                (220,535),(598,522),(1118,502),(700,611),(1488,603),(480,685),
                (612,769),(775,783),(909,783),(1207,709)})
                map.Prop("Lantern",x,y,16,62,11);
            foreach(var (x,y) in new (int,int)[]{(735,410),(939,410),(733,572),(939,572)})
                map.Prop("Banner",x,y,20,84,12);
            foreach(var (x,y) in new (int,int)[]{(720,306),(951,306),(620,439),(1054,452),(626,584),(1016,607)})
                map.Prop("Planter",x,y,54,39,23);
            foreach(var (x,y) in new (int,int)[]{(548,515),(1128,388),(1257,323),(1427,538),(652,645),(364,670),(1397,677)})
                map.Prop("Stall",x,y,54,56,27);
            foreach(var (x,y) in new (int,int)[]{
                (182,288),(220,288),(334,288),(435,288),(462,281),(295,514),(367,515),
                (502,510),(573,510),(1167,514),(1193,523),(1323,532),(1368,529),
                (1453,468),(1281,653),(1306,666),(1420,671),(516,669),(590,677),
                (562,792),(501,796),(648,754),(1092,675),(118,425),(523,351),(1290,275)})
                map.Prop("Crate or barrel",x,y,24,27,15);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new Exception("Town save failed");
            Debug.Log("Town bake OK");
        }
    }
}
