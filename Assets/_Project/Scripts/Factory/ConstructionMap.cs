using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public sealed partial class BaseConstruction
{
    Tilemap ground,foundationMap,perimeter;
    Tile floorTile,plainTile,edgeTile,wallTile,cornerTile;
    CameraFollow follow;
    bool cameraDirty=true;
    readonly List<Tile> runtimeTiles=new List<Tile>();
    Tile MakeTile(Sprite art,bool solid=false)
    {
        var t=ScriptableObject.CreateInstance<Tile>();
        t.sprite=art;
        t.colliderType=solid?Tile.ColliderType.Grid:Tile.ColliderType.None;
        runtimeTiles.Add(t);
        return t;
    }
    void CreateMaps()
    {
        // LevelScene uses SpriteRenderers. Overlay only the new cells, on the belt lattice.
        var root=new GameObject("Expansion grid",typeof(Grid));
        root.transform.SetParent(Room,false);
        root.GetComponent<Grid>().cellSize=new Vector3(S,S,1);
        Tilemap Map(string label,int order)
        {
            var obj=new GameObject(label,typeof(Tilemap),typeof(TilemapRenderer));
            obj.transform.SetParent(root.transform,false);
            obj.GetComponent<TilemapRenderer>().sortingOrder=order;
            return obj.GetComponent<Tilemap>();
        }
        ground=Map("Expansion deck",-6);
        foundationMap=Map("Built foundations",-2);
        perimeter=Map("Outer walls",1);
        perimeter.gameObject.AddComponent<TilemapCollider2D>();
        floorTile=MakeTile(reinforced);
        plainTile=MakeTile(catalog[0].icon);
        edgeTile=MakeTile(edge);
        wallTile=MakeTile(corner,true);
        cornerTile=MakeTile(marker,true);
        follow=save.conveyors.worldCamera.GetComponent<CameraFollow>();
        ghost=NewSprite("Build preview",preview,12);
        ghost.enabled=false;
        arrow=NewSprite("Orientation",save.conveyors.arrow,13);
        arrow.enabled=false;
    }
    SpriteRenderer NewSprite(string title,Sprite sprite,int order)
    {
        var obj=new GameObject(title);obj.transform.SetParent(Room,false);
        var sr=obj.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;return sr;
    }
    void SetZones(int mask)
    {
        unlocked=mask;
        int Depth(int i) => (mask&(1<<i))!=0?zones[i].depth:0;
        area.west=Depth(0);area.east=Depth(1);area.north=Depth(2);
        for(int i=0;i<3;i++) zones[i].wall.gameObject.SetActive(Depth(i)==0);
        ground.ClearAllTiles();perimeter.ClearAllTiles();
        for(int x=area.MinX;x<area.MaxX;x++)
        for(int y=-22;y<area.MaxY;y++)
        {
            if(!Contains(x,y) || (x>=-18 && x<18 && y<10))continue;
            bool seam=x==-19 || x==18 || y==10;
            ground.SetTile(new Vector3Int(x,y,0),seam?edgeTile:plainTile);
            for(int dx=-1;dx<=1;dx++)
            for(int dy=-1;dy<=1;dy++)
                if(!Contains(x+dx,y+dy))
                    perimeter.SetTile(new Vector3Int(x+dx,y+dy,0),dx!=0 && dy!=0?cornerTile:wallTile);
        }
        perimeter.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
        Physics2D.SyncTransforms();
        cameraDirty=true;
    }
    void WorldTick()
    {
        if(save.runManager.IsInDungeon){cameraDirty=true;return;}
        if(cameraDirty && follow)
        {
            follow.SetBounds(Room.TransformPoint(new Vector3(area.MinX*S,-11,0)),
                Room.TransformPoint(new Vector3(area.MaxX*S,area.MaxY*S,0)));
            cameraDirty=false;
        }
        foreach(var p in doors)
        {
            bool open=Vector2.Distance(save.stats.transform.position,p.obj.transform.position)<2.1f;
            if(open==p.door.enabled){p.door.enabled=!open;p.art.sprite=open?openDoor:catalog[(int)Kind.Door].icon;}
        }
    }
    void OnDestroy()
    {
        if(current==this)current=null;
        foreach(var tile in runtimeTiles)if(tile)Destroy(tile);
    }
}
