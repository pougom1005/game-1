using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DarkFantasy.Tests
{
    [InitializeOnLoad]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class TownChecks
    {
        const string Test="TownChecks.Active";
        static IEnumerator run;
        static int last=-1;
        static TownChecks()
        {
            if(SessionState.GetBool(Test,false)) EditorApplication.update+=Tick;
        }

        // Run in an isolated batch project. Do not write to the player's save directory.
        public static void Start()
        {
            if(!Application.isBatchMode) throw new InvalidOperationException("Batch test only");
            EditorApplication.delayCall+=OpenTown;
        }

        static void OpenTown()
        {

            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Town.unity");
            SessionState.SetBool("DarkFantasy.IsolatedTests",true);
            SessionState.SetBool(Test,true);
            EditorApplication.update-=Tick;
            EditorApplication.update+=Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying || last==Time.frameCount) return;
            last=Time.frameCount;
            try
            {
                run??=Check();
                if(run.MoveNext()) return;
                Debug.Log(ExpansionChecks.Run());
                Debug.Log(EconomyChecks.Run());
                Debug.Log("TOWN TEST PASS");
                Finish(0);
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                Finish(1);
            }
        }

        static void Finish(int result)
        {
            SessionState.SetBool(Test,false);
            SessionState.SetBool("DarkFantasy.IsolatedTests",false);
            EditorApplication.update-=Tick;
            EditorApplication.Exit(result);
        }
        static void Require(bool value,string message)
        {
            if(!value) throw new InvalidOperationException("Town test failed: "+message);
            Debug.Log("TOWN OK "+message);
        }
        static void Click(string name)
        {
            var b=Object.FindObjectsByType<Button>().LastOrDefault(x=>x.name==name && x.interactable);
            if(!b) throw new Exception("Missing button "+name);
            b.onClick.Invoke();
        }
        static void CheckPaths(TownController town)
        {
            const float step=4f/35;
            var boxes=town.district.GetComponentsInChildren<BoxCollider2D>().Where(b=>b.enabled).Select(b=>b.bounds).ToArray();
            float radius=town.player.GetComponent<CircleCollider2D>().radius+.025f;
            var start=(Vector2)town.startPoint.position;
            var visited=new System.Collections.Generic.HashSet<Vector2Int>();
            var queue=new System.Collections.Generic.Queue<Vector2Int>();
            var targets=town.facilities.Where(x=>x.onMap).Select(x=>x.Point).ToList();
            targets.Add(town.returnPoint.position);
            queue.Enqueue(Vector2Int.zero);
            while(queue.Count>0 && targets.Count>0)
            {
                var cell=queue.Dequeue();
                if(!visited.Add(cell)) continue;
                Vector2 p=start+(Vector2)cell*step;
                if(!town.DistrictBounds.Contains(p)) continue;
                bool blocked=false;
                foreach(var box in boxes)
                    if(box.SqrDistance(p)<=radius*radius) { blocked=true;break; }
                if(blocked) continue;
                targets.RemoveAll(t=>(p-t).sqrMagnitude<step*step);
                queue.Enqueue(cell+Vector2Int.up);
                queue.Enqueue(cell+Vector2Int.down);
                queue.Enqueue(cell+Vector2Int.left);
                queue.Enqueue(cell+Vector2Int.right);
            }
            if(targets.Count>0) Debug.LogError($"Visited {visited.Count} {visited.Min(v=>v.x)} {visited.Max(v=>v.x)} {visited.Min(v=>v.y)} {visited.Max(v=>v.y)} radius {radius} "+string.Join(";",town.district.GetComponentsInChildren<BoxCollider2D>().Where(b=>b.enabled && (b.bounds.size.magnitude>20 || b.bounds.SqrDistance(start)<25)).Select(b=>b.name+b.bounds)));
            foreach(var p in targets)
                Debug.LogError($"Unreachable {p}, map {town.DistrictBounds}, blocks "+string.Join(",",town.district.GetComponentsInChildren<BoxCollider2D>().Where(b=>b.enabled && b.bounds.SqrDistance(p)<1).Select(b=>b.name+b.bounds)));
            Require(targets.Count==0,"all entrance and return paths, "+boxes.Length+" colliders");
        }

        static IEnumerator Check()
        {
            for(int i=0;i<8;i++) yield return null;
            var town=Object.FindAnyObjectByType<TownController>();
            var cam=Camera.main;
            var hero=town.player;
            var body=hero.GetComponent<Rigidbody2D>();
            var group=hero.GetComponent<SortingGroup>();
            var sprite=hero.transform.Find("Visual").GetComponent<SpriteRenderer>();
            Time.captureDeltaTime=1f/60;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var held=new KeyboardState();
            void Press(params Key[] keys)=>held=new KeyboardState(keys);
            // Inject during the game update so editor focus cannot consume the keyboard state.
            var loop=UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
            int update=Array.FindIndex(loop.subSystemList,x=>x.type==typeof(UnityEngine.PlayerLoop.Update));
            var systems=loop.subSystemList[update].subSystemList.ToList();
            systems.Insert(0,new UnityEngine.LowLevel.PlayerLoopSystem{
                type=typeof(TownChecks),
                updateDelegate=()=>InputState.Change(keyboard,held,InputUpdateType.Dynamic)
            });
            loop.subSystemList[update].subSystemList=systems.ToArray();
            UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);
            void Move(Vector2 position)
            {
                body.position=position;
                body.linearVelocity=Vector2.zero;
                hero.transform.position=position;
                Physics2D.SyncTransforms();
            }
            bool TextHas(string value)=>Object.FindObjectsByType<Text>().Any(t=>t.text.Contains(value));
            var map=town.district;
            var size=town.DistrictBounds.size;
            Require(Mathf.Abs(size.x-3342f/35)<.01f && Mathf.Abs(size.y-1882f/35)<.01f,"district "+size);
            Require(sprite.sprite.rect.height==17 && sprite.sprite.pixelsPerUnit==14 &&
                Mathf.Abs(sprite.bounds.size.y-17f/14)<.01f,"hero size "+sprite.bounds.size);
            Require(town.Nearest==null && !TextHas("[ E ]"),"hidden prompt");
            Require(hero.GetComponent<WeaponController>().InTown && hero.GetComponent<SkillController>().InTown && hero.GetComponent<SkillController>().Slots.Used==0,"town combat mode");
            var overlays=Object.FindObjectsByType<TownOccluder>();
            Require(overlays.Length>100 && overlays.All(o=>o.GetComponent<SpriteRenderer>().sprite),"foreground "+overlays.Length);
            Require(map.sprite.texture.filterMode==FilterMode.Point && map.sprite.texture.mipmapCount==1,"point filtering");
            Require(town.skills.Length>0 && town.monsters.Length>0 && town.relics.Length>0 && town.synergies.Length>0,"catalog references");
            CheckPaths(town);
            var pos=body.position;
            Vector3 prev=cam.transform.position;
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                var target=new RenderTexture(1280,720,24);
                cam.targetTexture=target;
                // A camera render does not include ScreenSpaceOverlay. Bind only for the test capture.
                var canvas=town.GetComponentInChildren<Canvas>();
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=cam;
                canvas.planeDistance=3;
                Canvas.ForceUpdateCanvases();
                for(int capture=0;capture<12;capture++) yield return null;
                yield return null;
                yield return null;
                cam.Render();
                var prior=RenderTexture.active;
                RenderTexture.active=target;
                var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,1280,720),0,0);
                System.IO.File.WriteAllBytes("Library/TownPlay.png",image.EncodeToPNG());
                foreach(var icon in canvas.GetComponentsInChildren<TownSign>())
                {
                    var center=cam.WorldToScreenPoint(icon.rectTransform.TransformPoint(icon.rectTransform.rect.center));
                    var sample=image.GetPixels((int)center.x-11,(int)center.y-11,22,22);
                    Require(sample.Count(p=>p.r>.8f && p.g>.8f && p.b>.7f)>45,
                        "visible icon "+icon.transform.parent.name);
                }
                RenderTexture.active=prior;
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                cam.targetTexture=null;
                Object.Destroy(image);
                Object.Destroy(target);
            }
            Press(Key.D);
            yield return null;
            for(int i=0;i<120 && body.position.x<pos.x+.45f;i++) yield return null;
            Press();
            for(int i=0;i<5;i++) yield return null;
            Require(body.position.x>pos.x && cam.transform.position.x>prev.x,$"movement and following {pos} -> {body.position}, camera {prev} -> {cam.transform.position}, speed {hero.Final.moveSpeed}, delta {Time.deltaTime}");
            foreach(float aspect in new[]{16f/9,4f/3,21f/9,9f/16})
            {
                cam.aspect=aspect;
                foreach(int direction in new[]{-1,1})
                {
                    Move(new Vector2(direction*size.x,direction*size.y));
                    for(int i=0;i<18;i++) yield return null;
                    var c=cam.transform.position;
                    float h=cam.orthographicSize;
                    float area=4*h*h*aspect/(size.x*size.y);
                    Require(Mathf.Abs(c.x)+h*aspect<=size.x/2+.001f && Mathf.Abs(c.y)+h<=size.y/2+.001f &&
                        Mathf.Abs(area-.0675f)<.002f,"camera "+aspect+" area "+area);
                }
            }
            cam.ResetAspect();
            var guild=town.facilities.Single(f=>f.kind==FacilityKind.Guild);
            var roof=overlays.Single(o=>o.name=="Guild foreground").GetComponent<SpriteRenderer>();
            Move(guild.Point+Vector2.up*3.5f);
            for(int i=0;i<5;i++) yield return null;
            Require(group.sortingOrder<roof.sortingOrder,"behind guild");
            Move(guild.Point);
            for(int i=0;i<5;i++) yield return null;
            Require(group.sortingOrder>roof.sortingOrder,"in front of guild");
            Press(Key.W);
            for(int i=0;i<36;i++) yield return null;
            Press();
            Require(body.position.y>guild.Point.y+.25f && body.position.y<guild.Point.y+1.12f,"guild collision");
            Move(town.startPoint.position);
            for(int i=0;i<5;i++) yield return null;
            foreach(var button in new[]{"설정","상점","패스","성장","과제"})
            {
                Click(button);
                yield return null;
                Require(Time.timeScale==0 && TextHas("×"),"HUD "+button);
                town.Close();
                yield return null;
            }
            JourneyChecks.AtTown(town);
            var entrances=town.facilities.Where(x=>x.onMap).OrderBy(x=>x.kind==FacilityKind.Gate).ToArray();
            Require(entrances.Length==7,"seven facilities");
            foreach(var f in entrances)
            {
                Move(f.Point);
                for(int i=0;i<6;i++) yield return null;
                Require(town.Nearest==f && TextHas("[ E ]"),"prompt "+f.kind);
                Press(Key.E);
                yield return null;
                yield return null;
                Press();
                yield return null;
                Require(Time.timeScale==0 && TextHas("×") && !TextHas("[ E ]"),"E "+f.kind);
                if(f.kind==FacilityKind.Library)
                    foreach(var category in new[]{"스킬","유물","몬스터","속성","시너지"})
                    {
                        Click(category);
                        yield return null;
                        Require(TextHas(category+" 도감"),category);
                    }
                if(f.kind==FacilityKind.Guild) { Click("업적"); yield return null; Require(TextHas("업적"),"guild achievements"); }
                if(f.kind==FacilityKind.Plaza)
                {
                    Click("직업 선택");
                    yield return null;
                    Require(town.Opened.kind==FacilityKind.ClassHall,"class selection");
                }
                if(f.kind==FacilityKind.Gate) break;
                town.Close();
                yield return null;
            }
            Click("시련의 미궁");
            yield return null;
            Click("시련의 미궁 입장");
            for(int i=0;i<600 && (SceneManager.GetActiveScene().name!="LabyrinthTest"||Campaign.Loading);i++) yield return null;
            Require(SceneManager.GetActiveScene().name=="LabyrinthTest" && Campaign.Running,"labyrinth entry");
            var journey=JourneyChecks.InDungeon();
            while(journey.MoveNext()) yield return null;
        }
    }
}
