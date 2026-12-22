using Labyrinth.Synergy;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class TideGarden
{
    const int RoomCount=36;
    enum Room { Entrance, Battle, Elite, Cache, Spring, Boss }
    Room[] rooms = new Room[RoomCount];
    bool[] cleared = new bool[RoomCount];
    readonly string[] roomNames = { "입구", "전투", "정예", "보물", "샘터", "파수꾼" };
    int room, keys, battles;
    enum Chest { None, Closed, Open, Taken }
    [System.Serializable]
    struct ChestOffer { public int[] items; }
    Chest[] chests=new Chest[RoomCount];
    ChestOffer[] loot=new ChestOffer[RoomCount];
    bool lockFound;
    float lootStart;
    bool NearChest => Vector2.Distance(player,Center)<=86;
    bool Known(int i) => i==room || cleared[i];
    bool Locked(int i) => rooms[i]==Room.Boss && keys<2;
    bool VisibleLock(int i) => lockFound && Locked(i);
    string RoomLabel(int i) => Known(i) ? roomNames[(int)rooms[i]] : "?";
    Room Current => rooms[room];
    const int FirstSkill = 9;
    // Unity's domain reload skips readonly fields. Preserve live slot contents
    // and rebuild only the derived synergy snapshot after script changes.
    int[] bag = new int[SynergyResolver.SlotCount];
    bool IsSkill(int id) => id>=FirstSkill && id<FirstSkill+intervals.Length;
    float[] timers = new float[7];
    readonly float[] intervals = { 3, 4, 6, 8, 3, 5, 3 };
    List<int> reserve = new();
    int page;
    int selected, pending, replacement;
    Phase returnTo;
    string lastCast;
    float castFlash;

    static bool Adjacent(int a,int b,int columns) =>
        Mathf.Abs(a%columns-b%columns)+Mathf.Abs(a/columns-b/columns)==1;

    void Begin()
    {
        signature.Reset();
        System.Array.Fill(bag, -1);
        reserve.Clear();
        reserve.Add(15); // Fireball
        page = shieldsUsed = 0;
        heartUsed = false;
        bag[4] = 0;
        bag[5] = FirstSkill;
        bag[6] = 2;
        selected = pending = replacement = -1;
        room = keys = battles = 0;
        lockFound=false;
        System.Array.Clear(chests,0,chests.Length);
        System.Array.Clear(loot,0,loot.Length);
        player = Center;
        heading = aim = Vector2.right;
        ResetFighter();
        castFlash=0;
        hp = BaseHp;
        shield = 0;
        enemies.Clear();
        shots.Clear();
        Recount();
        System.Array.Clear(cleared, 0, cleared.Length);
        cleared[0] = true;
        rooms[0] = Room.Entrance;
        rooms[RoomCount-1] = Room.Boss;
        for (int i=1;i<RoomCount-1;i++)
        {
            int j = Random.Range(1,i+1);
            rooms[i] = rooms[j];
            rooms[j] = i<=2 ? Room.Elite : i<=8 ? Room.Cache : i<=14 ? Room.Spring : Room.Battle;
        }
        CarveMaze();
        RollFloors();
        cameraOffset=Vector2.zero;
        phase = Phase.Explore;
    }

    static readonly Vector2[] Directions = { Vector2.left, Vector2.right, Vector2.down, Vector2.up };
    const float DoorHalfWidth = 52;
    Vector2Int[] coordinates=new Vector2Int[RoomCount];
    int[] exits=new int[RoomCount*4];
    int Exit(int id,int side) => exits[id*4+side];
    static Vector2Int Offset(int side) => Vector2Int.RoundToInt(Directions[side]);
    void Connect(int from,int side,int to)
    {
        exits[from*4+side]=to;
        exits[to*4+(side^1)]=from;
    }

    void CarveMaze()
    {
        // Room IDs are independent of position. Grow into empty locations
        // around the entrance, preferring spaces with only one neighbour.
        System.Array.Fill(exits,-1);
        coordinates[0]=Vector2Int.zero;
        var used=new Dictionary<Vector2Int,int> { [Vector2Int.zero]=0 };
        var frontier=new List<(int from,int side)>();
        void Expand(int from)
        {
            for(int d=0;d<4;d++)
                if(!used.ContainsKey(coordinates[from]+Offset(d))) frontier.Add((from,d));
        }
        Expand(0);
        for(int id=1;id<RoomCount;)
        {
            int pick=Random.Range(0,frontier.Count);
            var edge=frontier[pick];
            frontier.RemoveAt(pick);
            var pos=coordinates[edge.from]+Offset(edge.side);
            if(used.ContainsKey(pos)) continue;
            int touches=0;
            for(int d=0;d<4;d++)
                if(used.ContainsKey(pos+Offset(d))) touches++;
            // Outermost empty cells always have a single neighbour.
            if(touches>1 && Random.value<.82f) continue;
            coordinates[id]=pos;
            used.Add(pos,id);
            Connect(edge.from,edge.side,id);
            Expand(id);
            id++;
        }

        var ends=new List<int>();
        for(int id=1;id<RoomCount;id++)
        {
            int degree=0;
            for(int d=0;d<4;d++) if(Exit(id,d)>=0) degree++;
            if(degree==1) ends.Add(id);
        }
        int boss=ends[Random.Range(0,ends.Count)];
        (rooms[boss],rooms[RoomCount-1])=(rooms[RoomCount-1],rooms[boss]);

        // Join some adjacent branches, keeping the locked room a dead end.
        float chance=Random.Range(.15f,.5f);
        for(int id=0;id<RoomCount;id++)
        for(int d=1;d<4;d+=2)
        {
            if(id==boss || Exit(id,d)>=0) continue;
            if(used.TryGetValue(coordinates[id]+Offset(d),out int other) &&
               other!=boss && Random.value<chance) Connect(id,d,other);
        }
        FitMap();
    }

    bool Neighbor(int id)
    {
        if(id<0) return false;
        for(int d=0;d<4;d++) if(Exit(room,d)==id) return true;
        return false;
    }
    bool Reachable(int i) => Neighbor(i) && !Locked(i);

    // Screen coordinates increase downward. Only outward motion crosses a doorway.
    void CheckExit(Vector2 motion)
    {
        if (phase!=Phase.Explore) return;
        for(int i=0;i<Directions.Length;i++)
        {
            int next=Exit(room,i);
            Vector2 dir=Directions[i];
            if(next<0 || Vector2.Dot(motion,dir)<=0) continue;
            bool horizontal=dir.x!=0;
            Vector2 delta=player-Center;
            if(Mathf.Abs(horizontal ? delta.y : delta.x)>DoorHalfWidth) continue;
            if(Vector2.Dot(delta,dir)<Wall(horizontal)-PlayerRadius-.01f) continue;
            if(Locked(next)) { lockFound=true; return; }
            heading=aim=dir;
            ResetFighter();
            castFlash=0;
            Travel(next);
            return;
        }
    }

    void Travel(int index)
    {
        if (phase!=Phase.Explore || !cleared[room] || !Reachable(index)) return;
        Vector2 dir=coordinates[index]-coordinates[room];
        room=index;
        player=Center-dir*(Wall(dir.x!=0)-76);
        FollowCamera(true);
        if (cleared[room]) { lootStart=-1; if(chests[room]==Chest.Open) RefreshLoot(); return; }
        if (Current == Room.Spring)
        {
            hp = Mathf.Min(MaxHp,hp+5);
            cleared[room] = true;
        }
        else if (Current == Room.Cache) Reward();
        else NextWave();
    }

    void Reward()
    {
        ResetFighter();
        castFlash=0;
        shots.Clear();
        cleared[room] = true;
        if (Current == Room.Boss) { phase = Phase.Won; return; }
        if(Current==Room.Battle || Current==Room.Elite) Record(0);
        if(Current==Room.Elite) Record(2);
        chests[room]=Chest.Closed;
        phase=Phase.Explore;
    }

    void OpenChest()
    {
        if(phase!=Phase.Explore || !NearChest || chests[room]!=Chest.Closed) return;
        if(Current==Room.Elite) keys++;
        Record(1);
        chests[room]=Chest.Open;
        lootStart=Time.time;
        RefreshLoot();
    }

    enum Grade { Common, Rare, Epic, Legendary }
    readonly Grade[] grades = {
        Grade.Common, Grade.Rare, Grade.Common, Grade.Rare, Grade.Common,
        Grade.Common, Grade.Legendary, Grade.Epic, Grade.Rare
    };
    readonly string[] gradeNames = { "일반", "희귀", "영웅", "전설" };
    readonly int[] gradeWeights = { 60, 25, 10, 5 };
    Grade GradeOf(int id) => id==16 ? Grade.Legendary : grades[id];
    int Weight(int id) => IsSkill(id) ? 25 : gradeWeights[(int)GradeOf(id)];

    int RollIndex(List<int> pool)
    {
        int total=0;
        foreach(int id in pool) total+=Weight(id);
        int roll=Random.Range(0,total);
        for(int i=0;i<pool.Count;i++)
        {
            roll-=Weight(pool[i]);
            if(roll<0) return i;
        }
        return pool.Count-1;
    }

    void RefreshLoot()
    {
        var pool = new List<int>();
        for (int i=0;i<Catalog.items.Length;i++) if (!Has(i) && !reserve.Contains(i)) pool.Add(i);
        if(loot[room].items==null || loot[room].items.Length!=3) loot[room].items=new[]{-1,-1,-1};
        var offer=loot[room].items;
        foreach(int id in offer) pool.Remove(id);
        for (int i=0;i<offer.Length;i++)
        {
            if(offer[i]>=0 && !Has(offer[i]) && !reserve.Contains(offer[i])) continue;
            if (pool.Count==0) { offer[i]=-1; continue; }
            int index = RollIndex(pool);
            offer[i] = pool[index];
            pool.RemoveAt(index);
        }
        if(offer[0]<0 && offer[1]<0 && offer[2]<0)
        {
            hp=Mathf.Min(MaxHp,hp+3);
            chests[room]=Chest.Taken;
            lastCast="회복 물약  +3";
            castFlash=1.5f;
        }
    }

    Vector2 DropSpot(int i) => Constrain(Center+new Vector2((i-1)*148,78),20);

    void CheckLoot(Keyboard k)
    {
        bool use=k!=null && k.eKey.wasPressedThisFrame;
        if(chests[room]==Chest.Closed && use) { OpenChest(); return; }
        if(chests[room]!=Chest.Open || Time.time-lootStart<.42f) return;
        for(int i=0;i<3;i++)
        {
            if(offer[i]<0) continue;
            bool nearby=Vector2.Distance(player,DropSpot(i))<=58;
            if((nearby && use) || (k!=null && k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame))
            { OpenBag(offer[i]); return; }
        }
    }

    void Recount()
    {
        resolved=SynergyResolver.Resolve(bag,Catalog);
        if(Has(1) && !heartUsed) { hp+=3; heartUsed=true; }
        hp = Mathf.Min(hp,MaxHp);
        shield = Mathf.Max(0,Synergies.Bonus(EffectKind.Shields)-shieldsUsed);
    }

    int Neighbors(int slot)
    {
        int count = 0;
        for(int i=0;i<bag.Length;i++)
            if (Adjacent(slot,i,4) && bag[i]>=0 && !IsSkill(bag[i])) count++;
        return count;
    }

    float Interval(int slot) => intervals[bag[slot]-FirstSkill]*(1-.15f*Neighbors(slot));

    void TickSkills(float dt)
    {
        castFlash -= dt;
        for(int i=0;i<bag.Length;i++)
        {
            if(!IsSkill(bag[i])) continue;
            int skill = bag[i]-FirstSkill;
            timers[skill] -= dt;
            if(timers[skill]>0) continue;
            timers[skill] = Interval(i);
            castFlash = .75f;
            lastCast = ItemName(bag[i]);
            switch(skill)
            {
                case 0: Burst(player,16,false); break;
                case 1:
                    for(int j=-3;j<=3;j++) Fire(player,Rotate(aim,j*7),false);
                    break;
                case 2: shots.RemoveAll(s=>s.hostile); break;
                case 3: hp = Mathf.Min(MaxHp,hp+1); break;
                case 4:
                    Fire(player,aim,false);
                    shots[shots.Count-1].power *= 5;
                    break;
                case 6:
                    Fire(player,aim,false);
                    var ball = shots[shots.Count-1];
                    ball.fireball = true;
                    ball.power = 6 + Synergies.Bonus(EffectKind.BonusDamage);
                    break;
                case 5: actions.Protect(.75f); break;
            }
        }
    }

    void OpenBag(int item = -1)
    {
        page = 0;
        returnTo = phase;
        selected = replacement = -1;
        pending = item;
        phase = Phase.Bag;
    }

    int ReservePages => Mathf.Max(1,(reserve.Count+3)/4);
    int ItemAt(int index) => index<bag.Length ? bag[index] : reserve[index-bag.Length];

    void StoreItem()
    {
        if(pending>=0)
        {
            chests[room]=Chest.Taken;
            reserve.Add(pending);
            pending = replacement = -1;
            returnTo = Phase.Explore;
        }
        else if(selected>=0 && selected<bag.Length)
        {
            reserve.Add(bag[selected]);
            bag[selected]=-1;
            selected=-1;
            Recount();
        }
        page = ReservePages-1;
    }

    void SelectSlot(int i)
    {
        if(pending>=0)
        {
            if(bag[i]>=0 && replacement!=i) { replacement=i; return; }
            if(bag[i]>=0) reserve.Add(bag[i]);
            chests[room]=Chest.Taken;
            bag[i]=pending;
            pending=replacement=-1;
            returnTo=Phase.Explore;
        }
        else if(selected<0)
        {
            if(ItemAt(i)>=0) selected=i;
            return;
        }
        else if(i>=bag.Length && selected>=bag.Length)
        {
            selected = selected==i ? -1 : i;
            return;
        }
        else if(selected>=bag.Length || i>=bag.Length)
        {
            int slot=Mathf.Min(i,selected);
            int index=Mathf.Max(i,selected)-bag.Length;
            int old=bag[slot];
            bag[slot]=reserve[index];
            if(old<0) reserve.RemoveAt(index);
            else reserve[index]=old;
            page=Mathf.Min(page,ReservePages-1);
        }
        else (bag[i],bag[selected])=(bag[selected],bag[i]);
        selected=-1;
        Recount();
    }

    void Navigation(Keyboard k, bool click)
    {
        bool back = k!=null && (k.escapeKey.wasPressedThisFrame || k.bKey.wasPressedThisFrame || k.iKey.wasPressedThisFrame);
        if(phase==Phase.Bag)
        {
            if(back || (click && CloseButton.Contains(Pointer)) ||
                (k!=null && k.enterKey.wasPressedThisFrame))
            {
                pending = replacement = selected = -1;
                phase = returnTo;
            }
            else if(click)
            {
                for(int i=0;i<bag.Length;i++) if(Slot(i).Contains(Pointer)) { SelectSlot(i); return; }
                if(StoreButton.Contains(Pointer)) { StoreItem(); return; }
                if(pending>=0) return;
                for(int i=0;i<4 && page*4+i<reserve.Count;i++)
                    if(Stored(i).Contains(Pointer)) { SelectSlot(bag.Length+page*4+i); return; }
                if(PageButton.Contains(Pointer)) { page=(page+1)%ReservePages; selected=-1; }
            }
            return;
        }
    }
}
