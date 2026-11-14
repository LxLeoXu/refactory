using System.Collections.Generic;
using UnityEngine;

public static class DungeonTrapPattern
{
    public enum Pattern { Automatic, Sweep, Checker, Rings }
    public struct Tile { public Vector2 position; public int group; }
    public static List<Tile> Build(Vector2 roomSize,int seed,Pattern pattern=Pattern.Automatic)
    {
        if(pattern==Pattern.Automatic) pattern=(Pattern)(1+new System.Random(seed).Next(3));
        int columns=roomSize.x>=20f ? 5 : 3, rows=roomSize.y>=16f ? 5 : 3;
        float dx=Mathf.Clamp((roomSize.x-6f)/(columns-1),2.6f,3.2f);
        float dy=Mathf.Clamp((roomSize.y-6f)/(rows-1),2.6f,3.2f);
        var tiles=new List<Tile>();
        for(int row=0;row<rows;row++) for(int col=0;col<columns;col++)
        {
            int x=col-columns/2,y=row-rows/2;
            if(x==0 && y==0) continue; // A readable refuge, never a forced damage spawn.
            int group=pattern==Pattern.Sweep ? col%3 : pattern==Pattern.Checker ? (row+col)%3 : (Mathf.Abs(x)+Mathf.Abs(y))%3;
            tiles.Add(new Tile { position=new Vector2(Mathf.Round(x*dx*32f)/32f,Mathf.Round(y*dy*32f)/32f),group=group });
        }
        return tiles;
    }
}
