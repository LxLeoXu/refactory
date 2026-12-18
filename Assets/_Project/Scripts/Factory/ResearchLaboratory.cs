using UnityEngine;

// A laboratory is a construction part and a grid load. It has no production inventory.
public sealed class ResearchLaboratory : MonoBehaviour, IFactoryLoad
{
    public string Id { get; private set; }
    ResearchManager manager;
    SpriteRenderer display;
    public void Bind(string id,ResearchManager owner)
    {
        manager=owner;Id=id;display=GetComponent<SpriteRenderer>();
        display.sprite=owner.labArt[0];
    }
    public bool Supplied { get; set; }
    public bool RequestingPower => isActiveAndEnabled && manager && manager.isActiveAndEnabled && manager.Busy;
    public float DemandUnits => manager.labWatts;
    public int Priority => manager.priority;
    readonly StatusStrip strip=new StatusStrip();
    void LateUpdate()
    {
        if(!manager)return;
        int state=manager.Busy?(Supplied?1:3):manager.CompletedSignal?2:0;
        if(display.sprite!=manager.labArt[state])display.sprite=manager.labArt[state];
        strip.Draw(transform,state==3?Color.red:state==2?Color.green:state==1?Color.cyan:Color.gray,state==2?1:state==0?.15f:manager.LabProgress,state==1);
    }
}
