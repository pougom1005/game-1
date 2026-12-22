using Labyrinth.Synergy;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public partial class TideGarden : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartGame()
    {
        var game=new GameObject("미궁").AddComponent<TideGarden>();
        DontDestroyOnLoad(game.gameObject);
        var scene=SceneManager.GetActiveScene();
        if(scene.name=="CombatTest") game.StartPractice();
        else if(scene.name=="Town") game.Arrived(scene,LoadSceneMode.Single);
        else game.LoadTown();
    }

    void OnEnable()
    {
        if(actions==null && tuning!=null) actions=new Labyrinth.Combat.PlayerActions(tuning);
        SceneManager.sceneLoaded+=Arrived;
        if(phase==Phase.Town || phase==Phase.Tavern || phase==Phase.Guild)
        {
            if(!square) square=FindAnyObjectByType<TownSquare>();
            if(!square) LoadTown();
        }
    }

    void OnDisable() => SceneManager.sceneLoaded-=Arrived;

    enum Phase { Loading, Town, Tavern, Guild, Explore, Bag, Fight, Pause, Lost, Won }
    Phase phase, pausedFrom;
    bool viewingMap;
    static readonly Vector2 Center = new(480,281);
    enum Breed { Goblin, Kobold, Guardian, Orc }
    [System.Serializable]
    class Monster
    {
        public Vector2 pos;
        public Breed kind;
        public int hp;
        public int bleedTicks;
        public float bleedTimer;
        public Vector2 chargeDir, impulse;
        public float charge;
        public float timer, flash;
        public int Radius => kind == Breed.Guardian ? 32 : kind==Breed.Orc ? 22 : 15;
    }
    [System.Serializable]
    class Shot
    {
        public Vector2 pos, velocity;
        public bool hostile, fireball;
        public int power;
    }

    List<Monster> enemies = new();
    List<Shot> shots = new();
    int[] offer => loot[room].items;
    SynergyCatalog catalog;
    SynergyCatalog Catalog => catalog ? catalog : catalog=Resources.Load<SynergyCatalog>("Synergy/BagSynergies");
    SynergyResult resolved;
    public SynergyResult Synergies => resolved ??= SynergyResolver.Resolve(bag,Catalog);
    string ItemName(int id) => Catalog.items[id].itemName;
    readonly string[] effects = { "탄환 피해 +1", "최대 체력 +3, 첫 장착 시 3 회복", "이동 속도 +20%", "발사 간격 25% 단축", "피격 무적 +0.5초", "돌진 대기 35% 단축", "탄환 피해 +1, 탄속 +30%", "매 전투 시작 시 체력 +2", "돌진 중 사방으로 12발 발사", "16방향으로 탄환 발사", "전방 부채꼴로 7발 발사", "모든 적 탄환 제거", "체력 1 회복", "피해 5배의 탄환 발사", "0.75초간 무적", "적중 시 주변에 피해 6", "모든 시너지 태그에 1씩 추가" };
    int shieldsUsed;
    bool heartUsed;
    bool Has(int id) => System.Array.IndexOf(bag,id)>=0;
    int wave, hp, shield;
    int MaxHp => BaseHp+(Has(1) ? 3 : 0);
    Vector2 player, heading, aim;
    static Vector2 Rotate(Vector2 v, float degrees) => Quaternion.Euler(0, 0, degrees) * v;

    void NextWave()
    {
        battles++;
        wave = Current == Room.Boss ? 6 : Mathf.Min(6,1+battles/2);
        castFlash = 0;
        for(int i=0;i<bag.Length;i++)
            if(IsSkill(bag[i])) timers[bag[i]-FirstSkill] = Interval(i)*.5f;
        phase = Phase.Fight;
        shots.Clear();
        enemies.Clear();
        ResetFighter(.55f);
        shieldsUsed = 0;
        shield = Synergies.Bonus(EffectKind.Shields);
        if (Has(7)) hp = Mathf.Min(MaxHp, hp + 2);
        int count = Current == Room.Boss ? 7 : 3 + wave * 2 + (Current == Room.Elite ? 3 : 0);
        for (int i = 0; i < count; i++)
        {
            Breed type = Current == Room.Boss && i == 0 ? Breed.Guardian :
                i%5==2 ? Breed.Orc : i%3==1 ? Breed.Kobold : Breed.Goblin;
            var offset = Rotate(Vector2.right, 360f * i / count + wave * 23);
            float radius=type==Breed.Guardian ? 32 : type==Breed.Orc ? 22 : 15;
            Vector2 spawn=Constrain(Center+Vector2.Scale(offset,new Vector2(Floor.width-20,Floor.height-20)),radius);
            if (Vector2.Distance(spawn,player)<155) spawn = Vector2.Lerp(spawn,Center,.55f)+(Center-player).normalized*114;
            spawn=Constrain(spawn,radius);
            enemies.Add(new Monster {
                pos = spawn,
                kind = type, hp = type == Breed.Guardian ? 220 : (type==Breed.Orc ? 2 : 1)*(3 + wave * 2),
                timer = 1 + i * .17f
            });
        }
    }

    void Update()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        bool click = m != null && m.leftButton.wasPressedThisFrame;
        if(phase==Phase.Loading) return;
        if(training && k!=null && k.rKey.wasPressedThisFrame && phase!=Phase.Pause)
        { StartPractice(); return; }
        if(phase==Phase.Town || phase==Phase.Tavern || phase==Phase.Guild)
        { TownInput(k,click); return; }
        if(phase==Phase.Pause && k!=null && k.rKey.wasPressedThisFrame)
        { training=false; LoadTown(); return; }
        bool moving = phase == Phase.Explore || phase == Phase.Fight;
        viewingMap = moving && k!=null && k.mKey.isPressed;
        if (viewingMap) return;
        if (phase == Phase.Bag)
        {
            Navigation(k,click);
            return;
        }
        if (moving && k!=null && (k.bKey.wasPressedThisFrame || k.iKey.wasPressedThisFrame))
        { OpenBag(); return; }
        if (!moving)
        {
            if (click || (k != null && (k.enterKey.wasPressedThisFrame ||
                (phase == Phase.Pause && k.escapeKey.wasPressedThisFrame))))
            {
                if (phase == Phase.Pause) phase = pausedFrom;
                else if(training) StartPractice();
                else LoadTown();
            }
            return;
        }
        if (k != null && k.escapeKey.wasPressedThisFrame) { pausedFrom = phase; phase = Phase.Pause; return; }
        PlayFrame(k,m,Mathf.Min(Time.deltaTime,.04f));
    }
}
