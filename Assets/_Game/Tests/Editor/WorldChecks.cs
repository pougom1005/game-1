using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DarkFantasy.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DarkFantasy.Tests
{
    // 확대된 마을, 연결 동굴, 25칸 가방, 레벨업 선택, 상자와 포털을 실제 플레이 모드에서 검사한다.
    // 저장 파일을 건드리지 않도록 프로젝트 복사본에서 배치 모드로만 실행한다.
    [InitializeOnLoad]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class WorldChecks
    {
        const string Test="WorldChecks.Active";
        const BindingFlags Any=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        static readonly Stack<IEnumerator> nested=new();
        static bool started;
        static int last=-1,errors;
        static WorldChecks()
        {
            if(SessionState.GetBool(Test,false)) EditorApplication.update+=Tick;
        }

        public static void Start()
        {
            if(!Application.isBatchMode) throw new InvalidOperationException("Batch test only");
            EditorApplication.delayCall+=()=>
            {
                try { if(Part is "" or "0") Layouts(); }
                catch(Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); return; }
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Town.unity");
                SessionState.SetBool("DarkFantasy.IsolatedTests",true);
                SessionState.SetBool(Test,true);
                EditorApplication.update-=Tick;
                EditorApplication.update+=Tick;
                EditorApplication.EnterPlaymode();
            };
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying || last==Time.frameCount) return;
            last=Time.frameCount;
            try
            {
                if(!started)
                {
                    started=true;
                    Application.logMessageReceived+=(text,trace,type)=>
                    {
                        if(type is LogType.Exception or LogType.Error or LogType.Assert) { errors++;Debug.Log("WORLD LOGGED "+text); }
                    };
                    nested.Push(Check());
                }
                while(nested.Count>0)
                {
                    var top=nested.Peek();
                    if(!top.MoveNext()) { nested.Pop();continue; }
                    if(top.Current is IEnumerator child) { nested.Push(child);continue; }
                    return;
                }
                Require(errors==0,"no runtime errors, "+errors);
                Debug.Log("WORLD TEST PASS");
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
            if(!value) throw new InvalidOperationException("World test failed: "+message);
            Debug.Log("WORLD OK "+message);
        }

        // ---------------------------------------------------------------- 지형 생성

        static void Layouts()
        {
            var themes=Resources.LoadAll<DungeonThemeData>("Themes");
            var types=new (float scale,bool arena,Vector2Int size)[]{(2,false,new(28,18)),(2.5f,false,new(35,23)),(3,true,new(42,28))};
            int total=0,decor=0;
            var shapes=new HashSet<string>();
            foreach(var theme in themes) foreach(var (scale,arena,size) in types) foreach(int width in new[]{3,4}) for(int seed=0;seed<30;seed++)
            {
                int key=seed*7331+theme.id.Sum(c=>c*31);
                var map=new CaveLayout(key,scale,width,null,theme.terrain);
                var again=new CaveLayout(key,scale,width,null,theme.terrain);
                void Fail(string why)=>throw new Exception($"{theme.id} {scale} {width} {seed} {why}");
                if(!map.Connected() || !map.Sealed()) Fail("connection");
                if(!map.open.Cast<bool>().SequenceEqual(again.open.Cast<bool>()) || map.decor.Count!=again.decor.Count) Fail("seed");
                if(Mathf.Abs((map.half.x-1)*2-size.x)>1 || Mathf.Abs((map.half.y-1)*2-size.y)>1) Fail("size "+map.half);
                // 바깥 암벽과 떨어진 바위나 기둥이 바닥 위에 하나도 없어야 한다.
                if(map.Islands().Count>0) Fail("blocking rocks "+map.Islands().Count);
                if(map.decor.Any(d=>!map.open[d.Cell.x,d.Cell.y])) Fail("decor off floor");
                // 어떤 바닥 칸도 한 칸 폭의 틈에 놓이지 않는다.
                for(int y=1;y<map.H-1;y++) for(int x=1;x<map.W-1;x++)
                    if(map.open[x,y] && (!map.open[x-1,y] && !map.open[x+1,y] || !map.open[x,y-1] && !map.open[x,y+1])) Fail($"pinch {x},{y}");
                total++;
                decor+=map.decor.Count;
                shapes.Add(string.Concat(map.open.Cast<bool>().Select(v=>v?'1':'0')));
            }
            Require(themes.Length==11 && shapes.Count==total,$"{total} caves connected, sealed, reproducible, all distinct, no obstacles, {decor} flat decorations");
            static float Scale(RoomType type)=>type switch{RoomType.Elite=>2.5f,RoomType.MiniBoss or RoomType.Boss=>3,_=>2};
            double before=0,after=0;
            int links=0,longestLink=0;
            foreach(var name in new[]{"TrialLabyrinth","AwakeningLabyrinth"})
            {
                var data=AssetDatabase.LoadAssetAtPath<LabyrinthData>("Assets/_Game/ScriptableObjects/Labyrinths/"+name+".asset");
                for(int seed=0;seed<20;seed++) for(int stage=1;stage<=5;stage++)
                {
                    var g=StageGenerator.Generate(data,seed,1+seed%5,stage);
                    var open=new HashSet<Vector2Int>();
                    CaveLayout.Arrange(g.Rooms,Scale,CaveLayout.Passage);
                    foreach(var a in g.Rooms) foreach(var b in g.Rooms)
                    {
                        if(a==b) continue;
                        var gap=new Vector2Int(Mathf.Abs(a.Center.x-b.Center.x),Mathf.Abs(a.Center.y-b.Center.y))*2-a.Grid-b.Grid;
                        if(gap.x<0 && gap.y<0) throw new Exception("rooms overlap "+seed);
                        if(!a.Links.Contains(b)) continue;
                        // 이전 구조는 모든 방의 간격이 52×36으로 고정되어 있었다.
                        bool across=a.Cell.x!=b.Cell.x;
                        Vector2Int ha=CaveLayout.Half(Scale(a.Type)),hb=CaveLayout.Half(Scale(b.Type));
                        int walls=across?ha.x+hb.x:ha.y+hb.y;
                        int now=(across?Mathf.Abs(a.Center.x-b.Center.x):Mathf.Abs(a.Center.y-b.Center.y))-walls;
                        before+=(across?52:36)-walls;after+=now;links++;
                        longestLink=Mathf.Max(longestLink,now);
                    }
                    foreach(var r in g.Rooms)
                    {
                        float scale=Scale(r.Type);
                        var cave=new CaveLayout(seed^r.Cell.x*73856093^r.Cell.y*19349663,scale,4,r,themes[seed%11].terrain);
                        for(int y=0;y<cave.H;y++) for(int x=0;x<cave.W;x++)
                            if(cave.open[x,y] && !open.Add(r.Center-r.Grid/2+new Vector2Int(x,y))) throw new Exception("cells overlap");
                    }
                    // 스테이지 전체를 하나의 지형으로 보고 입구에서 모든 바닥까지 걸어서 도달하는지 확인한다.
                    var start=g.Entrance.Center;
                    int reached=Search(start,null,open.Contains).Count;
                    if(reached!=open.Count) throw new Exception($"stage {name} {seed} {stage}: {reached}/{open.Count}");
                }
            }
            Debug.Log("WORLD OK 200 stages fully walkable across rooms");
            Require(after/before>.4 && after/before<.6,$"corridors {before/links:0.0} -> {after/links:0.0} units ({after/before:P0}), longest {longestLink}");
        }

        static readonly Vector2Int[] sides={Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
        static Dictionary<Vector2Int,Vector2Int> Search(Vector2Int start,Vector2Int? goal,Func<Vector2Int,bool> open)
        {
            var from=new Dictionary<Vector2Int,Vector2Int>{{start,start}};
            var queue=new Queue<Vector2Int>(new[]{start});
            while(queue.Count>0)
            {
                var p=queue.Dequeue();
                if(p==goal) break;
                foreach(var d in sides) if(open(p+d) && !from.ContainsKey(p+d)) { from.Add(p+d,p);queue.Enqueue(p+d); }
            }
            return from;
        }

        // ---------------------------------------------------------------- 공용 도구

        static Keyboard keyboard;
        static Mouse mouse;
        static KeyboardState held;
        static MouseState pointer;
        static void Press(params Key[] keys)=>held=new KeyboardState(keys);
        static void Devices()
        {
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard=InputSystem.AddDevice<Keyboard>();
            mouse=InputSystem.AddDevice<Mouse>();
            var loop=UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
            int update=Array.FindIndex(loop.subSystemList,x=>x.type==typeof(UnityEngine.PlayerLoop.Update));
            var systems=loop.subSystemList[update].subSystemList.ToList();
            systems.Insert(0,new UnityEngine.LowLevel.PlayerLoopSystem{type=typeof(WorldChecks),updateDelegate=()=>
            {
                InputState.Change(keyboard,held,InputUpdateType.Dynamic);
                InputState.Change(mouse,pointer,InputUpdateType.Dynamic);
            }});
            loop.subSystemList[update].subSystemList=systems.ToArray();
            UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);
        }
        static IEnumerator Frames(int n) { for(int i=0;i<n;i++) yield return null; }
        static IEnumerator Tap(Key key)
        {
            Press(key);
            yield return Frames(2);
            Press();
            yield return Frames(2);
        }

        static IEnumerator Shot(string name,float size=0,Vector2? center=null)
        {
            var cam=Camera.main;
            var target=new RenderTexture(1600,900,24);
            var overlays=Object.FindObjectsByType<Canvas>().Where(c=>c.isRootCanvas && c.renderMode==RenderMode.ScreenSpaceOverlay && c.isActiveAndEnabled).ToArray();
            float ortho=cam.orthographicSize;
            var place=cam.transform.position;
            var follow=cam.GetComponent<CameraFollow>();
            cam.targetTexture=target;
            if(size>0)
            {
                follow.enabled=false;
                cam.orthographicSize=size;
                if(center.HasValue) cam.transform.position=new Vector3(center.Value.x,center.Value.y,place.z);
            }
            else foreach(var canvas in overlays)
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=cam;
                canvas.planeDistance=3;
                canvas.sortingOrder+=10000;
            }
            Canvas.ForceUpdateCanvases();
            yield return Frames(2);
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prior=RenderTexture.active;
            RenderTexture.active=target;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1600,900),0,0);
            System.IO.File.WriteAllBytes("Library/Shot_"+name+".png",image.EncodeToPNG());
            RenderTexture.active=prior;
            if(size<=0) foreach(var canvas in overlays)
            {
                if(!canvas) continue;
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder-=10000;
            }
            cam.targetTexture=null;
            if(size>0)
            {
                cam.orthographicSize=ortho;
                cam.transform.position=place;
                follow.enabled=true;
            }
            Object.Destroy(image);
            Object.Destroy(target);
            yield return null;
        }

        static object Call(object target,string method,params object[] args)
        {
            try { return target.GetType().GetMethod(method,Any).Invoke(target,args); }
            catch(TargetInvocationException ex) { throw new Exception(method+": "+ex.InnerException,ex.InnerException); }
        }
        static void Set(object target,string property,object value)=>target.GetType().GetProperty(property,Any).SetValue(target,value);
        static T Read<T>(object target,string field)=>(T)target.GetType().GetField(field,Any).GetValue(target);
        static bool TextHas(string value)=>Object.FindObjectsByType<Text>().Any(t=>t.isActiveAndEnabled && t.text.Contains(value));
        static Button Find(string name)=>Object.FindObjectsByType<Button>().LastOrDefault(x=>x.name==name && x.isActiveAndEnabled);
        static void Click(string name)
        {
            var b=Find(name);
            if(!b || !b.interactable) throw new Exception("Missing button "+name);
            b.onClick.Invoke();
        }

        // -worldPart로 서로 독립된 묶음을 나누어 동시에 실행할 수 있다. 생략하면 모두 실행한다.
        static string Part
        {
            get
            {
                var args=Environment.GetCommandLineArgs();
                int at=Array.IndexOf(args,"-worldPart");
                return at<0?"":args[at+1];
            }
        }

        static IEnumerator Check()
        {
            Time.captureDeltaTime=1f/60;
            Devices();
            yield return Frames(8);
            string part=Part;
            if(part is "" or "0") yield return TownStage();
            if(part=="0") yield break;
            if(part=="31") { yield return TownWeapons();yield break; }
            Require(Campaign.Enter(LabyrinthKind.TrialLabyrinth),"enter labyrinth");
            while(Campaign.Loading) yield return null;
            yield return Frames(6);
            m=Object.FindAnyObjectByType<LabyrinthManager>();
            bag=m.player.GetComponent<InventoryDebugPanel>();

            if(part is "" or "1") { yield return Inventory();yield return LevelUps();yield return Chests(); }
            if(part is "" or "2") { yield return Themes();yield return Walkthrough(); }
            if(part is "" or "3") yield return Collisions();
            if(part is "" or "4") yield return Portals();
            if(part is "" or "5") { yield return Enemy();yield return WeaponSkills();yield return Atlas(); }
            if(part is "" or "6") yield return Attacks(0,6);
            if(part is "" or "7") yield return Relics();
            if(part is "" or "8") yield return Attacks(6,13);
            if(part is "" or "9") { yield return Bosses();yield return OpenRooms(); }
            if(part is "" or "10") yield return Barriers();
            if(part is "" or "11") { yield return Looks();yield return BigChase(); }
            if(part is "" or "12") yield return SelfDamage(0,6);
            if(part is "" or "13") yield return Replacing();
            if(part is "" or "15") { yield return Sizes();yield return SizedSpawns(); }
            if(part is "" or "16") yield return SizedChase();
            if(part is "" or "17") { yield return Jobs();yield return JobSpawns(); }
            if(part is "" or "18") yield return JobAttacks(false);
            if(part is "" or "19") yield return JobAttacks(true);
            if(part is "" or "20") { yield return JobTactics();yield return JobDodges();yield return JobRoam(); }
            if(part is "" or "21") { yield return Variants();yield return VariantSpawns(); }
            for(int i=0;i<4;i++) if(part=="" || part==(22+i).ToString()) yield return Patterns(Slice(Beasts(),i,4));
            if(part is "" or "26") yield return VariantEffects();
            if(part is "" or "30") yield return RewardBag();
            if(part is "" or "34") yield return RelicDetails();
            if(part is "" or "35") { yield return SingleClaims();yield return RelicQueue(); }
            if(part is "" or "36") { yield return SummonGrades();yield return SummonCrowd();yield return SummonLevelUp();yield return SummonRooms(); }
            if(part is "" or "32") yield return WarriorAttacks();
            if(part is "" or "33") yield return Whirlwinds();
            for(int i=0;i<3;i++) if(part=="" || part==(27+i).ToString()) { yield return Stand();yield return Dodges(Slice(Beasts(),i,3).SelectMany(Pair).ToArray(),40); }
            if(part is "" or "14") { yield return SelfDamage(6,13);yield return LiveBoss(); }
        }

        // ---------------------------------------------------------------- 마을 공격과 무기 스킬

        static IEnumerator Click(Vector2 at,MouseButton button)
        {
            pointer=new MouseState{position=at};
            yield return Frames(2);
            pointer=new MouseState{position=at}.WithButton(button);
            yield return Frames(2);
            pointer=new MouseState{position=at};
        }
        static IEnumerator Until(Func<bool> done,int frames,string what)
        {
            for(int i=0;i<frames && !done();i++) yield return null;
            if(what==null) { if(!done()) throw new Exception("timed out"); }
            else Require(done(),what);
        }

        static IEnumerator TownFight(TownController town)
        {
            var weapon=town.player.GetComponent<WeaponController>();
            var skills=town.player.GetComponent<SkillController>();
            var body=town.player.GetComponent<Rigidbody2D>();
            Vector2 start=town.startPoint.position;
            body.position=start;
            town.player.transform.position=start;
            yield return Frames(40);
            var units=Object.FindObjectsByType<Health>();
            int hits=0,swings=0;
            foreach(var unit in units) unit.Dealt+=(_,_)=>hits++;
            weapon.Attacked+=_=>swings++;
            var center=new Vector2(Screen.width,Screen.height)*.5f;
            yield return Click(center+Vector2.right*Screen.width*.2f,MouseButton.Left);
            Require(weapon.Striking && !weapon.Casting && weapon.Heading.x>.9f,"town attack starts toward the mouse "+weapon.Heading);
            Press(Key.A);
            float x=body.position.x;
            bool moved=false,trail=false;
            for(int i=0;i<40 && weapon.Striking;i++)
            {
                if(weapon.Sweep>.1f && !trail) { trail=weapon.GetComponent<LineRenderer>().enabled;if(trail) yield return Shot("town_attack"); }
                yield return null;
                moved|=body.position.x<x-.05f;
            }
            Press();
            Require(moved && trail && swings==1,"moves while attacking, one swing");
            yield return Frames(60);
            Require(skills.WeaponSkillReady && skills.WeaponSkill.Data==weapon.Equipped.uniqueAbility,"town weapon skill ready");
            yield return Click(center+Vector2.left*Screen.width*.2f,MouseButton.Right);
            Require(!weapon.Casting && weapon.Equipped.id=="iron_sword" && Aura(),"right click starts the unique skill in town");
            yield return Frames(5);
            yield return Shot("town_skill");
            float left=skills.WeaponSkill.Remaining;
            Require(left>0 && swings==1 && !weapon.TrySkill(Vector2.right,Time.time) && TextHas("신속\n"),"town cooldown "+left);
            yield return Until(()=>!Aura(),400,"skill effect ends");
            Require(skills.WeaponSkill.Remaining<left && hits==0 && units.All(u=>u && u.Current==u.Maximum) && skills.Slots.Used==0,"no damage in town");
            yield return Frames(60);
            // 화면 버튼을 누른 클릭은 공격이 되지 않는다.
            yield return Click(ScreenOf(Find("성장")),MouseButton.Left);
            yield return Frames(3);
            Require(town.Opened && !weapon.Striking,"HUD button opens growth without attacking");
            town.Close();
            yield return Frames(3);
            Require(!weapon.Striking && Time.timeScale==1,"closing a window does not attack");
            pointer=default;
        }

        // ---------------------------------------------------------------- 몬스터 체력과 상자 외형

        static IEnumerator Enemy()
        {
            var balance=DungeonDifficultyData.Load();
            var real=balance.healthMultiplier;
            Require(real.SequenceEqual(new float[]{7.5f,25,50,50,50}),"health multipliers");
            var sprites=new HashSet<Sprite>();
            foreach(var (floor,stage,type,first) in new[]{(1,1,RoomType.Combat,7.5f),(2,2,RoomType.Elite,25f),(1,3,RoomType.MiniBoss,50f),(3,5,RoomType.Boss,50f),(5,5,RoomType.Boss,50f)})
            {
                int seed=300;
                while(!StageGenerator.Generate(m.trial,seed,floor,stage).Rooms.Any(r=>r.Type==type)) seed++;
                var seen=new List<(float health,float attack,float speed,float defense)>[2];
                for(int pass=0;pass<2;pass++)
                {
                    balance.healthMultiplier=pass==0?new float[]{1,1,1,1,1}:real;
                    Restart(seed,floor,stage);
                    yield return Frames(3);
                    var room=m.Run.Stage.Rooms.First(r=>r.Type==type);
                    Place(Origin(room)+Vector2.one*.5f);
                    yield return Until(()=>room.State==RoomState.InCombat && Enemies().Length>0 && m.Current.Spawner.Remaining==Enemies().Length,120,"fight "+type);
                    m.player.enabled=false;
                    var units=Enemies().OrderBy(e=>e.transform.GetEntityId().GetHashCode()).ToArray();
                    if(units.Any(e=>e.Health.Current!=e.Health.Maximum || e.Health.Maximum!=e.Data.maxHealth)) throw new Exception("current health");
                    seen[pass]=units.Select(e=>(e.Data.maxHealth,e.Data.attackPower,e.Data.moveSpeed,e.Data.defense)).OrderBy(v=>v.attackPower).ThenBy(v=>v.moveSpeed).ThenBy(v=>v.defense).ThenBy(v=>v.maxHealth).ToList();
                    m.player.enabled=true;
                    if(pass==1)
                    {
                        for(int i=0;i<300 && !room.Cleared;i++) { Slay();yield return null; }
                        yield return Settle();
                        if(!m.Current.ChestMarker) { NewChest(room);Call(m.Current,"RestoreChest"); }
                        var sprite=m.Current.ChestMarker.GetComponent<SpriteRenderer>().sprite;
                        Require(sprite==m.economyData.ChestSprite(type),"chest art "+type+" "+sprite.name);
                        sprites.Add(sprite);
                        yield return Shot("chest_"+type+floor,5,(Vector2)m.Current.ChestMarker.position);
                    }
                }
                var ratios=seen[0].Zip(seen[1],(a,b)=>b.health/a.health).ToArray();
                Require(seen[0].Count==seen[1].Count && ratios.Count(v=>Mathf.Abs(v-first)<.01f)>=1 && ratios.All(v=>Mathf.Abs(v-first)<.01f || type==RoomType.Elite && Mathf.Abs(v-7.5f)<.01f) &&
                    seen[0].Zip(seen[1],(a,b)=>a.attack==b.attack && a.speed==b.speed && a.defense==b.defense).All(v=>v),
                    $"{type} floor {floor} health x {string.Join(" ",ratios)}, attack, defense and speed unchanged");
            }
            Require(sprites.Count==4,"four chest designs");
            balance.healthMultiplier=real;
        }

        // ---------------------------------------------------------------- 무기 고유 스킬

        static IEnumerator WeaponSkills()
        {
            Restart(401,1,1);
            yield return Frames(3);
            Fill(0);
            var weapon=m.player.GetComponent<WeaponController>();
            var first=m.player.WeaponSkill;
            Require(first!=null && first.Slot==-1 && m.player.Slots.Used==0,"unique skill stays out of shared slots");
            Set(first,"Remaining",0f);
            var center=new Vector2(Screen.width,Screen.height)*.5f;
            yield return Click(center+Vector2.up*Screen.height*.3f,MouseButton.Right);
            yield return Until(()=>Aura(),4,"casts without a target");
            yield return Frames(2);
            Require(first.Remaining>11 && TextHas("신속\n지속 ") && TextHas("쿨타임 "),"duration and cooldown on HUD "+first.Remaining);
            float left=first.Remaining;
            yield return Frames(380);
            yield return Click(center+Vector2.up*Screen.height*.3f,MouseButton.Right);
            yield return Frames(30);
            Require(first.Remaining<left && !weapon.Casting && !Aura(),"no reuse during cooldown");

            var room=m.Run.Stage.Rooms.First(r=>r.Type is RoomType.Combat or RoomType.Elite);
            Place(Origin(room)+Vector2.one*.5f);
            yield return Until(()=>Enemies().Length>0,60,"skill targets");
            var target=Enemies()[0];
            foreach(var e in Enemies()) e.GetComponent<EnemyAI>().enabled=false;
            Place((Vector2)target.transform.position+Vector2.left*3f);
            yield return Frames(3);
            m.Hero.RestoreFull();
            Set(first,"Remaining",0f);
            Vector2 toward=((Vector2)target.transform.position-m.Body.position).normalized;
            Require(weapon.TrySkill(toward,Time.time),"skill in combat");
            yield return Frames(4);
            yield return Shot("weapon_skill");

            // 휘두르며 쓰는 기존 방식의 고유 스킬도 그대로 동작한다.
            // 다른 고유 스킬을 가진 무기로 바꾸면 즉시 그 스킬로 바뀌고, 대기시간은 무기마다 따로 흐른다.
            var other=Object.Instantiate(weapon.Equipped);
            other.uniqueAbility=skills.First(s=>s.execution==SkillExecution.Projectile);
            var old=weapon.Equipped;
            Set(weapon,"InTown",true);
            Call(weapon,"SetWeapon",other);
            Set(weapon,"InTown",false);
            var second=m.player.WeaponSkill;
            Require(second!=null && second!=first && second.Data==other.uniqueAbility && !first.Active,"weapon change swaps the skill");
            left=first.Remaining;
            yield return Frames(30);
            Set(second,"Remaining",0f);
            Require(m.player.WeaponSkillReady && weapon.TrySkill(Vector2.up,Time.time+5),"second weapon skill");
            yield return Until(()=>second.Remaining>0,40,"projectile skill fires");
            Set(weapon,"InTown",true);
            Call(weapon,"SetWeapon",old);
            Set(weapon,"InTown",false);
            Require(m.player.WeaponSkill==first && first.Remaining>0 && first.Remaining<left,"cooldown kept per weapon "+first.Remaining);
            pointer=default;
        }

        // ---------------------------------------------------------------- 지도 이동

        static IEnumerator Atlas()
        {
            int seed=420;
            while(StageGenerator.Generate(m.trial,seed,1,1).Entrance.Links.All(r=>r.Type!=RoomType.Combat)) seed++;
            Restart(seed,1,1);
            yield return Frames(4);
            var stage=m.Run.Stage;
            var home=stage.Entrance;
            var fight=home.Links.First(r=>r.Type==RoomType.Combat);
            var weapon=m.player.GetComponent<WeaponController>();
            var window=Object.FindAnyObjectByType<MapWindow>();
            Vector2 Spot(RoomRuntimeData r)=>RectTransformUtility.WorldToScreenPoint(null,window.Map.rectTransform.TransformPoint(window.Map.Spot(r)));
            pointer=new MouseState{position=new Vector2(3,3)};
            yield return Tap(Key.M);
            Require(window.Open && !m.CanTeleport(fight) && !m.CanTeleport(home),"M opens the map");
            yield return Tap(Spot(fight));
            Require(window.Open && m.Current.Room==home && window.Notice.Contains("방문한 방") && !weapon.Striking,"unvisited room refused");
            yield return Tap(Key.M);
            Require(!window.Open,"M closes the map");
            yield return Walk(Origin(fight)+Vector2.one*.5f,()=>fight.State==RoomState.InCombat);
            yield return Frames(10);
            yield return Tap(Key.M);
            Require(!window.Open && window.Notice.Contains("전투 중") && !m.Teleport(home) && m.Current.Room==fight,"no map in combat");
            for(int i=0;i<300 && !fight.Cleared;i++) { Slay();Track();yield return null; }
            yield return Settle();
            yield return Tap(Key.M);
            Require(window.Open && m.CanTeleport(home) && Time.timeScale==1,"map after combat");
            pointer=new MouseState{position=Spot(home)};
            yield return Frames(3);
            yield return Shot("map");
            yield return Tap(Spot(home));
            yield return Frames(3);
            var cam=(Vector2)Camera.main.transform.position;
            Require(!window.Open && m.Current.Room==home && (m.Body.position-Origin(home)).magnitude<3 && OnFloor(m.Body.position) &&
                (cam-m.Body.position).magnitude<1 && !weapon.Striking,"teleports to the visited room, camera follows");
            yield return Frames(20);
            Require(m.Current.Room==home,"stays in the target room");
            yield return Walk(Origin(home)+Vector2.right*3.5f);
            // 전부 방문한 뒤 모든 방으로 이동해 도착 지점이 바닥이고 몬스터가 다시 나오지 않는지 확인한다.
            foreach(var r in stage.Rooms) Set(r,"State",RoomState.Cleared);
            foreach(var r in stage.Rooms.Where(r=>r!=home).Append(home))
            {
                yield return Frames(2);
                if(!m.Teleport(r)) throw new Exception("teleport "+r.Type);
                yield return Frames(6);
                if(m.Current.Room!=r || !OnFloor(m.Body.position) || Enemies().Length>0 ||
                    Physics2D.OverlapCircleAll(m.Body.position,.38f).Any(h=>!h.isTrigger && h.attachedRigidbody!=m.Body)) throw new Exception("arrival "+r.Type);
                yield return Settle();
            }
            yield return Tap(Key.M);
            yield return Shot("map_all");
            yield return Tap(Key.V);
            Require(!window.Open && !bag.Hidden,"bag closes the map");
            yield return Tap(Key.V);
            Debug.Log("WORLD OK teleport to every room");
        }

        // ---------------------------------------------------------------- 마을

        static IEnumerator TownStage()
        {
            var town=Object.FindAnyObjectByType<TownController>();
            var size=town.DistrictBounds.size;
            Require(Mathf.Abs(size.x-95.5f)<.1f && Mathf.Abs(size.y-53.8f)<.1f,"town doubled "+size);
            Require(town.district.transform.lossyScale==Vector3.one,"town keeps pixel density");
            var ground=typeof(TownController).GetMethod("Ground",Any);
            var watch=System.Diagnostics.Stopwatch.StartNew();
            Object.Destroy((Sprite)ground.Invoke(town,new[]{Activator.CreateInstance(ground.GetParameters()[0].ParameterType),Call(town,"PlanRoads"),35f}));
            Debug.Log($"WORLD OK town ground {watch.ElapsedMilliseconds} ms");
            yield return Shot("town_map",27.2f,Vector2.zero);
            yield return Shot("town_plaza");
            var body=town.player.GetComponent<Rigidbody2D>();
            foreach(var f in town.facilities.Where(f=>f.onMap))
            {
                body.position=f.Point;
                town.player.transform.position=f.Point;
                yield return Frames(30);
                Require(town.Nearest==f && (body.position-f.Point).magnitude<.3f,"town facility "+f.kind+" "+f.Point);
                yield return Shot("town_"+f.kind);
            }
            yield return Tap(Key.V);
            Require(TextHas("Lv. "+Campaign.Record.level) && !TextHas("미궁 Lv.") && !TextHas("EXP"),"town shows permanent level only");
            yield return Shot("bag_town");
            yield return Tap(Key.V);
            yield return TownFight(town);
        }

        // ---------------------------------------------------------------- 미궁 도구

        static LabyrinthManager m;
        static InventoryDebugPanel bag;
        static float longest;
        static Vector2 before;

        static void Restart(int seed,int floor,int stage)
        {
            m.fixedSeed=true;
            m.seed=seed;
            if(!(bool)Call(m,"StartAt",LabyrinthKind.TrialLabyrinth,floor,stage)) throw new Exception("start "+floor+"-"+stage);
        }
        static Vector2 Origin(RoomRuntimeData room)=>m.GetComponentsInChildren<RoomController>().Single(x=>x.Room==room).transform.position;
        static Vector2 StageOrigin()=>Origin(m.Run.Stage.Entrance)-m.Run.Stage.Entrance.Center;
        static Vector2Int ToCell(Vector2 world)=>Vector2Int.FloorToInt(world-StageOrigin());
        static bool Floor(Vector2Int cell)
        {
            foreach(var room in m.Run.Stage.Rooms) if(room.Cave.Walk(cell-room.Center+room.Grid/2)) return true;
            return false;
        }
        static bool OnFloor(Vector2 world)=>Floor(ToCell(world));
        static EnemyController[] Enemies()=>Object.FindObjectsByType<EnemyController>().Where(e=>!e.Health.IsDead).ToArray();
        static void Slay()
        {
            // 소환이 끝나는 순서대로 쓰러지므로, 먼저 잡은 몬스터의 레벨업 창이 남은 소환을 멈춰 둘 수 있다.
            if(m.Rewards.Active && m.Rewards.Current.IsLevel) m.Rewards.Decline();
            foreach(var e in Enemies()) e.Health.TakeDamage(new DamageInfo(null,e.Health,Faction.Player,new TagSet(),1e9f,1,0,1));
        }
        static void Place(Vector2 p)
        {
            m.Body.GetComponent<PlayerDodge>().ResetDodge();
            m.Body.linearVelocity=Vector2.zero;
            m.Body.position=p;
            m.Body.transform.position=p;
            Physics2D.SyncTransforms();
            before=p;
        }
        static void Track()
        {
            longest=Mathf.Max(longest,(m.Body.position-before).magnitude);
            before=m.Body.position;
            m.Hero.RestoreFull();
        }
        // 레벨업 창은 포기로 닫아 이동을 계속한다. 선택지 자체는 LevelUps에서 따로 검사한다.
        static IEnumerator Settle()
        {
            for(int i=0;i<40;i++)
            {
                if(m.Rewards.Active) { if(m.Rewards.Current.IsLevel) m.Rewards.Decline(); else m.Rewards.Close(); }
                else if(m.Run.Economy.Waiting==0 && i>4) yield break;
                yield return null;
            }
            throw new Exception("rewards never settle");
        }
        // 키보드 입력만으로 걷는다. 좌표를 직접 바꾸지 않는다.
        static IEnumerator Walk(Vector2 goal,Func<bool> until=null)
        {
            var end=ToCell(goal);
            var from=Search(ToCell(m.Body.position),end,Floor);
            if(!from.ContainsKey(end)) throw new Exception("no path "+m.Body.position+" -> "+goal);
            var path=new List<Vector2Int>();
            for(var p=end;from[p]!=p;p=from[p]) path.Add(p);
            path.Reverse();
            var origin=StageOrigin();
            before=m.Body.position;
            foreach(var step in path)
            {
                var target=origin+step+Vector2.one*.5f;
                int wait=0;
                while(true)
                {
                    Track();
                    if(until!=null && until()) { Press();yield break; }
                    var d=target-m.Body.position;
                    if(d.magnitude<.22f) break;
                    if(wait++>240) throw new Exception($"stuck at {m.Body.position} toward {target}, room {m.Current.Room.Cell} {m.Current.Room.State}, time {Time.timeScale}, reward {m.Rewards.Active}");
                    var keys=new List<Key>();
                    if(d.x>.1f) keys.Add(Key.D); else if(d.x<-.1f) keys.Add(Key.A);
                    if(d.y>.1f) keys.Add(Key.W); else if(d.y<-.1f) keys.Add(Key.S);
                    Press(keys.ToArray());
                    yield return null;
                }
            }
            Press();
            yield return Frames(3);
        }

        // ---------------------------------------------------------------- 가방

        static Vector2 ScreenOf(Component c)
        {
            var r=(RectTransform)c.transform;
            return RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));
        }
        static IEnumerator Tap(Vector2 at)
        {
            pointer=new MouseState{position=at};
            yield return Frames(2);
            pointer=new MouseState{position=at}.WithButton(MouseButton.Left);
            yield return Frames(2);
            pointer=new MouseState{position=at};
            yield return Frames(2);
        }
        static IEnumerator Drag(Vector2 from,Vector2 to,float hold)
        {
            pointer=new MouseState{position=from};
            yield return Frames(2);
            pointer=pointer.WithButton(MouseButton.Left);
            float press=Time.unscaledTime;
            // 누른 순간이 시작 위치에서 처리된 뒤에 움직인다.
            do yield return null; while(Time.unscaledTime-press<hold);
            for(int i=1;i<=8;i++)
            {
                pointer=new MouseState{position=Vector2.Lerp(from,to,i/8f)}.WithButton(MouseButton.Left);
                yield return null;
            }
            yield return Frames(2);
            pointer=new MouseState{position=to};
            yield return Frames(3);
        }
        // 장착 칸 수와 전체 칸 수. 규칙이 바뀌면 검사도 실패하도록 숫자로 적는다.
        const int Worn=15, All=25;
        static CommonSkillData[] skills;
        static RelicData[] relics;
        static void Fill(int count,bool mixed=true)
        {
            m.player.Slots.GetType();
            for(int i=0;i<All;i++) m.player.Unequip(i);
            skills??=AssetDatabase.FindAssets("t:CommonSkillData",new[]{"Assets/_Game/ScriptableObjects/Skills"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<CommonSkillData>(AssetDatabase.GUIDToAssetPath(g))).Where(s=>s.isCooldownDefined).ToArray();
            relics??=AssetDatabase.FindAssets("t:RelicData",new[]{"Assets/_Game/ScriptableObjects/Relics"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<RelicData>(AssetDatabase.GUIDToAssetPath(g))).Where(r=>r.rarity!=RelicRarity.Special).ToArray();
            for(int i=0;i<count;i++)
                if(m.player.Equip(!mixed || i%2==0 || i/2>=relics.Length?skills[i%skills.Length]:relics[i/2])<0) throw new Exception("fill "+i);
        }

        static IEnumerator Inventory()
        {
            Restart(11,1,1);
            yield return Frames(4);
            var slots=m.player.Slots;
            var view=Object.FindAnyObjectByType<InventoryBagView>();
            RectTransform popup=Read<RectTransform>(view,"popup");
            Require(slots.Capacity==All && SharedSlots.EquippedCapacity==Worn && SharedSlots.StorageCapacity==10,"15 + 10 slots");
            Fill(0);
            for(int i=0;i<All;i++) if(m.player.Equip(skills[0])!=i) throw new Exception("duplicate skill "+i);
            Require(slots.Free==0 && m.player.Equip(skills[0])<0 && slots.EquippedUsed==Worn,"25 duplicate skills, equipped first, 26th refused");
            Fill(0);
            Require(m.player.Equip(relics[0])==0 && slots.Move(0,20) && m.player.Equip(relics[0])<0,"relic duplicate refused even from storage");
            Fill(Worn);
            yield return Tap(Key.V);
            Require(!bag.Hidden && Time.timeScale==0 && !popup.gameObject.activeSelf,"V opens, no popup");
            Require(view.slots.Length==All && view.slots.All(s=>s.isActiveAndEnabled),"25 visible slots");
            pointer=new MouseState{position=ScreenOf(view.slots[0])};
            yield return Frames(6);
            Require(!popup.gameObject.activeSelf,"hover shows nothing");
            var rows=view.slots.Select(s=>((RectTransform)s.transform).anchoredPosition).ToArray();
            Require(rows[0].y==rows[4].y && rows[4].y>rows[5].y && rows[10].y==rows[14].y && rows[10].y-rows[15].y>rows[0].y-rows[5].y+20 && rows[15].y==rows[19].y && rows[20].y==rows[24].y,"15 equipped in three rows, 10 stored below a divider");
            foreach(int i in new[]{0,1,4,5,10,14})
            {
                yield return Tap(ScreenOf(view.slots[i]));
                Require(popup.gameObject.activeSelf,"popup slot "+i);
                Rect Box(RectTransform r) { var c=new Vector3[4];r.GetWorldCorners(c);return new Rect(c[0],c[2]-c[0]); }
                var card=Box(popup);
                Require(!card.Overlaps(Box((RectTransform)view.slots[i].transform)) && card.xMin>=0 && card.yMin>=0 && card.xMax<=Screen.width+1 && card.yMax<=Screen.height+1,
                    $"popup {i} beside slot and on screen {card} / {Screen.width}x{Screen.height}");
                if(i<2) yield return Shot("popup"+i);
            }
            yield return Tap(ScreenOf(view.slots[14]));
            Require(!popup.gameObject.activeSelf,"same slot toggles popup");
            yield return Tap(ScreenOf(view.weapon));
            Require(popup.gameObject.activeSelf && TextHas("고유 스킬"),"weapon popup");
            yield return Shot("popup_weapon");
            yield return Tap(ScreenOf(view.slots[17]));
            Require(!popup.gameObject.activeSelf,"empty slot closes popup");
            yield return Tap(ScreenOf(view.slots[0]));
            yield return Tap(Key.Escape);
            Require(!popup.gameObject.activeSelf && !bag.Hidden,"ESC closes popup first");

            var first=slots[0];
            var second=slots[2];
            Set(first.Skill,"Remaining",7.5f);
            yield return Drag(ScreenOf(view.slots[0]),ScreenOf(view.slots[2]),.35f);
            Require(slots[2]==first && slots[0]==second && first.Skill.Remaining==7.5f,"long drag swaps, cooldown kept");
            yield return Drag(ScreenOf(view.slots[2]),ScreenOf(view.slots[20]),.35f);
            Require(slots[20]==first && slots[2]==null,"drag to storage");
            yield return Shot("bag_drag");
            yield return Drag(ScreenOf(view.slots[20]),new Vector2(3,3),.35f);
            Require(slots[20]==first,"drop outside cancels");
            yield return Drag(ScreenOf(view.slots[20]),ScreenOf(view.slots[2]),0);
            Require(slots[20]==first,"short drag does not move");

            // 휴지통: 끌어다 놓으면 확인하고, 취소하면 그대로, 확인하면 고른 것 하나만 지운다.
            var bin=Read<Image>(view,"trash");
            int[] Count()=>Enumerable.Range(0,TagCounter.Kinds).Select(k=>m.player.Synergies.Tags.Count(k)).ToArray();
            Fill(0);
            for(int i=0;i<3;i++) m.player.Equip(skills[0]);
            var twins=new[]{slots[0],slots[1],slots[2]};
            var tags=Count();
            yield return Drag(ScreenOf(view.slots[1]),ScreenOf(bin),.35f);
            Require(view.Confirming && TextHas(skills[0].displayName+"\n이 아이템을 삭제하시겠습니까?") && slots[1]==twins[1],"trash asks first");
            yield return Shot("trash");
            Click("취소");
            yield return Frames(2);
            Require(!view.Confirming && slots[1]==twins[1] && tags.SequenceEqual(Count()),"trash cancel keeps the item in place");
            yield return Drag(ScreenOf(view.slots[1]),ScreenOf(bin),.35f);
            Click("확인");
            yield return Frames(2);
            Require(slots[1]==null && slots[0]==twins[0] && slots[2]==twins[2] && !twins[1].Skill.Active && tags.SequenceEqual(Count()),"trash removes only the chosen duplicate, others keep the tags");
            m.player.Unequip(2);
            yield return Drag(ScreenOf(view.slots[0]),ScreenOf(bin),.35f);
            Click("확인");
            yield return Frames(2);
            Require(slots.Used==0 && !tags.SequenceEqual(Count()),"last copy updates synergy tags");
            var clean=m.player.Stats.Final;
            var before=(clean.maxHealth,clean.attackPower,clean.defense,clean.criticalChance,clean.moveSpeed,clean.attackSpeed,clean.criticalMultiplier,clean.cooldownReduction);
            var charm=relics.First(r=>r.effects.Any(e=>e.trigger==RelicTrigger.Always));
            int at=m.player.Equip(charm);
            var worn=slots[at];
            yield return Frames(2);
            yield return Drag(ScreenOf(view.slots[at]),ScreenOf(bin),.35f);
            Click("확인");
            yield return Frames(2);
            clean=m.player.Stats.Final;
            Require(slots[at]==null && !worn.Relic.Active && before==(clean.maxHealth,clean.attackPower,clean.defense,clean.criticalChance,clean.moveSpeed,clean.attackSpeed,clean.criticalMultiplier,clean.cooldownReduction) &&
                m.player.CanAcquire(charm,ItemSource.General),"trashed relic loses its effect and ownership");
            m.player.Equip(skills[1]);
            m.player.Equip(skills[0]);
            slots.Move(1,16);
            yield return Frames(2);
            yield return Drag(ScreenOf(view.slots[16]),ScreenOf(bin),.35f);
            Click("확인");
            yield return Frames(2);
            Require(slots[16]==null && slots.Used==1,"trash works for storage");
            Fill(Worn);
            first=slots[0];
            slots.Move(0,20);
            yield return Frames(2);

            yield return Tap(Key.Delete);
            Require(!view.Confirming,"delete without selection ignored");
            var found=Campaign.Record.discoveries.Sum(d=>d.count);
            yield return Tap(ScreenOf(view.slots[20]));
            yield return Tap(Key.Delete);
            Require(view.Confirming && TextHas(first.Item.displayName+"\n이 아이템을 버리시겠습니까?") && slots[20]==first,"discard asks");
            yield return Shot("discard");
            Click("취소");
            yield return Frames(2);
            Require(!view.Confirming && slots[20]==first,"discard cancel");
            yield return Tap(ScreenOf(view.slots[1]));
            if(!popup.gameObject.activeSelf) yield return Tap(ScreenOf(view.slots[1]));
            var relic=slots[1];
            int gold=m.Run.Gold;
            yield return Tap(Key.Delete);
            Click("확인");
            yield return Frames(2);
            Require(slots[1]==null && !relic.Relic.Active && m.Run.Gold==gold && !popup.gameObject.activeSelf &&
                Campaign.Record.discoveries.Sum(d=>d.count)==found,"discard removes effect, no gold, record kept");
            yield return Tap(ScreenOf(view.weapon));
            yield return Tap(Key.Delete);
            Require(!view.Confirming,"weapon cannot be discarded");
            yield return Tap(Key.Escape);

            // 버리기 키를 바꾸면 새 키만 동작한다.
            Require(InventoryBagView.DiscardKey==Key.Delete,"default discard key");
            foreach(var key in new[]{Key.Backspace,Key.X,Key.G})
            {
                InventoryBagView.NextDiscardKey();
                yield return Tap(ScreenOf(view.slots[4]));
                yield return Tap(Key.Delete);
                bool old=view.Confirming;
                yield return Tap(key);
                Require(!old && view.Confirming && InventoryBagView.DiscardKey==key && slots[4]!=null,"discard key "+key);
                yield return Tap(Key.Escape);
                Require(!view.Confirming && !bag.Hidden,"ESC cancels discard");
                yield return Tap(Key.Escape);
            }
            InventoryBagView.NextDiscardKey();

            // 표시 능력치와 실제 전투 능력치를 비교한다.
            Fill(All);
            yield return Frames(3);
            var stats=m.player.Stats;
            var final=stats.Final;
            var lines=Read<Text>(view,"values").text.Split('\n');
            var weapon=m.player.GetComponent<WeaponController>().Equipped;
            Require(lines[0]==final.TotalAttack(weapon.attackPower).ToString("0.##") && lines[1]==m.Hero.EffectiveDefense.ToString("0.##") &&
                lines[3]==(final.criticalChance*100).ToString("0.#")+"%" && lines.Length==6,"live stats "+string.Join(" | ",lines));
            Require(TextHas("미궁 Lv. 1") && TextHas("EXP"),"run level and experience");
            int active=m.player.Synergies.Active.Count();
            Require(TextHas(active>0?"활성 시너지   "+active:"활성 시너지 없음"),"active synergies "+active);
            yield return Shot("bag_full");
            // 보관 아이템은 시너지 태그에 들어가지 않는다.
            var synergy=m.player.Synergies;
            int[] Tags()=>Enumerable.Range(0,TagCounter.Kinds).Select(k=>synergy.Tags.Count(k)).ToArray();
            var full=Tags();
            for(int i=Worn;i<All;i++) m.player.Unequip(i);
            Require(full.SequenceEqual(Tags()),"storage gives no tags");
            yield return Tap(Key.Escape);
            Require(bag.Hidden && Time.timeScale==1,"ESC closes bag");
        }

        // ---------------------------------------------------------------- 테마와 화면

        static IEnumerator Themes()
        {
            var seen=new HashSet<string>();
            var watch=new System.Diagnostics.Stopwatch();
            double worst=0;
            for(int seed=1;seed<60 && seen.Count<11;seed++) for(int floor=1;floor<=5 && seen.Count<11;floor++)
            {
                var theme=DungeonThemeData.Draw(seed)[floor-1];
                if(!seen.Add(theme.id)) continue;
                watch.Restart();
                Restart(seed,floor,2);
                worst=Math.Max(worst,watch.Elapsed.TotalMilliseconds);
                yield return Frames(3);
                Require(Object.FindObjectsByType<EnvironmentZone>().Length==0,"no hazards "+theme.id);
                yield return Settle();
                yield return Shot("cave_"+theme.id,11);
                if(seen.Count==1)
                {
                    var rooms=m.Run.Stage.Rooms.Select(r=>Origin(r)).ToArray();
                    var low=rooms.Aggregate(Vector2.Min);
                    var high=rooms.Aggregate(Vector2.Max);
                    yield return Shot("stage",Mathf.Max((high.y-low.y)/2+20,((high.x-low.x)/2+28)*9/16),(low+high)/2);
                    yield return Shot("hud");
                }
            }
            Require(seen.Count==11,"11 themes drawn");
            Debug.Log($"WORLD OK stage build worst {worst:0} ms");
        }

        // ---------------------------------------------------------------- 걸어서 한 스테이지

        static IEnumerator Walkthrough()
        {
            Restart(21,1,1);
            yield return Frames(4);
            Fill(3);
            longest=0;
            var stage=m.Run.Stage;
            var order=stage.Rooms.Where(r=>r!=stage.Destination).OrderBy(r=>r.Distance).ToList();
            order.Add(stage.Destination);
            int fights=0,locks=0;
            foreach(var room in order)
            {
                int guard=0;
                while(m.Current.Room!=room || !room.Cleared && room.Combat)
                {
                    if(guard++>20) throw new Exception("room "+room.Cell+" "+room.Type);
                    yield return Walk(Origin(room)+Vector2.one*.5f,()=>m.Current.Room.State==RoomState.InCombat);
                    if(m.Current.Room.State!=RoomState.InCombat) continue;
                    // 플레이어가 충분히 들어온 뒤에만 문이 닫힌다.
                    fights++;
                    var here=m.Current;
                    var local=m.Body.position-(Vector2)here.transform.position;
                    var half=here.Room.Cave.half;
                    if(half.x-Mathf.Abs(local.x)<2 || half.y-Mathf.Abs(local.y)<2) throw new Exception("locked too early "+local);
                    foreach(var door in here.doors.Where(d=>d.isActiveAndEnabled))
                    {
                        if(door.Open || !door.barrier.enabled || !door.tile.enabled) throw new Exception("door open in combat");
                        locks++;
                    }
                    yield return Frames(20);
                    foreach(var e in Enemies()) if(!OnFloor(e.transform.position)) throw new Exception("enemy in wall");
                    if(fights==1) yield return Shot("combat");
                    for(int i=0;i<200 && !here.Room.Cleared;i++) { Slay();Track();yield return null; }
                    if(!here.Room.Cleared) throw new Exception("not cleared "+here.Room.Type);
                    yield return Settle();
                    if(here.doors.Any(d=>d.isActiveAndEnabled && !d.Open)) throw new Exception("door stays locked");
                }
            }
            Require(stage.Rooms.All(r=>r.Visited),$"walked all {stage.Rooms.Count} rooms by keyboard, {fights} fights, {locks} locked doors");
            Require(longest<.6f,"no teleport, longest frame step "+longest);
            var cam=(Vector2)Camera.main.transform.position;
            Require((cam-m.Body.position).magnitude<6,"camera follows");
            yield return Shot("minimap_full");
            // 정리한 방에 다시 들어가도 몬스터가 생기지 않는다.
            var old=order.First(r=>r.Combat);
            yield return Walk(Origin(old)+Vector2.one*.5f);
            Require(m.Current.Room==old && Enemies().Length==0 && old.Cleared,"cleared room re-entry");
            yield return Walk(Origin(stage.Destination)+Vector2.one*.5f);
            Require(m.InsideExit,"exit portal reachable");
            yield return Tap(Key.E);
            yield return Arrive(m.Run,1,1);
            Require(m.Run.StageNumber==2 && m.Current.Room==m.Run.Stage.Entrance && Time.timeScale==1,"stage portal");
        }

        // ---------------------------------------------------------------- 벽과 대시, 몬스터 길찾기

        static IEnumerator Collisions()
        {
            var rng=new System.Random(5);
            int dashes=0,frames=0;
            foreach(int stage in new[]{1,3,5})
            {
                Restart(31+stage,stage,stage);
                yield return Frames(3);
                foreach(var r in m.Run.Stage.Rooms) Set(r,"State",RoomState.Cleared);
                foreach(var room in m.Run.Stage.Rooms)
                {
                    var edges=new List<Vector2>();
                    for(int y=2;y<room.Cave.H-2;y++) for(int x=2;x<room.Cave.W-2;x++)
                        if(room.Cave.open[x,y] && !(room.Cave.open[x+1,y] && room.Cave.open[x-1,y] && room.Cave.open[x,y+1] && room.Cave.open[x,y-1]))
                            edges.Add(Origin(room)+room.Cave.Center(x,y));
                    for(int n=0;n<14;n++)
                    {
                        Place(edges[rng.Next(edges.Count)]);
                        float a=(float)rng.NextDouble()*6.28f;
                        m.Body.GetComponent<PlayerDodge>().TryStart(new Vector2(Mathf.Cos(a),Mathf.Sin(a)));
                        dashes++;
                        for(int i=0;i<16;i++)
                        {
                            yield return null;
                            frames++;
                            m.Hero.RestoreFull();
                            if(!OnFloor(m.Body.position)) throw new Exception($"dash through wall at {m.Body.position} in {room.Cell}");
                        }
                        yield return null;
                    }
                }
            }
            Require(dashes>200,$"{dashes} dashes never leave the floor, {frames} frames");

            int chased=0,reached=0;
            for(int seed=40;seed<46;seed++)
            {
                Restart(seed,1,2);
                yield return Frames(3);
                var room=m.Run.Stage.Rooms.FirstOrDefault(r=>r.Type is RoomType.Combat or RoomType.Elite);
                if(room==null) continue;
                Place(Origin(room)+Vector2.one*.5f);
                yield return Frames(20);
                if(m.Current.Room!=room) throw new Exception("threshold missed");
                // 몬스터와 가장 먼 바닥에서 기다리며 모두가 접근하는지 본다.
                var units=Enemies();
                var spots=new List<Vector2>();
                for(int y=0;y<room.Cave.H;y++) for(int x=0;x<room.Cave.W;x++)
                    if(room.Cave.Clear(new Vector2Int(x,y),1)) spots.Add(Origin(room)+room.Cave.Center(x,y));
                var spot=spots.OrderByDescending(p=>units.Min(u=>((Vector2)u.transform.position-p).sqrMagnitude)).First();
                Place(spot);
                m.player.enabled=false;
                var near=units.Select(_=>float.MaxValue).ToArray();
                for(int i=0;i<1500 && near.Any(d=>d>4);i++)
                {
                    m.Hero.RestoreFull();
                    Place(spot);
                    yield return null;
                    for(int u=0;u<units.Length;u++)
                    {
                        if(!units[u] || units[u].Health.IsDead) { near[u]=0;continue; }
                        if(!OnFloor(units[u].transform.position)) throw new Exception("enemy left floor "+units[u].name);
                        near[u]=Mathf.Min(near[u],((Vector2)units[u].transform.position-spot).magnitude-units[u].Data.attackRange);
                    }
                }
                m.player.enabled=true;
                chased+=units.Length;
                reached+=near.Count(d=>d<=4);
                for(int u=0;u<units.Length;u++) if(near[u]>4) Debug.Log($"WORLD FAR {units[u].Data.name} {near[u]} at {units[u].transform.position} spot {spot} seed {seed}");
            }
            Require(reached==chased && chased>0,$"enemies reach the player {reached}/{chased}");
        }

        // ---------------------------------------------------------------- 상자

        static RewardOffer NewChest(RoomRuntimeData room)
        {
            var offer=(RewardOffer)Activator.CreateInstance(typeof(RewardOffer),Any,null,
                new object[]{ItemSource.Chest,m.economyData.Chest(room.Type),"시험 상자",0},null);
            Set(room,"Chest",offer);
            return offer;
        }

        static IEnumerator Chests()
        {
            int placed=0;
            for(int seed=60;seed<66;seed++) for(int stage=1;stage<=5;stage+=2)
            {
                Restart(seed,1+seed%5,stage);
                yield return Frames(2);
                foreach(var c in m.GetComponentsInChildren<RoomController>())
                {
                    var args=new object[]{Vector2.zero};
                    if(!(bool)c.GetType().GetMethod("FindChestSpot",Any).Invoke(c,args)) throw new Exception("no chest spot "+c.Room.Type);
                    var spot=(Vector2)args[0];
                    var hits=Physics2D.OverlapCircleAll(spot,.85f).Where(h=>!h.isTrigger).ToArray();
                    if(hits.Length>0 || !c.Room.Cave.Clear(c.Room.Cave.Cell(spot-(Vector2)c.transform.position),1) ||
                        (spot-(Vector2)c.spawnPoint.position).magnitude<2) throw new Exception("chest overlap "+c.Room.Type+" "+hits.Length);
                    placed++;
                }
            }
            Require(placed>80,placed+" chest positions clear of walls, portal, units");
            Restart(70,1,1);
            yield return Frames(3);
            var room=m.Run.Stage.Rooms.First(r=>r.Type==RoomType.Combat || r.Type==RoomType.Elite);
            Place(Origin(room)+Vector2.one*.5f);
            yield return Frames(10);
            for(int i=0;i<200 && !room.Cleared;i++) { Slay();yield return null; }
            yield return Settle();
            var here=m.Current;
            if(!here.ChestMarker) { NewChest(room);Call(here,"RestoreChest"); }
            var marker=here.ChestMarker;
            Call(here,"RestoreChest");
            Require(marker && here.ChestMarker==marker && here.GetComponentsInChildren<Transform>().Count(t=>t.name=="Relic Chest")==1,"one chest only");
            yield return Walk(marker.position);
            Require(here.NearChest,"chest reachable on foot");
            yield return Shot("chest");
            yield return Tap(Key.E);
            Require(m.Rewards.Active,"chest opens");
            yield return Tap(Key.Escape);
            Require(!m.Rewards.Active && Time.timeScale==1 && here.ChestMarker,"chest closes, unclaimed relics stay");
            Fill(0);
            yield return Tap(Key.E);
            Click("전부 수령");
            yield return Frames(3);
            Require(!m.Rewards.Active && bag.Hidden && Time.timeScale==1 && here.Room.Chest.Complete && !here.ChestMarker &&
                m.player.Slots.EquippedUsed==here.Room.Chest.Items.Count,"empty slots take every relic without opening the bag");
            yield return Tap(Key.E);
            Require(!m.Rewards.Active,"settled chest cannot be opened again");
        }

        // ---------------------------------------------------------------- 레벨업 선택지

        static IEnumerator Raise()
        {
            var economy=m.Run.Economy;
            Read<Queue<int>>(economy,"levels").Enqueue(economy.Level+1);
            Set(economy,"Level",economy.Level+1);
            for(int i=0;i<10 && !m.Rewards.Active;i++) yield return null;
            Require(m.Rewards.Active && m.Rewards.Current.IsLevel && Time.timeScale==0 && m.Rewards.Current.Items.Count==3,"level choice");
        }
        static int Owned(SharedItemData item)=>m.player.Slots.Items().Count(e=>e.Item==item);

        static IEnumerator LevelUps()
        {
            var slots=m.player.Slots;
            Fill(Worn-1);
            yield return Raise();
            m.Rewards.Select(0);
            yield return Frames(2);
            Click("획득");
            yield return Frames(3);
            Require(slots.Used==Worn && slots.EquippedUsed==Worn && bag.Hidden && !m.Rewards.Active && Time.timeScale==1,"acquire into empty slot");

            Fill(All);
            yield return Raise();
            Require(new[]{"획득 포기","기존 아이템과 교환","획득"}.All(n=>Find(n)),"choices");
            m.Rewards.Select(1);
            yield return Frames(2);
            Require(Find("획득").interactable && bag.Hidden && Find("획득 포기").interactable,"full bag forces nothing until the player asks");
            yield return Shot("levelup");
            int records=Campaign.Record.discoveries.Sum(d=>d.count);
            var all=slots.Items().ToArray();
            Click("획득 포기");
            yield return Frames(3);
            Require(!m.Rewards.Active && Time.timeScale==1 && m.Run.Economy.Waiting==0 && slots.Items().SequenceEqual(all) &&
                Campaign.Record.discoveries.Sum(d=>d.count)==records,"give up resumes combat, not counted");
        }

        // ---------------------------------------------------------------- 보스와 포털

        // 화면 전환은 실제 시간으로 진행되므로 프레임 수가 아닌 시간으로 기다린다.
        static IEnumerator Arrive(LabyrinthRunState run,int floor,int stage)
        {
            float start=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup-start<5 && !run.Ended && (run.Floor==floor && run.StageNumber==stage || Read<bool>(m,"travelling"))) yield return null;
            Debug.Log($"WORLD OK transition {Time.realtimeSinceStartup-start:0.00}s");
            start=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup-start<.6f) yield return null;
        }

        static IEnumerator Portals()
        {
            foreach(var (floor,stage,mode) in new[]{(1,3,0),(1,3,1),(2,5,0),(2,5,2),(5,3,2),(5,5,0)})
            {
                Restart(80+floor*10+stage+mode,floor,stage);
                yield return Frames(3);
                Fill(All,false);
                var guardian=m.Run.Stage.Guardian;
                var c=m.GetComponentsInChildren<RoomController>().Single(x=>x.Room==guardian);
                Require(!m.Run.Stage.ExitReady && !c.ExitPortal,"portal closed before boss "+floor+"-"+stage);
                var link=guardian.Links[0];
                var dir=link.Cell-guardian.Cell;
                var half=guardian.Cave.half;
                Place(Origin(guardian)+new Vector2(dir.x*(half.x+1),dir.y*(half.y+1)));
                yield return Frames(3);
                if(m.Current.Room==guardian) throw new Exception("boss starts outside the door");
                yield return Walk(Origin(guardian)+Vector2.one*.5f,()=>guardian.State==RoomState.InCombat);
                Require(guardian.State==RoomState.InCombat && Enemies().Length==1,"boss fight "+guardian.Type);
                if(mode==0) yield return Shot("boss_"+floor+"_"+stage);
                for(int i=0;i<300 && !guardian.Cleared;i++) { Slay();yield return null; }
                yield return Settle();
                Require(guardian.Cleared && c.ExitPortal && m.Run.Stage.ExitReady,"portal after boss "+floor+"-"+stage);
                RewardOffer offer=guardian.Chest;
                if(mode==1)
                {
                    // 상자를 놓지 못한 경우
                    if(c.ChestMarker) Object.Destroy(c.ChestMarker.gameObject);
                    yield return null;
                }
                if(mode==2)
                {
                    // 가방이 가득 찬 채 상자를 열고 받지 않은 경우
                    offer??=NewChest(guardian);
                    if(!c.ChestMarker) Call(c,"RestoreChest");
                    yield return Walk(c.ChestMarker.position);
                    yield return Tap(Key.E);
                    Require(m.Rewards.Active && !m.Rewards.Current.IsLevel,"boss chest opened with full bag");
                    m.Rewards.Close();
                    yield return Frames(3);
                    Require(m.Run.Economy.Pending==offer && !offer.Complete,"chest left unclaimed");
                }
                yield return Walk(c.ExitPortal.transform.position);
                Require(m.InsideExit,"portal reachable");
                bool final=m.Run.Final;
                var run=m.Run;
                yield return Tap(Key.E);
                yield return Arrive(run,floor,stage);
                if(final)
                {
                    Require(run.Ended && run.Cleared,"final boss result without chest");
                    yield return Shot("result");
                    yield break;
                }
                Require(stage==5?run.Floor==floor+1 && run.StageNumber==1:run.StageNumber==stage+1,"portal works, mode "+mode);
                Require(run.Economy.Pending==null && (offer==null || !run.Economy.Available(offer,0)) && m.player.Slots.Used==All,"old chest cannot be claimed later");
            }
        }
    }
}
