using System;
using System.Collections.Generic;

// Integer coordinates are ConveyorSystem cells. West/east meet the original inner wall faces.
public sealed class ConstructionGrid
{
    public const int Limit=80;
    const int Span=Limit*2;
    public int west,east,north;
    public int MinX => -18-west;
    public int MaxX => 18+east;
    public int MaxY => 10+north;
    public bool Contains(int x,int y)
    {
        if (x < MinX || x >= MaxX || y < -22 || y >= MaxY) return false;
        return (x>=-18 && x<18) || (y>=-10 && y<10);
    }

    // Keep the gate, spawn, central aisle and routes into every expansion open.
    public static bool Protected(int x,int y) =>
        (x>=-3 && x<3 && y<3) ||
        (y>=-2 && y<2 && x<0) || (y>=4 && y<8 && x>=10) ||
        (x>=-8 && x< -4 && y>=7) ||
        (x>=12 && y< -16) || (x>=14 && y>=-2 && y<4);

    readonly bool[] blocked=new bool[Span*Span], visited=new bool[Span*Span];
    readonly int[] queue=new int[Span*Span];
    static int Index(int x,int y) => (y+Limit)*Span+x+Limit;
    public void Begin() => Array.Clear(blocked,0,blocked.Length);
    public void Block(int left,int bottom,int right,int top)
    {
        for(int y=Math.Max(bottom,-Limit);y<Math.Min(top,Limit);y++)
            for(int x=Math.Max(left,-Limit);x<Math.Min(right,Limit);x++) blocked[Index(x,y)]=true;
    }
    public bool Reached(int x,int y) => Contains(x,y) && visited[Index(x,y)];
    public bool Flood(int x,int y)
    {
        Array.Clear(visited,0,visited.Length);
        int head=0,tail=0;
        void Visit(int a,int b)
        {
            if (!Contains(a,b)) return;
            int k=Index(a,b);
            if (blocked[k] || visited[k]) return;
            visited[k]=true;
            queue[tail++]=k;
        }
        Visit(x,y);
        while(head<tail)
        {
            int k=queue[head++], a=k%Span-Limit,b=k/Span-Limit;
            Visit(a-1,b); Visit(a+1,b); Visit(a,b-1); Visit(a,b+1);
        }
        return tail!=0;
    }
}
