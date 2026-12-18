using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[DisallowMultipleComponent, DefaultExecutionOrder(-300)]
public sealed class FactoryAutomationPanel : MonoBehaviour
{
    public RefactorySaveV030 save;
    public Sprite autoIcon, manualIcon, inputIcon, outputIcon, blockedIcon, powerIcon, filterIcon;
    static FactoryAutomationPanel current;
    bool open, stats;
    int closedFrame = -1;
    FactoryMachine machine;
    RefactoryRefineryV030 refinery;
    GUIStyle text, title, small;
    Vector2 scroll;
    string limit;
    public static bool Installed => current != null && current.isActiveAndEnabled;
    public static bool HandlesInput => Installed && (current.open || current.closedFrame==Time.frameCount);

    void OnEnable()
    {
        current=this;
        RefactoryUILayout.RegisterModal(this,()=>open);
    }

    void OnDisable()
    {
        open=false;
        if (current==this) current=null;
    }

    bool Pick()
    {
        machine=null;
        refinery=null;
        float best=float.MaxValue;
        Vector2 pos=save.stats.transform.position;
        foreach(var m in save.machines)
        {
            if (!m.SupportsAutomation || !m.isActiveAndEnabled) continue;
            float distance=Vector2.Distance(m.transform.position,pos);
            if (distance<=m.interactionRange && distance<best) { best=distance;machine=m; }
        }
        var r=save.refinery;
        if (r!=null && r.isActiveAndEnabled)
        {
            float distance=Vector2.Distance(r.transform.position,pos);
            if (distance<=r.interactionRange && distance<best) { machine=null;refinery=r; }
        }
        return machine!=null || refinery!=null;
    }

    ProductionControl Control => machine!=null ? machine.control : refinery.control;

    void Update()
    {
        var kb=Keyboard.current;
        if (save==null || kb==null || !RefactoryUILayout.CanDraw(this) || save.runManager.IsInDungeon ||
            save.stats.IsDead || !save.playerController.isActiveAndEnabled)
        {
            open=false;
            return;
        }
        if (open && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame || kb.f8Key.wasPressedThisFrame))
        {
            open=false;closedFrame=Time.frameCount;
            return;
        }
        if (open) return;
        stats=kb.f8Key.wasPressedThisFrame;
        if (!stats && (!kb.pKey.wasPressedThisFrame || !Pick())) return;
        open=true;
        scroll=Vector2.zero;
        if (!stats) limit=Control.limit.ToString();
    }

    static void Fill(Rect r,Color color)
    {
        var before=GUI.color;
        GUI.color=color;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=before;
    }

    void Icon(Sprite icon,float x,float y)
    {
        if (icon==null) return;
        var t=icon.texture;
        var r=icon.textureRect;
        GUI.DrawTextureWithTexCoords(new Rect(x,y,24,24),t,new Rect(r.x/t.width,r.y/t.height,r.width/t.width,r.height/t.height));
    }

    void OnGUI()
    {
        if (!open || !RefactoryUILayout.CanDraw(this)) return;
        using (RefactoryUILayout.Begin(this))
        {
            if (text==null)
            {
                text=new GUIStyle(GUI.skin.label){fontSize=16,alignment=TextAnchor.MiddleLeft};
                title=new GUIStyle(text){fontSize=20,fontStyle=FontStyle.Bold};
                small=new GUIStyle(text){fontSize=14};
            }
            var panel=RefactoryUILayout.Centered(760,stats?442:608);
            Fill(panel,new Color(.055f,.09f,.13f,.99f));
            GUI.BeginGroup(panel);
            Fill(new Rect(0,0,760,4),new Color(.98f,.7f,.17f));
            GUI.Label(new Rect(24,13,570,34),stats?Loc.T("TOVAREN   /   STATISTIKY"):machine!=null?Loc.T(machine.machineName)+"  "+machine.rank.Name+"  / H":Loc.T("Refinery  ")+refinery.rank.Name+"  / H",title);
            if (GUI.Button(new Rect(610,15,126,30),Loc.T("Zavriet  [Esc]"))) { open=false; closedFrame=Time.frameCount; }
            if (stats) DrawStats(); else DrawControls();
            GUI.EndGroup();
        }
    }

    internal static string Reason(ProductionStatus status)
    {
        switch (status)
        {
            case ProductionStatus.Disabled:return Loc.T("Vypnute");
            case ProductionStatus.Limit:return Loc.T("Limit dosiahnuty alebo davka presahuje limit");
            case ProductionStatus.Output:return Loc.T("Nedostatok miesta na vystupe");
            case ProductionStatus.Ingredients:return Loc.T("Caka na suroviny na vstupe");
            case ProductionStatus.Power:return Loc.T("Caka na elektrinu");
            case ProductionStatus.Offline:return Loc.T("Stroj nie je pripojeny");
            case ProductionStatus.Running:return Loc.T("Prebieha vyroba");
            case ProductionStatus.Invalid:return Loc.T("Neplatny recept");
            case ProductionStatus.Manual:return Loc.T("Rucne spustenie pri stroji");
            default:return Loc.T("Pripravene");
        }
    }

    void DrawControls()
    {
        var c=Control;
        var station=machine!=null ? machine.Station : null;
        bool active=machine!=null?machine.IsProducing:refinery.Processing;
        int available=machine!=null?machine.AvailableOutput:refinery.AvailableOutput;
        var inbox=machine!=null?machine.Inbox:refinery.Inbox;
        var recipe=machine!=null?machine.GetRecipe():refinery.FindRecipe();
        var status=machine!=null?machine.Status:refinery.Status;
        var load=machine!=null?(IFactoryLoad)machine:refinery;
        float time=machine!=null?machine.SecondsLeft:refinery.SecondsLeft;
        float duration=machine!=null?machine.Duration:refinery.Duration;
        Color indicator=status==ProductionStatus.Running?Color.green:status==ProductionStatus.Ingredients?Color.yellow:
            status==ProductionStatus.Power?Color.red:status==ProductionStatus.Output?new Color(1,.48f,.1f):Color.gray;
        Icon(c.mode==ProductionMode.Automatic?autoIcon:manualIcon,24,60);
        c.mode=(ProductionMode)GUI.Toolbar(new Rect(60,56,410,33),(int)c.mode,new[]{Loc.T("Manual"),Loc.T("Automatic"),Loc.T("Disabled")});
        GUI.Label(new Rect(490,56,250,33),load.RequestingPower?(load.Supplied?$"{Loc.T("Napajanie")}  {load.DemandUnits:0.#} PU":Loc.T("Bez prudu")):Loc.T("Odber  0 PU"),text);
        bool enabled=GUI.enabled;
        GUI.enabled=enabled && station!=null && !active && available==0 && !c.recipeLocked;
        if (GUI.Button(new Rect(24,104,38,32),"<")) station.Cycle(-1);
        if (GUI.Button(new Rect(418,104,38,32),">")) station.Cycle(1);
        GUI.enabled=enabled;
        GUI.Label(new Rect(78,104,335,32),recipe==null?"-":$"{recipe.resultAmount}x {ItemDatabase.DisplayName(recipe.resultItemId)}   /   {duration:0.#} s",text);
        c.recipeLocked=GUI.Toggle(new Rect(480,111,250,26),c.recipeLocked,Loc.T(" Zamknut recept"));
        if(GUI.changed)RefactorySaveV030.MarkChanged();
        Fill(new Rect(24,151,712,10),new Color(.16f,.22f,.28f));
        Fill(new Rect(24,151,712*(active?Mathf.Clamp01(1-time/Mathf.Max(.1f,duration)):0),10),indicator);
        Icon(status==ProductionStatus.Power?powerIcon:status==ProductionStatus.Running?autoIcon:blockedIcon,24,174);
        Fill(new Rect(54,176,4,20),indicator);
        GUI.Label(new Rect(65,171,480,30),Reason(status),text);
        GUI.Label(new Rect(550,171,190,30),$"{time:0.0} s"+(refinery!=null?$"   {Loc.T("Front:")} {refinery.Queued}":""),text);
        GUI.Label(new Rect(24,209,340,30),$"{Loc.T("Auto limit (0 = bez limitu)")}    {c.towardLimit} / {c.limit}",small);
        limit=GUI.TextField(new Rect(370,210,90,28),limit,8);
        if (GUI.Button(new Rect(470,209,106,30),Loc.T("Nastavit")) && int.TryParse(limit,out int n) && n>=0) {c.limit=n;RefactorySaveV030.MarkChanged();}
        if (GUI.Button(new Rect(586,209,150,30),Loc.T("Vynulovat pocitadlo"))) {c.towardLimit=0;RefactorySaveV030.MarkChanged();}

        Icon(inputIcon,24,256); Icon(outputIcon,398,256);
        GUI.Label(new Rect(56,251,300,32),$"{Loc.T("VSTUP")}   {inbox.Total} / {c.inputCapacity}",text);
        GUI.Label(new Rect(430,251,300,32),$"{Loc.T("VYSTUP")}   {available} / {c.outputCapacity}",text);
        scroll=GUI.BeginScrollView(new Rect(24,287,345,125),scroll,new Rect(0,0,321,Mathf.Max(125,27*inbox.items.Count)));
        int i=0;
        foreach (var pair in inbox.items)
            GUI.Label(new Rect(0,27*i++,315,26),ItemDatabase.DisplayName(pair.Key)+"   x"+pair.Value,small);
        if (i==0) GUI.Label(new Rect(0,0,315,26),Loc.T("Prazdny"),small);
        GUI.EndScrollView();
        GUI.Label(new Rect(398,287,335,30),available==0?Loc.T("Prazdny"):ItemDatabase.DisplayName(machine!=null?machine.OutputId:refinery.OutputId)+"   x"+available,text);
        if (GUI.Button(new Rect(398,325,160,29),Loc.T("Vyzdvihnut vystup")))
        {
            if (machine!=null) machine.CollectItem(); else refinery.CollectOutput();
        }
        if (GUI.Button(new Rect(398,361,160,29),Loc.T("Vyzdvihnut vstup"))) inbox.Recover(save.inventory);
        Icon(filterIcon,24,420);
        GUI.Label(new Rect(56,415,680,33),Loc.T("FILTER   /   prazdny vyber povoli vsetky kompatibilne polozky"),small);
        if (recipe!=null)
        {
            float x=24;
            foreach (var ing in recipe.ingredients)
            {
                if (GUI.Button(new Rect(x,455,167,30),$"+1 {ItemDatabase.DisplayName(ing.itemId)}  ({ing.amount})") &&
                    save.inventory.HasItem(ing.itemId,1) && c.Receive(inbox,recipe,ing.itemId,false) &&
                    save.inventory.RemoveItem(ing.itemId,1)) c.Receive(inbox,recipe,ing.itemId,true);
                Toggle(c.inputIds,ing.itemId,x,492);
                x+=175;
            }
            Toggle(c.outputIds,recipe.resultItemId,398,492);
        }
        if (GUI.Button(new Rect(578,490,158,29),Loc.T("Zrusit filtre"))) { c.inputIds.Clear(); c.outputIds.Clear();RefactorySaveV030.MarkChanged(); }
        GUI.Label(new Rect(24,533,710,27),Loc.T("V zatvorke je spotreba na davku. Automatika pouziva iba vstup stroja."),small);
        GUI.Label(new Rect(24,562,710,27),Loc.T("Recept mozes zmenit po dokonceni davky a vyzdvihnuti vystupu.    [F8] Statistiky"),small);
    }

    void Toggle(List<string> ids,string id,float x,float y)
    {
        bool had=ids.Contains(id);
        bool want=GUI.Toggle(new Rect(x,y,173,26),had," "+ItemDatabase.DisplayName(id));
        if(want!=had)RefactorySaveV030.MarkChanged();
        if (want && !had) ids.Add(id);
        if (!want && had) ids.Remove(id);
    }

    Vector2 statsScroll;
    void DrawStats()
    {
        GUI.Label(new Rect(24,54,160,30),Loc.T("Stroj"),text);
        GUI.Label(new Rect(200,54,540,30),Loc.T("Kusy          Cykly         Chod (s)         Idle (s)         Bez prudu (s)"),text);
        statsScroll=GUI.BeginScrollView(new Rect(0,89,760,253),statsScroll,
            new Rect(0,0,736,Mathf.Max(253,37*(save.machines.Length+1))));
        float y=0;
        long total=0, cycles=0;
        foreach (var m in save.machines)
        {
            if (!m.SupportsAutomation) continue;
            string id=m.constructionId;
            string suffix=id!=null && id.StartsWith("built:",System.StringComparison.Ordinal) ? " #"+id.Substring(id.Length-5) : "";
            Row(m.rank.Name+" "+Loc.T(m.machineName)+suffix,m.control,y);
            total+=m.control.produced; cycles+=m.control.cycles; y+=37;
        }
        if (save.refinery!=null)
        {
            var c=save.refinery.control;
            Row(save.refinery.rank.Name+Loc.T(" Refinery"),c,y); total+=c.produced;cycles+=c.cycles;
        }
        GUI.EndScrollView();
        GUI.Label(new Rect(24,350,706,30),$"{Loc.T("Vyrobene:")} {total}     {Loc.T("Cykly:")} {cycles}     {Loc.T("Dorucene pasmi:")} {save.conveyors.Delivered}",text);
        GUI.Label(new Rect(24,389,706,28),Loc.T("Pocita sa kazde dorucenie na cielovy port, nie presun medzi dielmi."),small);
    }

    void Row(string name,ProductionControl c,float y)
    {
        Fill(new Rect(24,y,712,34),new Color(.1f,.15f,.2f));
        GUI.Label(new Rect(32,y,165,32),name,small);
        GUI.Label(new Rect(200,y,80,32),c.produced.ToString(),small);
        GUI.Label(new Rect(285,y,80,32),c.cycles.ToString(),small);
        GUI.Label(new Rect(376,y,108,32),c.operating.ToString("0.0"),small);
        GUI.Label(new Rect(484,y,108,32),c.idle.ToString("0.0"),small);
        GUI.Label(new Rect(590,y,140,32),c.unpowered.ToString("0.0"),small);
    }
}
