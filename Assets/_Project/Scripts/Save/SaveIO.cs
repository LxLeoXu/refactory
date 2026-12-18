using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class RefactorySaveV030
{
    [Range(1,12)] public int backupCount=3;
    [Range(.2f,5)] public float changeDelay=.8f;
    [Min(2)] public float periodicSeconds=20;
    public string LastSaved {get;private set;}
    public string SaveStatus=>status;
    public static bool Waiting {get;private set;}
    static RefactorySaveV030 owner;
    CheckpointFiles files;
    string expected, candidate, candidateToken,problem;
    bool saving,dirty,retry,closing,manualQueued;
    float due,nextPeriodic,manualAt;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearSession(){owner=null;Waiting=false;}

    static void Schema(Data d)
    {
        Need(d!=null && d.version>0,"Invalid checkpoint version");
        if(d.version>Version || d.revision>1)throw new NotSupportedException("Unsupported checkpoint version "+d.version+" / revision "+d.revision);
        Need(d.revision>=0 && (d.prototypeMask&~7)==0,"Invalid checkpoint extension");
        Need(d.hasConstruction || !(d.layout?.parts?.Count>0 || d.layout?.zones>0),"Hidden construction records");
        Need(d.hasOvermind || !(d.overmind?.wins>0 || d.overmind?.firstClaimed==true || d.overmind?.defeated==true),"Missing boss history flag");
        Need(d.hasResearch || !(d.researchState?.points>0 || d.researchState?.completed?.Count>0 ||
            !string.IsNullOrEmpty(d.researchState?.active)),"Missing research history flag");
        if(d.revision==1)
        {
            Need(d.hasOvermind && d.prototypeMask>=0,"Incomplete history");
            Need(!d.hasConstruction || d.hasPower && d.hasConveyors,"Incomplete factory registration");
            Need(d.machines!=null && d.machines.TrueForAll(m=>m!=null && m.configured),"Missing automation records");
        }
    }

    Data Decode(string text)
    {
        var envelope=JsonUtility.FromJson<Envelope>(text);
        Need(envelope!=null && !string.IsNullOrEmpty(envelope.payload) &&
            envelope.sha256==CheckpointFiles.Hash(envelope.payload),"Invalid checkpoint checksum");
        var d=JsonUtility.FromJson<Data>(envelope.payload);
        Schema(d);
        Migrate(d);
        Validate(d);
        return d;
    }

    // Decode and validate are read-only with respect to the scene and preferences.
    public string InspectFiles()
    {
        var reader=new CheckpointFiles(SavePath);
        var report=new StringBuilder("Read-only checkpoint inspection / "+SavePath);
        var paths=new List<string>();
        if(CheckpointFiles.Token(SavePath)!=null)paths.Add(SavePath);
        else report.AppendLine().Append("Primary missing");
        paths.AddRange(reader.Alternatives());
        foreach(var path in paths)
        {
            report.AppendLine().Append(Path.GetFileName(path)).Append(" / ");
            try
            {
                string text=CheckpointFiles.Read(path);
                var d=Decode(text);
                var raw=JsonUtility.FromJson<Data>(JsonUtility.FromJson<Envelope>(text).payload);
                report.Append("valid / layout ").Append(raw.version).Append(" -> ").Append(d.version)
                    .Append(" / revision ").Append(raw.revision).Append(" / machines ").Append(d.machines.Count)
                    .Append(" / parts ").Append(d.layout?.parts?.Count??0).Append(" / belts ").Append(d.belts?.tiles?.Count??0);
            }
            catch(Exception ex){report.Append("INVALID / ").Append(ex.Message);}
        }
        return report.ToString();
    }

    public bool CheckPolicy(out string message)
    {
        try
        {
            Need(backupCount>=1 && backupCount<=12 && ValidFloat(changeDelay,.2f,5) &&
                ValidFloat(autosaveSeconds,.5f,3600) && ValidFloat(periodicSeconds,2,86400),"Check backup count and autosave intervals");
            var p=Project(new Data());
            Need(p.machines.Count==machines.Length && (!power || p.cells.Count==power.batteries.Length),"Starter roster mismatch");
            foreach(var m in machines)Need(p.machines.TryGetValue(MachineKey(m),out var found) && found==m,"Missing persistent ID "+MachineKey(m));
            message="Checkpoint layouts 1-3 / revision 1 / stable starter IDs / "+backupCount+" backups";
            return true;
        }
        catch(Exception ex){message=ex.Message;return false;}
    }

    void Start()
    {
        savePath=SavePath;
        if(owner && owner!=this){enabled=false;Debug.LogError("Duplicate checkpoint component",this);return;}
        owner=this;
        try
        {
            if(!CheckSetup(out var error) || !CheckPolicy(out error))throw new InvalidDataException(error);
            Need(AtBase() && upgrades.isActiveAndEnabled && rewards.isActiveAndEnabled,"Start LevelScene at the base with rewards and upgrades enabled");
            files=new CheckpointFiles(savePath);
            expected=CheckpointFiles.Token(savePath);
            Data loaded=null;
            try
            {
                if(expected!=null)
                {
                    loaded=Decode(CheckpointFiles.Read(savePath));
                    Need(expected==CheckpointFiles.Token(savePath),"Checkpoint changed while reading");
                }
                else if(files.Alternatives().Length>0)throw new InvalidDataException("Primary checkpoint missing");
            }
            catch(NotSupportedException){throw;}
            catch(Exception primary)
            {
                candidate=files.FindValid(p=>Decode(CheckpointFiles.Read(p)),m=>Debug.LogWarning(m,this));
                if(candidate==null)throw new InvalidDataException(primary.Message+" / no compatible backup found");
                candidateToken=CheckpointFiles.Token(candidate);
                Decode(CheckpointFiles.Read(candidate));
                Halt(primary.Message+"\nValidated recovery file: "+Path.GetFileName(candidate));
                return;
            }
            if(loaded!=null)
            {
                RestoreTransaction(loaded);
                LastSaved=File.GetLastWriteTime(savePath).ToString("g");
                Notify("CHECKPOINT LOADED");
            }
            else Notify("NEW BASE");
            EnableSaving();
            if(loaded==null)SaveNow(true);
        }
        catch(Exception ex){candidate=null;Halt(ex.Message);}
    }
    void Halt(string reason)
    {
        ready=false;Waiting=true;Time.timeScale=0;status="LOAD STOPPED";problem=reason;
        Debug.LogWarning("Checkpoint unchanged / "+reason,this);
    }
    void Recover()
    {
        try
        {
            Need(candidateToken!=null && candidateToken==CheckpointFiles.Token(candidate) &&
                expected==CheckpointFiles.Token(savePath),"Files changed. Reopen LevelScene.");
            string text=CheckpointFiles.Read(candidate);
            Need(candidateToken==CheckpointFiles.Token(candidate),"Recovery file changed");
            var d=Decode(text);
            RestoreTransaction(d,()=>expected=files.Commit(text,expected,true,backupCount,
                raw=>Decode(raw),m=>Debug.LogWarning(m,this)));
            candidate=null;Waiting=false;Time.timeScale=1;
            LastSaved=DateTime.Now.ToString("g");
            EnableSaving();Notify("BACKUP RECOVERED / original retained",9);
        }
        catch(Exception ex){Halt("Recovery stopped. "+ex.Message);}
    }

    void RestoreTransaction(Data incoming,Action finalize=null)
    {
        // Synchronous main-thread transaction. No Update or physics step can interleave.
        string snapshot=JsonUtility.ToJson(Capture());
        var previous=Decode(JsonUtility.ToJson(new Envelope{payload=snapshot,sha256=CheckpointFiles.Hash(snapshot)}));
        float oldScale=Time.timeScale;
        Time.timeScale=0;
        try
        {
            Install(incoming);
            committed=JsonUtility.ToJson(Capture());
            finalize?.Invoke();
        }
        catch
        {
            committed=null;
            Install(previous);
            throw;
        }
        finally{Time.timeScale=oldScale;}
        // Old prototype preferences are permanent, including unlocks made after a backup.
        try
        {
            for(int i=1;i<=3;i++)
        {
            var type=(FactoryWeapons.WeaponType)i;
            if((incoming.prototypeMask&(1<<(i-1)))!=0 && !FactoryPrototypeResearch.IsUnlocked(type))
                FactoryPrototypeResearch.Unlock(type);
        }
        }
        catch(Exception ex){Debug.LogError("Prototype preferences could not be synchronized. "+ex.Message,this);}
        RefreshInventory();
    }
    void Install(Data d)
    {
        if(construction)
        {
            if(d.hasConstruction)construction.Restore(d.layout,d.hasConveyors?d.belts:null);
            else construction.ResetLayout();
        }
        Apply(d);
        if(power){power.RefreshRoster();power.PreviewAllocation();}
        Need(CheckSetup(out var issue),issue);
    }

    void EnableSaving()
    {
        ready=true;
        runManager.BeforeLeaveBase+=SaveAtBoundary;
        inventory.OnInventoryChanged+=Changed;
        nextPeriodic=Time.unscaledTime+periodicSeconds;
    }
    public static void MarkChanged(){if(owner)owner.Changed();}
    void Changed()
    {
        if(!ready || saving || !AtBase())return;
        if(!dirty)due=Time.unscaledTime+changeDelay;
        dirty=true;
    }
    void LateUpdate()
    {
        if(owner!=this)return;
        var kb=Keyboard.current;
        if(Waiting)
        {
            if(candidate!=null && kb!=null && kb.ctrlKey.isPressed && kb.f10Key.wasPressedThisFrame)Recover();
            else if(kb!=null && kb.escapeKey.wasPressedThisFrame && Application.CanStreamedLevelBeLoaded("MainMenu"))
            {Waiting=false;Time.timeScale=1;UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");}
            return;
        }
        if(!ready || closing)return;
        bool current=InDungeon();
        float now=Time.unscaledTime;
        if(kb!=null && kb.f5Key.wasPressedThisFrame)
        {
            if(!AtBase() || !RefactoryUILayout.CanDraw(this) || FactoryAutomationPanel.HandlesInput)
                Notify("F5 / return to base and close panels");
            else {manualQueued=true;manualAt=now;Notify("SAVING...");}
        }
        if(AtBase() && (previousDungeon || (manualQueued && now>manualAt) ||
           (Time.timeScale>0 && !manualQueued && now>=nextWrite && (now>=nextPeriodic || dirty && now>=due))))
            SaveNow(manualQueued);
        previousDungeon=current;
    }

    void SaveNow(bool manual)
    {
        if(!ready || saving || !AtBase())return;
        saving=true;manualQueued=false;
        try
        {
            var payload=JsonUtility.ToJson(Capture());
            if(payload!=committed)
            {
                string raw=JsonUtility.ToJson(new Envelope{payload=payload,sha256=CheckpointFiles.Hash(payload)});
                expected=files.Commit(raw,expected,false,backupCount,text=>Decode(text),msg=>Debug.LogWarning(msg,this));
                committed=payload;writes++;LastSaved=DateTime.Now.ToString("g");
                if(manual || previousDungeon || retry)Notify("CHECKPOINT SAVED");
            }
            else if(manual || retry)Notify("CHECKPOINT UP TO DATE");
            dirty=retry=false;nextPeriodic=Time.unscaledTime+periodicSeconds;
            nextWrite=Time.unscaledTime+autosaveSeconds;
        }
        catch(Exception ex)
        {
            if(!retry)Debug.LogError("Save failed. Previous files retained. "+ex.Message,this);
            dirty=retry=true;nextWrite=Time.unscaledTime+Mathf.Max(10,autosaveSeconds);
            Notify("SAVE FAILED / check disk and Console / F5 retry",10);
        }
        finally{saving=false;}
    }
    private void SaveAtBoundary(){if(ready && AtBase())SaveNow(false);}
    public static void BeforePause(){if(owner && owner.dirty)owner.SaveAtBoundary();}
    public static void LeavingScene(){if(owner){owner.SaveAtBoundary();owner.closing=true;}}
    void OnApplicationPause(bool paused){if(paused)SaveAtBoundary();}
    void OnApplicationQuit(){SaveAtBoundary();closing=true;}
    void OnDisable()
    {
        if(owner!=this)return;
        if(runManager)runManager.BeforeLeaveBase-=SaveAtBoundary;
        if(inventory)inventory.OnInventoryChanged-=Changed;
        if(Waiting)Time.timeScale=1;
        Waiting=false;ready=false;owner=null;
    }
    void Notify(string message,float seconds=3)
    {status=message;noticeUntil=Time.unscaledTime+seconds;}
    void OnGUI()
    {
        if(owner!=this)return;
        if(Waiting)
        {
            GUI.depth=-2000;
            var style=new GUIStyle(GUI.skin.box){wordWrap=true,alignment=TextAnchor.MiddleCenter,fontSize=16};
            float width=Mathf.Min(Screen.width-24,720);
            GUI.Box(new Rect((Screen.width-width)/2,(Screen.height-300)/2,width,300),
                "LOAD STOPPED  /  SAVING DISABLED\n\n"+problem+"\n\n"+
                (candidate!=null?"Ctrl + F10   Restore this backup and preserve any damaged original\n":"")+
                "Esc   Main menu",style);
            return;
        }
        if(!ready || !showSaveNotice && !retry || InDungeon() || Time.timeScale<=0 ||
            !RefactoryUILayout.CanDraw(this) || !retry && Time.unscaledTime>noticeUntil)return;
        using(RefactoryUILayout.Begin(this))
            GUI.Box(new Rect((RefactoryUILayout.Width-540)/2,9,540,30),status+(LastSaved==null?"":"   /   "+LastSaved));
    }
}
