using UnityEngine;

internal static class IndustrialTrim
{
    internal static SpriteRenderer Place(Transform parent,string key,Vector3 position,float width,int order)
    {
        var sr=new GameObject("Detail "+key).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent,false);sr.transform.localPosition=position;
        sr.sprite=RefactorySpriteCatalog.Load("Trim/"+key);
        sr.sortingOrder=order;
        if(sr.sprite)
        {
            float k=width/sr.sprite.bounds.size.x;
            var scale=parent.lossyScale;
            sr.transform.localScale=new Vector3(k/Mathf.Max(.001f,Mathf.Abs(scale.x)),k/Mathf.Max(.001f,Mathf.Abs(scale.y)),1);
        }
        return sr;
    }
    public static void Base(Transform baseRoom)
    {
        foreach(Transform wall in baseRoom)
        {
            if(!wall.name.StartsWith("Wall_") || !wall.TryGetComponent<BoxCollider2D>(out var col))continue;
            var b=col.bounds;
            bool vertical=b.size.y>b.size.x;
            float size=vertical?b.size.y:b.size.x;
            if(size<4)continue;
            for(int i=-1;i<=1;i++)
            {
                var sr=Place(wall,i==0?"Vent":"Pipe",wall.InverseTransformPoint(b.center+(vertical?Vector3.up:Vector3.right)*size*.3f*i),i==0?.74f:1.55f,2);
                if(vertical && i!=0)
                {
                    sr.transform.localRotation=Quaternion.Euler(0,0,90);
                    var scale=sr.transform.localScale;sr.transform.localScale=new Vector3(scale.y,scale.x,1);
                }
                sr.color=new Color(.91f,.95f,1,.84f);
            }
        }
    }
    public static Color Tint(ProductionStatus state,bool ready)
    {
        switch(state)
        {
            case ProductionStatus.Disabled:case ProductionStatus.Offline:return new Color(.47f,.51f,.57f);
            case ProductionStatus.Power:return new Color(1,.32f,.22f);
            case ProductionStatus.Output:case ProductionStatus.Invalid:return new Color(1,.54f,.13f);
            case ProductionStatus.Running:return new Color(.22f,.93f,1);
        }
        return ready?new Color(.38f,1,.61f):new Color(.52f,.67f,.8f);
    }
}

// One small readout owned by the existing visual component. No independent Update.
internal sealed class StatusStrip
{
    SpriteRenderer plate,bar;
    float next;
    bool working;
    public void Draw(Transform target,Color color,float fill,bool running)
    {
        if(!plate)
        {
            plate=IndustrialTrim.Place(target,"Meter",Vector3.zero,1,6);
            plate.transform.position=target.position+Vector3.down*.68f;
            var scale=plate.transform.localScale;scale.y*=.09f;plate.transform.localScale=scale;
            plate.color=new Color(.045f,.06f,.115f);
            bar=IndustrialTrim.Place(plate.transform,"Meter",Vector3.zero,1,7);
        }
        var span=Mathf.Clamp(fill,.08f,.96f);
        bar.transform.localScale=new Vector3(span,.58f,1);
        bar.transform.localPosition=new Vector3((span-.96f)*.1f,0,0);
        bar.color=color;
        if(running && !working)GJGameMusic.Play(SoundCue.Start,target.position);
        if(running && Time.time>next && plate.isVisible)
        {
            next=Time.time+1.6f;
            RefactoryCombatFeelV030.Fx(target.position+new Vector3(.3f,.49f,0),color,2);
        }
        working=running;
    }
}
