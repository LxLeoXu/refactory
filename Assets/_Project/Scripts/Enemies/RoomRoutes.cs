using UnityEngine;

// One obstacle raster per occupied expansion room. The target field is shared by its enemies.
public sealed class RoomRoutes
{
    const float Step=.4f;
    readonly Vector2 origin;
    readonly int width,height;
    readonly bool[] solid;
    readonly System.Collections.Generic.List<(Vector2 min,Vector2 max)> obstacles=new System.Collections.Generic.List<(Vector2,Vector2)>();
    readonly int[] path,queue;
    int target=-1,count;
    float refresh;
    public RoomRoutes(Vector2 center,Vector2 size)
    {
        width=Mathf.Max(1,Mathf.FloorToInt((size.x-3)/Step)+1);
        height=Mathf.Max(1,Mathf.FloorToInt((size.y-3)/Step)+1);
        origin=center-new Vector2(width-1,height-1)*(Step*.5f);
        solid=new bool[width*height];path=new int[solid.Length];queue=new int[path.Length];
    }
    public void Block(Vector2 min,Vector2 max)
    {
        obstacles.Add((min,max));
        Raster(min,max);
    }
    void Raster(Vector2 min,Vector2 max)
    {
        // Includes half the largest body and a small separation margin.
        int x0=Mathf.Max(0,Mathf.CeilToInt((min.x-origin.x-.44f)/Step));
        int y0=Mathf.Max(0,Mathf.CeilToInt((min.y-origin.y-.44f)/Step));
        int x1=Mathf.Min(width-1,Mathf.FloorToInt((max.x-origin.x+.44f)/Step));
        int y1=Mathf.Min(height-1,Mathf.FloorToInt((max.y-origin.y+.44f)/Step));
        for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)solid[x+width*y]=true;
    }
    int Cell(Vector2 p)
    {
        int x=Mathf.RoundToInt((p.x-origin.x)/Step),y=Mathf.RoundToInt((p.y-origin.y)/Step);
        return (uint)x>=width || (uint)y>=height?-1:x+y*width;
    }
    Vector2 Point(int i)=>origin+new Vector2(i%width,i/width)*Step;
    int temporary=-1;
    public void BlockGrowth(Vector2 min,Vector2 max)
    {
        temporary=obstacles.Count;
        Block(min,max);
    }
    public void Reopen(Vector2 player,float now)
    {
        if(temporary<0)return;
        obstacles.RemoveAt(temporary);
        temporary=-1;
        System.Array.Clear(solid,0,solid.Length);
        foreach(var bounds in obstacles)Raster(bounds.min,bounds.max);
        target=-1;refresh=0;
        Track(player,now);
    }
    public void Track(Vector2 player,float now)
    {
        if(now<refresh)return;
        refresh=now+.16f;
        int cell=Cell(player);
        if(cell<0 || solid[cell])
        {
            float best=float.MaxValue;
            for(int i=0;i<solid.Length;i++)if(!solid[i])
            {
                float d=(Point(i)-player).sqrMagnitude;
                if(d<best){best=d;cell=i;}
            }
        }
        if(cell<0 || solid[cell] || target==cell)return;
        target=cell;
        System.Array.Fill(path,-1);
        path[cell]=cell;queue[0]=cell;count=1;
        for(int j=0;j<count;j++)
        {
            int v=queue[j];
            if(v%width>0)Visit(v-1,v);
            if(v%width<width-1)Visit(v+1,v);
            if(v>=width)Visit(v-width,v);
            if(v+width<path.Length)Visit(v+width,v);
        }
    }
    void Visit(int cell,int parent)
    {
        if(solid[cell] || path[cell]>=0)return;
        path[cell]=parent;queue[count++]=cell;
    }
    public bool Reachable(Vector2 p)
    {
        int i=Cell(p);
        return count>0 && i>=0 && path[i]>=0;
    }
    public bool Clear(Vector2 a,Vector2 b)
    {
        int steps=Mathf.CeilToInt((b-a).magnitude/.18f);
        for(int i=1;i<steps;i++)if(!Reachable(Vector2.Lerp(a,b,(float)i/steps)))return false;
        return true;
    }
    // Bodies need clearance, but a player standing next to a prop can still be hit.
    public bool CanHit(Vector2 a,Vector2 b)
    {
        foreach(var wall in obstacles)
        {
            float lo=0,hi=1;
            if(Clip(a.x,b.x-a.x,wall.min.x,wall.max.x,ref lo,ref hi) &&
               Clip(a.y,b.y-a.y,wall.min.y,wall.max.y,ref lo,ref hi))return false;
        }
        return true;
    }
    static bool Clip(float p,float d,float min,float max,ref float lo,ref float hi)
    {
        if(Mathf.Abs(d)<.00001f)return p>=min && p<=max;
        float a=(min-p)/d,b=(max-p)/d;
        lo=Mathf.Max(lo,d>0?a:b);
        hi=Mathf.Min(hi,d>0?b:a);
        return lo<=hi;
    }
    public Vector2 Towards(Vector2 p,Vector2 player)
    {
        int i=Cell(p);
        if(i<0 || path[i]<0)return Nearest(p)-p;
        if(i==target)return player-p;
        int next=path[i];
        if(path[next]!=next && Clear(p,Point(path[next])))next=path[next];
        return Point(next)-p;
    }
    public Vector2 Nearest(Vector2 p)
    {
        Vector2 result=p;
        float best=float.MaxValue;
        for(int j=0;j<count;j++)
        {
            Vector2 q=Point(queue[j]);
            float d=(q-p).sqrMagnitude;
            if(d<best){best=d;result=q;}
        }
        return result;
    }
}
