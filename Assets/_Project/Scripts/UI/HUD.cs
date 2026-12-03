using UnityEngine;
using UnityEngine.InputSystem;

public class HUD : MonoBehaviour
{
    public PlayerStats playerStats;
    public Inventory inventory;
    public bool inventoryVisible = true;
    public float uiScale = 1f;
    static HUD active;
    Vector2 scroll;
    int selected;
    GUIStyle heading, text, detail;
    Rect InventoryRect => new Rect(RefactoryUILayout.Width-312,12,300,Mathf.Min(460,RefactoryUILayout.Height-300));
    public static bool PointerOverInventory
    {
        get
        {
            if(active==null || !active.isActiveAndEnabled || !active.inventoryVisible || Mouse.current==null)return false;
            var pos=Mouse.current.position.ReadValue();pos.y=Screen.height-pos.y;pos/=RefactoryUILayout.Scale;
            return active.InventoryRect.Contains(pos);
        }
    }
    void Awake()
    {
        active=this;
        var player=GameObject.FindGameObjectWithTag("Player");
        if(player!=null){if(playerStats==null)playerStats=player.GetComponent<PlayerStats>();if(inventory==null)inventory=player.GetComponent<Inventory>();}
    }
    void OnDestroy(){if(active==this)active=null;}
    void Update()
    {
        RefactoryUILayout.UserScale=uiScale;
        if(RefactoryUILayout.CanDraw(this) && Keyboard.current!=null && Keyboard.current.tabKey.wasPressedThisFrame) inventoryVisible=!inventoryVisible;
    }
    void OnGUI()
    {
        if(!RefactoryUILayout.CanDraw(this))return;
        using(RefactoryUILayout.Begin(this))
        {
            if(heading==null)
            {
                heading=new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold};
                text=new GUIStyle(GUI.skin.label){fontSize=14};
                detail=new GUIStyle(text){wordWrap=true};
            }
            Panel(new Rect(12,12,276,140));GUI.Label(new Rect(24,18,250,25),"HRAC",heading);
            if(playerStats!=null)
            {
                bool low=playerStats.Health<=playerStats.maxHealth*.25f;
                Bar(new Rect(24,48,250,23),low?"NIZKE HP":"HP",playerStats.Health,playerStats.maxHealth,new Color(.85f,.22f,.23f));
                Bar(new Rect(24,78,250,23),playerStats.Hunger<=20?"HLAD - DOPLN JEDLO":"JEDLO",playerStats.Hunger,playerStats.maxHunger,new Color(.88f,.64f,.18f));
                GUI.Label(new Rect(24,112,250,24),"PANCIER: "+Mathf.RoundToInt(playerStats.armorReduction*100)+" % ochrany",text);
            }
            var rect=InventoryRect;
            if(!inventoryVisible){GUI.Box(new Rect(rect.x,12,300,30),"[TAB] Inventar");}
            else
            {
                Panel(rect);GUI.Label(new Rect(rect.x+12,rect.y+6,276,24),"INVENTAR [TAB]",heading);
                GUI.Label(new Rect(rect.x+12,rect.y+33,276,24),inventory!=null?"Sloty: "+inventory.UsedSlots+" / "+inventory.capacity:"Inventar nedostupny",text);
                if(inventory!=null)
                {
                    int count=inventory.items.Count;
                    float listHeight=Mathf.Max(60,rect.height-190);
                    scroll=GUI.BeginScrollView(new Rect(rect.x+10,rect.y+62,280,listHeight),scroll,new Rect(0,0,258,Mathf.Max(listHeight,count*28)));
                    for(int i=0;i<count;i++)
                    {
                        var item=inventory.items[i];if(item==null)continue;
                        var data=ItemDatabase.Find(item.itemId);Color saved=GUI.contentColor;
                        GUI.contentColor=ItemDatabase.RarityColor(data?.rarity??ItemRarity.Common);
                        if(GUI.Button(new Rect(0,i*28,258,26),(selected==i?"> ":"")+ItemDatabase.DisplayName(item.itemId)+"  "+item.amount+"/"+ItemDatabase.StackLimit(item.itemId)))selected=i;
                        GUI.contentColor=saved;
                    }
                    GUI.EndScrollView();
                    selected=Mathf.Clamp(selected,0,Mathf.Max(0,count-1));
                    if(count>0)
                    {
                        var item=inventory.items[selected];var data=ItemDatabase.Find(item.itemId);
                        float y=rect.y+68+listHeight;
                        GUI.Label(new Rect(rect.x+12,y,276,25),ItemDatabase.DisplayName(item.itemId),text);
                        GUI.Label(new Rect(rect.x+12,y+25,276,22),(data?.type??"Item")+" / "+(data?.rarity??ItemRarity.Common),text);
                        GUI.Label(new Rect(rect.x+12,y+50,276,65),data?.description??"Predmet kompatibilny s povodnym inventarom.",detail);
                    }
                    else GUI.Label(new Rect(rect.x+12,rect.y+70,276,25),"Batoh je prazdny.",text);
                }
            }
            int line=0;
            foreach(var notice in GameplayFeedback.Notices)
            {
                if(notice.until<Time.unscaledTime)continue;
                float width=Mathf.Min(530,RefactoryUILayout.Width-660);
                GUI.Box(new Rect((RefactoryUILayout.Width-width)*.5f,88+line*34,width,30),notice.text);line++;
            }
        }
    }
    static void Panel(Rect r)
    {
        Color c=GUI.color;GUI.color=new Color(.05f,.07f,.11f,.94f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=c;
    }
    void Bar(Rect r,string label,float value,float max,Color tint)
    {
        Color c=GUI.color;GUI.color=new Color(.2f,.22f,.25f);GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=tint;GUI.DrawTexture(new Rect(r.x,r.y,r.width*Mathf.Clamp01(value/Mathf.Max(1,max)),r.height),Texture2D.whiteTexture);GUI.color=c;
        GUI.Label(new Rect(r.x+5,r.y,r.width-10,r.height),label+": "+Mathf.CeilToInt(value)+" / "+Mathf.CeilToInt(max),text);
    }
}
