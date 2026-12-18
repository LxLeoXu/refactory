using System.Collections.Generic;
using UnityEngine;
using Tech=ResearchTree.Tech;
using Status=ResearchTree.Status;

public sealed partial class ResearchManager
{
    static readonly Color Ink=new Color(.055f,.077f,.116f);
    static readonly Color Steel=new Color(.105f,.145f,.20f);
    static readonly Color Cyan=new Color(.25f,.91f,.93f);
    static readonly Color Violet=new Color(.78f,.58f,1);
    static readonly Color[] Colors={new Color(.6f,.67f,.76f),Cyan,Violet,new Color(.45f,.95f,.6f)};
    readonly Dictionary<string,Rect> boxes=new Dictionary<string,Rect>();
    Tech selected;
    int category=-1;
    Vector2 scroll,content;
    GUIStyle body,heading,detail;
    void PreparePanel()
    {
        selected=tree.technologies[0];
        var counts=new int[tree.technologies.Length];
        foreach(var t in tree.technologies)counts[tree.Depth(t)]++;
        var offset=new int[counts.Length];
        int rows=0;
        foreach(var n in counts)rows=Mathf.Max(rows,n);
        content.y=Mathf.Max(365,rows*97+16);
        foreach(var t in tree.technologies)
        {
            int depth=tree.Depth(t);
            float y=(content.y-97*counts[depth])*.5f+offset[depth]++*97;
            var box=new Rect(12+301*depth,y+6,234,80);
            boxes.Add(t.id,box);
            content.x=Mathf.Max(content.x,box.xMax+16);
        }
    }
    static void Fill(Rect r,Color color)
    {
        Color old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
    }
    static void Icon(Sprite icon,float x,float y,float size)
    {
        GUI.DrawTexture(new Rect(x,y,size,size),icon.texture,ScaleMode.ScaleToFit,true);
    }
    void Label(float x,float y,float width,string text,Color color,GUIStyle style=null)
    {
        var old=GUI.color;GUI.color=color;
        GUI.Label(new Rect(x,y,width,26),text,style??body);
        GUI.color=old;
    }
    void OnGUI()
    {
        if(!Near || !RefactoryUILayout.CanDraw(this) || closedFrame==Time.frameCount)return;
        using(RefactoryUILayout.Begin(this))
        {
            if(!open)
            {
                GUI.Box(new Rect((RefactoryUILayout.Width-390)/2,340,390,34),
                    "[L]  Research Laboratory     "+Points+" RP     "+(Busy?(Lab.Supplied?"Working":"No power"):CompletedSignal?"Completed":"Idle"));
                return;
            }
            if(body==null)
            {
                body=new GUIStyle(GUI.skin.label){fontSize=14,alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
                body.normal.textColor=Color.white;
                heading=new GUIStyle(body){fontSize=18,fontStyle=FontStyle.Bold};
                detail=new GUIStyle(body){wordWrap=true,alignment=TextAnchor.UpperLeft};
            }
            GUI.BeginGroup(RefactoryUILayout.Centered(1160,708));
            try{Panel();}
            finally{GUI.EndGroup();}
        }
    }
    void Panel()
    {
        Fill(new Rect(0,0,1160,708),Ink);Fill(new Rect(0,0,1160,4),Cyan);
        Label(22,16,355,Loc.T("RESEARCH  /  LABORATORY"),Cyan,heading);
        Label(396,16,150,Points+" RP",Violet,heading);
        int stock=save.inventory.GetItemCount("research_data");
        GUI.enabled=stock>0;
        if(GUI.Button(new Rect(580,14,301,31),Loc.T("Convert 1 data  +")+dataValue+" RP    /    "+stock+Loc.T(" stored")))
            tree.ConvertData(save.inventory,dataValue);
        GUI.enabled=true;
        Label(951,15,186,Loc.T("[L] / Esc   Close"),Color.white);
        Fill(new Rect(20,57,1120,66),Steel);
        Label(34,63,512,Busy?Loc.T(tree.Find(tree.Active).title)+"    "+Mathf.CeilToInt(tree.Remaining)+Loc.T(" s remaining"):
            CompletedSignal?Loc.T("Research completed"):Loc.T("No active project"),Color.white);
        Label(770,63,354,Busy?(Lab.Supplied?Loc.T("Powered"):Loc.T("Paused / insufficient power"))+"    "+labWatts+" PU":Loc.T("Idle   /   0 PU"),Busy&&!Lab.Supplied?Color.yellow:Cyan);
        Fill(new Rect(36,98,1088,9),Ink);
        if(Busy)Fill(new Rect(36,98,1088*(1-tree.Remaining/tree.Duration),9),Violet);
        for(int i=-1;i<tree.categories.Length;i++)
        {
            float y=137+(i+1)*54;
            Rect tab=new Rect(20,y,231,49);
            Fill(tab,category==i?Steel:Ink);
            if(i>=0)Icon(categoryArt[i],28,y+11,26);
            Label(60,y+11,190,i<0?Loc.T("All technologies"):tree.categories[i],category==i?Cyan:Color.white);
            if(GUI.Button(tab,GUIContent.none,GUIStyle.none))
            {
                category=i;
                foreach(var t in tree.technologies)if(i<0 || t.category==i)
                {selected=t;scroll=boxes[t.id].position-new Vector2(220,110);break;}
            }
        }
        scroll=GUI.BeginScrollView(new Rect(264,137,876,386),scroll,new Rect(Vector2.zero,content));
        foreach(var t in tree.technologies)
        foreach(string id in t.requires)
        {
            var a=boxes[id];var b=boxes[t.id];
            float mid=(a.xMax+b.x)/2;
            var color=tree.Completed(id)?Cyan:new Color(.29f,.37f,.48f);
            Fill(new Rect(a.xMax,a.center.y,mid-a.xMax,2),color);
            Fill(new Rect(mid,Mathf.Min(a.center.y,b.center.y),2,Mathf.Abs(a.center.y-b.center.y)+2),color);
            Fill(new Rect(mid,b.center.y,b.x-mid,2),color);
        }
        foreach(var t in tree.technologies)
        {
            Rect r=boxes[t.id];var status=tree.GetStatus(t.id);
            var col=Colors[(int)status];
            bool highlight=t==selected;
            Fill(r,highlight?Violet:Steel);
            Fill(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),category<0 || category==t.category?Steel:Ink);
            Fill(new Rect(r.x,r.y,4,r.height),col);
            Label(r.x+12,r.y+2,218,Loc.T(t.title),Color.white);
            Icon(statusArt[(int)status],r.x+13,r.y+33,18);
            Label(r.x+38,r.y+29,174,Loc.T(status.ToString()),col);
            Label(r.x+12,r.y+51,209,t.cost+" RP     "+t.seconds+" s",Color.white);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){selected=t;category=t.category;}
        }
        GUI.EndScrollView();
        Fill(new Rect(20,536,1120,152),Steel);
        Icon(categoryArt[selected.category],36,550,30);
        Label(78,552,645,Loc.T(selected.title)+"   /   "+selected.cost+" RP   /   "+selected.seconds+" s",Cyan,heading);
        string parents="";
        foreach(var id in selected.requires)parents+=(parents.Length==0?"":" + ")+Loc.T(tree.Find(id).title);
        Label(36,584,790,Loc.T("Requires   ")+(parents.Length==0?Loc.T("None"):parents),Color.white);
        GUI.Label(new Rect(36,619,790,60),(selected.planned?Loc.T("PLANNED CONTENT   /   "):"")+Loc.T(selected.description),detail);
        var state=tree.GetStatus(selected.id);
        string action=state!=Status.Available?Loc.T(state.ToString()):Busy?Loc.T("Project in progress"):
            Points<selected.cost?Loc.T("Need ")+(selected.cost-Points)+" RP":Loc.T("Start research");
        GUI.enabled=!Busy && state==Status.Available && Points>=selected.cost;
        if(GUI.Button(new Rect(848,581,264,48),action)){GJGameMusic.Play(tree.Start(selected.id)?SoundCue.Success:SoundCue.Invalid);RefactorySaveV030.MarkChanged();}
        GUI.enabled=true;
        Label(848,641,278,Loc.T("Successful expedition  +")+expeditionReward+" RP",Color.white);
    }
}
