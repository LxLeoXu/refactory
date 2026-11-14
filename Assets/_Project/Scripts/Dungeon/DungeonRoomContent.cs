using UnityEngine;

public sealed class DungeonRoomContent : MonoBehaviour
{
    public Vector2 RewardPosition { get; private set; }
    public DungeonMazeLayout Maze { get; private set; }
    public float CellSize { get; private set; }
    static Sprite white;
    PhysicsMaterial2D mazeMaterial;
    public void Build(Room room,DungeonRoomKind kind,Vector2 size,DungeonContentProfile profile,int seed,bool traps)
    {
        if(kind==DungeonRoomKind.Maze)
        {
            CellSize=Mathf.Clamp(profile!=null ? profile.mazeCellSize : 1f,1f,3f);
            int width=Mathf.Max(5,Mathf.FloorToInt((size.x-4f)/CellSize)); if(width%2==0) width--;
            int height=Mathf.Max(5,Mathf.FloorToInt((size.y-4f)/CellSize)); if(height%2==0) height--;
            bool[] exits = { room.HasExit(0), room.HasExit(1), room.HasExit(2), room.HasExit(3) };
            Maze=new DungeonMazeLayout(width,height,seed,exits,profile!=null ? profile.mazeLoopChance : 0.12f);
            var geometry = new GameObject("MazeGeometry");
            geometry.transform.SetParent(transform, false);
            geometry.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var composite = geometry.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Manual;
            composite.vertexDistance = 0.005f;
            composite.offsetDistance = 0.001f;
            mazeMaterial = new PhysicsMaterial2D("Maze frictionless walls") { friction = 0f, bounciness = 0f };
            composite.sharedMaterial = mazeMaterial;
            Sprite wall=profile!=null && profile.mazeWall!=null ? profile.mazeWall : RefactorySpriteCatalog.Load("DungeonTiles/wall_stone");
            Color tint=profile!=null ? profile.mazeTint : new Color(0.55f,0.75f,0.85f);
            for(int x=0;x<Maze.width;x++) for(int y=0;y<Maze.height;y++)
                if(!Maze.open[x,y]) MazeWall(geometry.transform,"MazeWall_"+x+"_"+y,Maze.Position(new Vector2Int(x,y),CellSize),Vector2.one*CellSize,wall,tint);
            // Seal the space between the maze rim and the room walls. Door
            // landings stay open, but cannot be used to walk around the puzzle.
            float outerX = size.x * 0.5f - 1f, outerY = size.y * 0.5f - 1f;
            float mazeX = Maze.width * CellSize * 0.5f, mazeY = Maze.height * CellSize * 0.5f;
            float halfPassage = CellSize * 0.5f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float capHeight = outerY - mazeY;
                float capWidth = outerX - mazeX;
                for (int side = -1; side <= 1; side += 2)
                {
                    MazeWall(geometry.transform,"MazeApron_NS", new Vector2(side*(outerX+halfPassage)*0.5f,sign*(outerY+mazeY)*0.5f),new Vector2(outerX-halfPassage,capHeight),wall,tint);
                    MazeWall(geometry.transform,"MazeApron_EW", new Vector2(sign*(outerX+mazeX)*0.5f,side*(mazeY+halfPassage)*0.5f),new Vector2(capWidth,mazeY-halfPassage),wall,tint);
                }
            }
            composite.GenerateGeometry();
            foreach (var portal in Maze.portals)
                Part("MazeEntrance",Maze.Position(portal,CellSize),Vector2.one*(CellSize*0.8f),RefactorySpriteCatalog.Load("DungeonTiles/floor_supply"),new Color(0.55f,0.9f,1f),false,-8);
            RewardPosition=Maze.Position(Maze.reward,CellSize);
        }
        else
        {
            RewardPosition=new Vector2(size.x*0.32f,size.y*0.32f);
            if(traps)
            {
                float tileSize=Mathf.Clamp(profile!=null ? profile.trapTileSize : 1f,0.75f,1.25f);
                var pattern=profile!=null ? profile.trapPattern : DungeonTrapPattern.Pattern.Automatic;
                foreach(var tile in DungeonTrapPattern.Build(size,seed,pattern))
                {
                    var trap=Part("TimedSpikes_Group"+tile.group,tile.position,Vector2.one*tileSize,DungeonTrapPixelArt.Frame(DungeonSpikeTrap.Phase.Safe),Color.white,false,-2);
                    var trigger=trap.AddComponent<BoxCollider2D>(); trigger.isTrigger=true; trigger.size=Vector2.one*(tileSize*0.8f);
                    var hazard=trap.AddComponent<DungeonSpikeTrap>(); hazard.owner=room; hazard.timed=true; hazard.pixelArt=true;
                    hazard.SetVisual(trap.GetComponentInChildren<SpriteRenderer>());
                    if(profile!=null)
                    { hazard.damage=profile.trapDamage; hazard.safeTime=profile.trapSafeTime; hazard.warningTime=profile.trapWarningTime; hazard.activeTime=profile.trapActiveTime; hazard.warningColor=profile.trapWarningColor; }
                    float period=Mathf.Max(0.3f,hazard.safeTime)+Mathf.Max(0.4f,hazard.warningTime)+Mathf.Max(0.2f,hazard.activeTime);
                    hazard.phaseOffset=tile.group*period/3f;
                }
            }
        }
        Part("RewardMarker",RewardPosition,Vector2.one*(Maze != null ? CellSize*0.8f : 1.7f),RefactorySpriteCatalog.Load("DungeonTiles/floor_treasure"),Color.white,false,-7);
    }
    void OnDestroy()
    {
        if (mazeMaterial != null) Destroy(mazeMaterial);
    }

    void MazeWall(Transform geometry,string name,Vector2 position,Vector2 size,Sprite sprite,Color tint)
    {
        if (size.x <= 0f || size.y <= 0f) return;
        var wall = Part(name,position,size,sprite,tint,true);
        wall.transform.SetParent(geometry,false);
        var renderer = wall.GetComponentInChildren<SpriteRenderer>();
        renderer.transform.localScale = Vector3.one;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = size;
        wall.GetComponent<BoxCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
    }

    GameObject Part(string name,Vector2 position,Vector2 size,Sprite sprite,Color tint,bool solid,int order=1)
    {
        var root=new GameObject(name); root.transform.SetParent(transform,false); root.transform.localPosition=position;
        var graphic=new GameObject("Visual"); graphic.transform.SetParent(root.transform,false);
        var renderer=graphic.AddComponent<SpriteRenderer>();
        if(sprite==null)
        {
            if(white==null) white=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*0.5f,1f);
            sprite=white;
        }
        renderer.sprite=sprite; renderer.color=tint; renderer.sortingOrder=order;
        Vector2 bounds=sprite.bounds.size;
        graphic.transform.localScale=new Vector3(size.x/Mathf.Max(0.001f,bounds.x),size.y/Mathf.Max(0.001f,bounds.y),1f);
        if(solid) root.AddComponent<BoxCollider2D>().size=size;
        return root;
    }
}
