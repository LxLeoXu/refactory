using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent,DefaultExecutionOrder(-200)]
public sealed partial class ResearchManager : MonoBehaviour
{
    public RefactorySaveV030 save;
    public TextAsset definitions;
    public Sprite[] labArt,categoryArt,statusArt;
    [Min(1)] public float labWatts=20;
    public int priority;
    [Min(1)] public int dataValue=10;
    [Min(0)] public int expeditionReward=10;
    [Min(.5f)] public float interactionRange=2.5f;
    public ResearchLaboratory Lab {get;private set;}
    ResearchTree tree;
    public bool Busy=>tree!=null && tree.Busy;
    internal float LabProgress=>Busy?1-tree.Remaining/Mathf.Max(.01f,tree.Duration):0;
        public bool CompletedSignal=>tree!=null && tree.Ready;
    public bool IsResearched(string id)=>tree!=null && tree.Completed(id);
    public bool IsUnlocked(string key)=>tree!=null && tree.Unlocks(key);
    public int Points=>tree?.Points??0;
    public void AwardBoss(int amount)=>tree.AwardBoss(amount);
    bool open;
    int closedFrame=-1;
    public bool Check(out string issue)
    {
        try
        {
            bool Art(Sprite[] a,int n)=>a!=null && a.Length==n && a.All(s=>s!=null);
            if(!save || save.research!=this || !save.construction || !save.power || !save.rewards || !save.inventory ||
                !definitions || !Art(labArt,4) || !Art(categoryArt,6) || !Art(statusArt,4) ||
                !(labWatts>0 && labWatts<=1000000) || !(interactionRange>0) || dataValue<1 || expeditionReward<0 ||
                ItemDatabase.Find("research_data")==null || !RefactorySpriteCatalog.Load("ItemIcons/research_data"))
                throw new InvalidOperationException("Missing research assets, checkpoint, power or data item");
            var list=save.construction.catalog;
            if(list==null || list.Length!=(int)BaseConstruction.Kind.Lab+1 ||
               list[list.Length-1].kind!=BaseConstruction.Kind.Lab || !list[list.Length-1].icon)
                throw new InvalidOperationException("Missing laboratory construction plan");
            var test=LoadTree();
            issue=test.technologies.Length+" technologies";
            return true;
        }
        catch(Exception ex){issue=ex.Message;return false;}
    }
    ResearchTree LoadTree()
    {
        var result=new ResearchTree();
        JsonUtility.FromJsonOverwrite(definitions.text,result);
        result.Validate();
        return result;
    }
    void Awake()
    {
        if(!Check(out var error)){enabled=false;Debug.LogError(error,this);return;}
        tree=LoadTree();
        tree.Restore(null,save.rewards.SuccessCount,null);
        save.rewards.ExpeditionSucceeded+=OnSuccess;
        PreparePanel();
    }
    void OnEnable()=>RefactoryUILayout.RegisterModal(this,()=>open || closedFrame==Time.frameCount);
    void OnDisable(){open=false;}
    void OnDestroy(){if(save && save.rewards)save.rewards.ExpeditionSucceeded-=OnSuccess;}
    void OnSuccess(int number)
    {
        if(tree.Credit(number,expeditionReward) && expeditionReward>0)
            GameplayFeedback.Show(Loc.T("Research +")+expeditionReward+" RP");
    }
    public void Attach(GameObject obj,string id)
    {
        if(Lab)throw new InvalidOperationException("Only one research laboratory is supported");
        Lab=obj.AddComponent<ResearchLaboratory>();
        Lab.Bind(id,this);
    }
    public void Detach(){Lab=null;open=false;}
    public ResearchTree.State Capture()=>tree.Capture(Lab?Lab.Id:null,labWatts,priority);
    internal void ValidateCheckpoint(ResearchTree.State state,int successes,string labId)
    {
        (tree??LoadTree()).CheckState(state,successes,labId);
    }
    public void Validate(ResearchTree.State state,int successes)=>tree.CheckState(state,successes,Lab?Lab.Id:null);
    public void Restore(ResearchTree.State state,int successes)
    {
        tree.Restore(state,successes,Lab?Lab.Id:null);
        if(state!=null){labWatts=state.watts;priority=state.priority;}
    }
    bool Near=>Lab && !save.runManager.IsInDungeon && !save.stats.IsDead &&
        Vector2.Distance(save.stats.transform.position,Lab.transform.position)<=interactionRange;
    void Update()
    {
        if(Time.timeScale<=0){open=false;return;}
        if(Busy && Lab)
        {
            string id=tree.Active;
            if(tree.Advance(Time.deltaTime,Lab.Supplied))
            {
                var t=tree.Find(id);
                RefactorySaveV030.MarkChanged();
        GJGameMusic.Play(SoundCue.Research);
        GameplayFeedback.Show(Loc.T("Research complete / ")+Loc.T(t.title)+(t.bonus>0?" +"+t.bonus+" RP":""));
            }
        }
        var kb=Keyboard.current;
        if(!Near || kb==null || !save.playerController.isActiveAndEnabled || !RefactoryUILayout.CanDraw(this) ||
           FactoryAutomationPanel.HandlesInput || ConveyorSystem.HandlesInput)
        {open=false;return;}
        if(open && (kb.escapeKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame))
        {open=false;closedFrame=Time.frameCount;tree.Acknowledge();RefactorySaveV030.MarkChanged();return;}
        if(!open && kb.lKey.wasPressedThisFrame)
        {
            open=true;tree.Acknowledge();RefactorySaveV030.MarkChanged();
            if(Busy){selected=tree.Find(tree.Active);category=-1;}
        }
    }
}
