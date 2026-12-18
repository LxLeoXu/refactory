using UnityEngine;
using UnityEngine.InputSystem;

public class HUD : MonoBehaviour
{
    public PlayerStats playerStats;
    public FactoryPowerManager power;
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
        RefactoryUILayout.UserScale=uiScale*PolishOptions.UiScale;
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
            Panel(new Rect(12,12,276,140));GUI.Label(new Rect(24,18,250,25),Loc.T("HRAC"),heading);
            if(playerStats!=null)
            {
                bool low=playerStats.Health<=playerStats.maxHealth*.25f;
                Bar(new Rect(24,48,250,23),low?Loc.T("NIZKE HP"):"HP",playerStats.Health,playerStats.maxHealth,new Color(.85f,.22f,.23f));
                Bar(new Rect(24,78,250,23),playerStats.Hunger<=20?Loc.T("HLAD - DOPLN JEDLO"):Loc.T("JEDLO"),playerStats.Hunger,playerStats.maxHunger,new Color(.88f,.64f,.18f));
                GUI.Label(new Rect(24,112,250,24),Loc.T("PANCIER: ")+Mathf.RoundToInt(playerStats.armorReduction*100)+Loc.T(" % ochrany"),text);
            }
            if (power != null && power.generator != null && power.generator.ShowPanel)
            {
                var g = power.NearbyGenerator();
                bool near = g.InRange();
                var battery = power.NearbyBattery();
                bool storage = power.batteries.Length > 0;
                float height = 119 + (near ? 28 : 0) + (storage ? 59 : 0) + (battery != null ? 103 : 0);
                Panel(new Rect(12,160,276,height));
                GUI.Label(new Rect(24,166,254,24), Loc.T("ENERGIA  ")+g.rank.Name+" / "+Loc.T(g.generating?"ON":"OFF"),heading);
                Bar(new Rect(24,194,250,22),Loc.T("Stroje / zdroje"),power.Consumption,power.Generation + Mathf.Max(0,-power.StorageRate),
                    power.Shortage ? new Color(.8f,.34f,.09f) : new Color(.04f,.47f,.54f));
                GUI.Label(new Rect(24,220,256,22),$"{Loc.T("Generator:")} {power.Generation:0.#}    {Loc.T("Volne:")} {power.Available:0.#} PU",text);
                GUI.Label(new Rect(24,245,256,24),power.Shortage ? $"{Loc.T("CHYBA")} {power.Shortfall:0.#} {Loc.T("PU   /   Caka:")} {power.Waiting}" :
                    $"{Loc.T("Dopyt:")} {power.Demand:0.#} {Loc.T("PU    Stroje:")} {power.Connected}",text);
                float y = 273;
                if (near)
                {
                    GUI.Label(new Rect(24,y,256,24), g.generating ? Loc.T("[G] Vypnut generator") : Loc.T("[G] Zapnut generator"),text);
                    y += 28;
                }
                if (storage)
                {
                    Bar(new Rect(24,y,250,22),Loc.T("Baterie EU"),power.TotalStored,power.TotalCapacity,new Color(.02f,.45f,.55f));
                    string flow = power.StorageRate > 0 ? Loc.T("Nabijanie") : power.StorageRate < 0 ? Loc.T("Vybijanie") : Loc.T("Bez prenosu");
                    GUI.Label(new Rect(24,y+25,256,22),$"{flow}   {Mathf.Abs(power.StorageRate):0.#} PU",text);
                    y += 59;
                }
                if (battery != null)
                {
                    float pct = 100 * battery.StoredEnergy / Mathf.Max(1, battery.Capacity);
                    GUI.Label(new Rect(24,y,250,22),Loc.T("BATERIA ")+battery.rank.Name+" / " + battery.Status, text);
                    GUI.Label(new Rect(24,y+23,250,22),$"{battery.StoredEnergy:0.#} / {battery.Capacity:0.#} EU    {pct:0} %",text);
                    GUI.Label(new Rect(24,y+46,250,22),$"{Loc.T("Prenos:")} {battery.Rate:+0.#;-0.#;0} PU",text);
                    GUI.Label(new Rect(24,y+69,250,22),battery.online ? Loc.T("[B] Vypnut bateriu") : Loc.T("[B] Zapnut bateriu"),text);
                }

            }
            var rect=InventoryRect;
            if(!inventoryVisible){GUI.Box(new Rect(rect.x,12,300,30),Loc.T("[TAB] Inventar"));}
            else
            {
                Panel(rect);GUI.Label(new Rect(rect.x+12,rect.y+6,276,24),Loc.T("INVENTAR [TAB]"),heading);
                GUI.Label(new Rect(rect.x+12,rect.y+33,276,24),inventory!=null?Loc.T("Sloty: ")+inventory.UsedSlots+" / "+inventory.capacity:Loc.T("Inventar nedostupny"),text);
                if(inventory!=null)
                {
                    int count=inventory.items.Count;
                    float listHeight=Mathf.Max(60,rect.height-190);
                    string foodToUse = null;
                    scroll=GUI.BeginScrollView(new Rect(rect.x+10,rect.y+62,280,listHeight),scroll,new Rect(0,0,258,Mathf.Max(listHeight,count*28)));
                    for(int i=0;i<count;i++)
                    {
                        var item=inventory.items[i];if(item==null)continue;
                        var data=ItemDatabase.Find(item.itemId);Color saved=GUI.contentColor;
                        GUI.contentColor=ItemDatabase.RarityColor(data?.rarity??ItemRarity.Common);
                        Rect row = new Rect(0,i*28,258,26);
                        var input = Event.current;
                        if (input.type == EventType.MouseDown && input.button == 1 && row.Contains(input.mousePosition)
                            && input.mousePosition.y >= scroll.y && input.mousePosition.y < scroll.y + listHeight)
                        {
                            selected = i;
                            if (data != null && data.IsFood) foodToUse = item.itemId;
                            input.Use();
                        }
                        if(GUI.Button(row,(selected==i?"> ":"")+ItemDatabase.DisplayName(item.itemId)+"  "+item.amount+"/"+ItemDatabase.StackLimit(item.itemId))){selected=i;GJGameMusic.Play(SoundCue.Click);}
                        GUI.contentColor=saved;
                    }
                    GUI.EndScrollView();
                    // Consume after iterating so the last item can safely remove its row.
                    if (foodToUse != null)
                    {
                        inventory.GetComponent<PlayerItemUse>()?.TryEatFood(foodToUse);
                        count = inventory.items.Count;
                    }
                    selected=Mathf.Clamp(selected,0,Mathf.Max(0,count-1));
                    if(count>0)
                    {
                        var item=inventory.items[selected];var data=ItemDatabase.Find(item.itemId);
                        float y=rect.y+68+listHeight;
                        GUI.Label(new Rect(rect.x+12,y,276,25),ItemDatabase.DisplayName(item.itemId),text);
                        GUI.Label(new Rect(rect.x+12,y+25,276,22),Loc.T(data?.type??"Item")+" / "+Loc.T((data?.rarity??ItemRarity.Common).ToString())+(data?.IsFood==true?"   /   "+Loc.T("RMB - Eat"):""),text);
                        GUI.Label(new Rect(rect.x+12,y+50,276,65),data?.DescriptionWithEffects??Loc.T("Predmet kompatibilny s povodnym inventarom."),detail);
                    }
                    else GUI.Label(new Rect(rect.x+12,rect.y+70,276,25),Loc.T("Batoh je prazdny."),text);
                }
            }
            int line=0;
            foreach(var notice in GameplayFeedback.Notices)
            {
                if(notice.until<Time.unscaledTime)continue;
                float width=Mathf.Min(530,RefactoryUILayout.Width-660);
                GUI.Box(new Rect((RefactoryUILayout.Width-width)*.5f,RefactoryUILayout.Height-200+line*34,width,30),notice.text);line++;
            }
        }
    }
    static void Panel(Rect r)
    {
        Color c=GUI.color;GUI.color=new Color(.05f,.07f,.11f,.94f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=new Color(.28f,.83f,.89f);GUI.DrawTexture(new Rect(r.x,r.y,r.width,2),Texture2D.whiteTexture);GUI.color=c;
    }
    void Bar(Rect r,string label,float value,float max,Color tint)
    {
        Color c=GUI.color;GUI.color=new Color(.2f,.22f,.25f);GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=tint;GUI.DrawTexture(new Rect(r.x,r.y,r.width*Mathf.Clamp01(value/Mathf.Max(1,max)),r.height),Texture2D.whiteTexture);GUI.color=c;
        GUI.Label(new Rect(r.x+5,r.y,r.width-10,r.height),label+": "+Mathf.CeilToInt(value)+" / "+Mathf.CeilToInt(max),text);
    }
}
