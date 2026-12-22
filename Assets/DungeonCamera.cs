using UnityEngine;

public partial class TideGarden
{
    Vector2 cameraOffset;

    void FollowCamera(bool snap=false)
    {
        Vector2 d=player-Center;
        float xLimit=Mathf.Max(0,Floor.width-408);
        float yLimit=Mathf.Max(0,Floor.height-143);
        // The tallest side bays can extend past the central north/south doors.
        float verticalLimit=Mathf.Max(yLimit,Floor.Depth(d.x,d.y>0)-143);
        Vector2 target=new(Mathf.Clamp(d.x,-xLimit,xLimit),Mathf.Clamp(d.y,-verticalLimit,verticalLimit));
        cameraOffset=snap ? target : Vector2.Lerp(cameraOffset,target,1-Mathf.Exp(-12*Time.deltaTime));
    }

    void RoomRadar()
    {
        const float scale=.078f;
        Vector2 origin=new(850,122);
        var f=Floor;
        Box(754,76,192,92,new Color(.02f,.015f,.05f,.83f));
        for(int i=0;i<f.top.Length;i++)
        {
            float x=origin.x+(i*Cell-f.width)*scale;
            Box(x,origin.y-f.top[i]*scale,Cell*scale+.3f,(f.top[i]+f.bottom[i])*scale,Hex(0x454153));
        }
        for(int i=0;i<Directions.Length;i++)
        {
            int next=Exit(room,i);
            if(next<0) continue;
            var door=origin+Directions[i]*(Wall(i<2)*scale);
            Jewel(door.x,door.y,phase==Phase.Fight || VisibleLock(next) ? colors[3] : colors[0],3);
        }
        if(chests[room]==Chest.Closed || chests[room]==Chest.Open)
            Jewel(origin.x,origin.y,gold,4);
        foreach(var enemy in enemies)
        {
            Vector2 p=origin+(enemy.pos-Center)*scale;
            Box(p.x-1.5f,p.y-1.5f,3,3,colors[3]);
        }
        Vector2 marker=origin+(player-Center)*scale;
        Jewel(marker.x,marker.y,paper,4);
    }
}
