using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class BaseConstruction
{
    static BaseConstruction current;
    bool building;
    int exitFrame=-1,turn,category;
    Vector2Int cursor;
    Definition selected;
    Part moving;
    SpriteRenderer ghost,arrow;
    string status="",notice="";
    float until;
    public static bool HandlesInput => current && current.isActiveAndEnabled && (current.building || current.exitFrame==Time.frameCount);
    static readonly string[] Categories={"Foundations","Walls & doors","Production","Energy","Logistics","Storage"};
    static int Category(Kind k) => k switch
    {
        Kind.Floor=>0,Kind.Wall or Kind.Door=>1,Kind.Generator or Kind.Battery=>3,Kind.Chest=>5,_=>2
    };
    void Note(string label){notice=label;until=Time.unscaledTime+2;}
    void Close()
    {
        building=false;moving=null;selected=null;exitFrame=Time.frameCount;
        if(ghost)ghost.enabled=false;
        if(arrow)arrow.enabled=false;
    }
    void OnDisable(){if(building)Close();}
    void Update()
    {
        if(Time.timeScale<=0){if(building)Close();return;}
        WorldTick();
        var kb=Keyboard.current;var mouse=Mouse.current;
        if(kb==null || mouse==null || save.stats.IsDead || save.runManager.IsInDungeon ||
           !save.playerController.isActiveAndEnabled || !RefactoryUILayout.CanDraw(this))
        {if(building)Close();return;}
        if(!building)
        {
            if(!kb.nKey.wasPressedThisFrame || ConveyorSystem.HandlesInput || FactoryAutomationPanel.HandlesInput)return;
            building=true;selected=catalog[0];category=0;turn=0;
        }
        else if(kb.nKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.vKey.wasPressedThisFrame)
        {
            Close();
            // The conveyor controller reads V later in this same frame.
            if(kb.vKey.wasPressedThisFrame)exitFrame=-1;
            return;
        }
        ghost.enabled=arrow.enabled=false;
        var pixel=mouse.position.ReadValue();
        var cam=save.conveyors.worldCamera;
        // Keep the panel fixed while interacting with it. Tab switches sides.
        if(kb.tabKey.wasPressedThisFrame)panelRight=!panelRight;
        panelX=panelRight?RefactoryUILayout.Width-344:12;
        float px=pixel.x/RefactoryUILayout.Scale;
        if((px>=panelX-10 && px<panelX+342) || !cam.pixelRect.Contains(pixel))return;
        var local=Room.InverseTransformPoint(cam.ScreenToWorldPoint(new Vector3(pixel.x,pixel.y,
            Mathf.Abs(cam.transform.position.z-Room.position.z))));
        cursor=Vector2Int.FloorToInt((Vector2)local/S);
        if(kb.mKey.wasPressedThisFrame)SelectMove();
        if(mouse.rightButton.wasPressedThisFrame)
        {
            if(moving!=null){moving=null;selected=null;Note("Move cancelled");}
            else if(kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)Demolish();
            else Note("Shift + RMB to dismantle");
            return;
        }
        if(selected==null){status=Loc.T("M move / Shift + RMB remove");return;}
        if(kb.rKey.wasPressedThisFrame)turn=(turn+1)%4;
        var rect=Footprint(selected,cursor.x,cursor.y,turn);
        bool valid=IsClear(rect,selected,moving?.obj,out status);
        if(moving==null && !Affordable(selected.cost)){valid=false;status=Loc.T("Missing materials");}
        ghost.enabled=arrow.enabled=true;
        ghost.transform.position=arrow.transform.position=Center(rect);
        ghost.transform.localScale=new Vector3(rect.width*S/preview.bounds.size.x,rect.height*S/preview.bounds.size.y,1);
        ghost.color=valid?new Color(.2f,1,.65f,.7f):new Color(1,.17f,.11f,.8f);
        arrow.transform.rotation=Quaternion.Euler(0,0,-turn*90);
        if(mouse.leftButton.wasPressedThisFrame && valid)Place(rect);
    }
    float panelX=12;
    bool panelRight;
    string CostText(RecipeIngredient[] cost)
    {
        string text="";
        foreach(var c in cost)text+=c.itemId+" "+save.inventory.GetItemCount(c.itemId)+"/"+c.amount+"   ";
        return text;
    }
    void OnGUI()
    {
        if(!building || !RefactoryUILayout.CanDraw(this))return;
        using(RefactoryUILayout.Begin(this))
        {
            float x=panelX+12;
            GUI.Box(new Rect(panelX,10,332,776),Loc.T("REFACTORY     /     CONSTRUCTION     [N]"));
            Color background=GUI.backgroundColor;
            for(int i=0;i<Categories.Length;i++)
            {
                GUI.backgroundColor=category==i?Color.cyan:Color.gray;
                if(GUI.Button(new Rect(x+i%2*156,40+i/2*31,152,28),Categories[i]))
                { category=i;moving=null;selected=null;turn=0; }
            }
            GUI.backgroundColor=background;
            float y=139;
            foreach(var d in catalog)
            {
                if(Category(d.kind)!=category)continue;
                if(GUI.Button(new Rect(x,y,308,39),Loc.T(d.title)+((int)d.kind>=4 && d.kind!=Kind.Lab?"  I":"")+"   "+d.width+" x "+d.height))
                {selected=d;moving=null;turn=0;}
                Icon(d.icon,x+6,y+3,32);
                y+=41;
            }
            if(category==4)
            {
                GUI.Label(new Rect(x,y,308,28),"Conveyor  1 x 1    scrap "+save.inventory.GetItemCount("scrap")+"/"+save.conveyors.scrapCost);
                Icon(save.conveyors.straight,x,y+34,34);
                GUI.Label(new Rect(x+42,y+38,252,28),Loc.T("Press V for conveyor placement"));
            }
            GUI.Label(new Rect(x,390,310,26),selected==null?Loc.T("Select a plan or point at a machine + M"):
                (moving!=null?Loc.T("MOVE   "):Loc.T("BUILD   "))+Loc.T(selected.title)+"   /   "+turn*90+" deg");
            if(selected!=null)
                GUI.Label(new Rect(x,413,310,38),moving!=null?Loc.T("No cost / existing contents retained"):CostText(selected.cost));
            GUI.Label(new Rect(x,450,308,23),Loc.T("Clear cells on unlocked deck / keep paths open"));
            GUI.color=Color.cyan;
            GUI.Label(new Rect(x,475,310,25),Loc.T("EXPANSION     /     available : required"));
            GUI.color=Color.white;
            for(int i=0;i<3;i++)
            {
                bool active=(unlocked&(1<<i))!=0;
                float top=502+i*53;
                GUI.enabled=!active && moving==null && Affordable(zones[i].cost);
                if(GUI.Button(new Rect(x,top,308,27),(active?Loc.T("OPEN   "):Loc.T("UNLOCK   "))+Loc.T(zones[i].title)))Unlock(i);
                GUI.enabled=true;
                Icon(marker,x+4,top+3,20);
                GUI.Label(new Rect(x,top+26,310,24),active?Loc.T("Connected"):CostText(zones[i].cost));
            }
            GUI.Label(new Rect(x,664,313,72),Loc.T("LMB build   R rotate   M move   RMB cancel\nShift + RMB dismantle   Tab swap side\nN / Esc exit   V belts   H upgrade (I-III)"));
            GUI.color=Color.yellow;
            GUI.Label(new Rect(x,738,312,43),Loc.T(Time.unscaledTime<until?notice:status));
            GUI.color=Color.white;
        }
    }
    static void Icon(Sprite icon,float x,float y,float size)
    {
        if(!icon)return;
        Rect r=icon.rect;
        float w=icon.texture.width,h=icon.texture.height;
        GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),icon.texture,new Rect(r.x/w,r.y/h,r.width/w,r.height/h));
    }
}
