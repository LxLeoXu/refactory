using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public static class PolishOptions
{
    public static readonly string[] Names={"Master","Music","Effects","Ambient","Interface","Camera smoothing"};
    static readonly string[] Keys={"RF.Master","MusicVolume","RF.Effects","RF.Ambient","RF.UI","RF.Smooth"};
    public static readonly float[] Level=new float[6];
    public static bool Shake,Reduced;
    public static void Load()
    {
        for(int i=0;i<6;i++)Level[i]=Mathf.Clamp01(PlayerPrefs.GetFloat(Keys[i],i==5?.5f:1));
        Shake=PlayerPrefs.GetInt("RF.Shake",1)!=0;
        Reduced=PlayerPrefs.GetInt("RF.Reduce",0)!=0;
    }
    public static void Set(int i,float v)
    {
        if(i==6){Shake=!Shake;PlayerPrefs.SetInt("RF.Shake",Shake?1:0);}
        else if(i==7){Reduced=!Reduced;PlayerPrefs.SetInt("RF.Reduce",Reduced?1:0);}
        else PlayerPrefs.SetFloat(Keys[i],Level[i]=Mathf.Clamp01(v));
    }
    public static float Gain(int channel)=>Level[0]*Level[channel];
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init(){Load();LoadDisplay();}

    // Display. Unity itself remembers the window mode and resolution between launches.
    static readonly int[] FpsSteps={0,30,60,120,144,165,240};
    static readonly float[] Scales={.75f,.85f,1,1.15f,1.35f};
    public static bool VSync{get;private set;}
    public static int FpsLimit{get;private set;}
    public static float UiScale{get;private set;}=1;
    public static bool Fullscreen{get;private set;}
    static Vector2Int size;
    public static string ResolutionName=>size.x+" x "+size.y;
    static void LoadDisplay()
    {
        VSync=PlayerPrefs.GetInt("RF.VSync",1)!=0;
        FpsLimit=Mathf.Max(0,PlayerPrefs.GetInt("RF.Fps",0));
        UiScale=Mathf.Clamp(PlayerPrefs.GetFloat("RF.UiScale",1),Scales[0],Scales[Scales.Length-1]);
        Fullscreen=Screen.fullScreen;
        size=new Vector2Int(Screen.width,Screen.height);
        ApplyFrames();
    }
    static void ApplyFrames()
    {
        QualitySettings.vSyncCount=VSync?1:0;
        Application.targetFrameRate=VSync || FpsLimit==0?-1:FpsLimit;
    }
    static void ApplyWindow()=>Screen.SetResolution(size.x,size.y,Fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
    public static void SetVSync(bool on){VSync=on;PlayerPrefs.SetInt("RF.VSync",on?1:0);ApplyFrames();}
    public static void StepFps(int by)
    {
        if(VSync)return;
        int at=Mathf.Max(0,System.Array.IndexOf(FpsSteps,FpsLimit));
        FpsLimit=FpsSteps[(at+by+FpsSteps.Length)%FpsSteps.Length];
        PlayerPrefs.SetInt("RF.Fps",FpsLimit);ApplyFrames();
    }
    public static void StepUiScale(int by)
    {
        int at=2;
        for(int i=0;i<Scales.Length;i++)if(Mathf.Abs(Scales[i]-UiScale)<.01f)at=i;
        UiScale=Scales[Mathf.Clamp(at+by,0,Scales.Length-1)];
        PlayerPrefs.SetFloat("RF.UiScale",UiScale);
    }
    public static void SetFullscreen(bool on){Fullscreen=on;ApplyWindow();}
    public static void StepResolution(int by)
    {
        var list=new System.Collections.Generic.List<Vector2Int>();
        foreach(var r in Screen.resolutions)
        {
            var v=new Vector2Int(r.width,r.height);
            if(v.x>=1024 && v.y>=720 && !list.Contains(v))list.Add(v);
        }
        if(list.Count==0)return;
        int at=list.IndexOf(size);
        size=at<0?list[list.Count-1]:list[Mathf.Clamp(at+by,0,list.Count-1)];
        ApplyWindow();
    }
    // Resets only the values on the given settings tab. Language and window stay as they are.
    public static void ResetTo(int tab)
    {
        if(tab==SettingsScreen.Audio)for(int i=0;i<5;i++)Set(i,1);
        else if(tab==SettingsScreen.Video)
        {
            SetVSync(true);FpsLimit=0;UiScale=1;
            PlayerPrefs.DeleteKey("RF.Fps");PlayerPrefs.DeleteKey("RF.UiScale");ApplyFrames();
        }
        else if(tab==SettingsScreen.Game)
        {
            Set(5,.5f);
            if(!Shake)Set(6,0);
            if(Reduced)Set(7,0);
        }
    }
}

// Keep the existing music singleton and its two crossfade decks.
public partial class GJGameMusic
{
    public PolishBank bank;
    [Range(0,1)]public float ambienceLevel=.26f;
    readonly AudioSource[] voices=new AudioSource[12], beds=new AudioSource[2];
    readonly float[] levels=new float[12], mix=new float[2];
    readonly float[] nextCue=new float[(int)SoundCue.Menu];
    AudioSource bed;
    bool paused,menu;
    float nextProfile;
    DungeonBiomes biomes;
    MonoBehaviour lastModal;
    public static void Menu()
    {
        if(instance){instance.BindScene();return;}
        var host=new GameObject("Menu sound");
        host.SetActive(false);
        var m=host.AddComponent<GJGameMusic>();
        m.persistBetweenScenes=false;
        host.SetActive(true);
    }
    void InitSound()
    {
        if(!bank)bank=Resources.Load<PolishBank>("PolishBank");
        for(int i=0;i<14;i++){
            var channel=gameObject.AddComponent<AudioSource>();Configure(channel);
            if(i<2)beds[i]=channel;
            else{voices[i-2]=channel;channel.loop=false;}
        }
        SceneManager.sceneLoaded+=Loaded;
        BindScene();
    }
    void Loaded(Scene scene,LoadSceneMode mode)=>BindScene();
    void BindScene()
    {
        menu=SceneManager.GetActiveScene().name=="MainMenu";
        run=menu?null:FindFirstObjectByType<RunManager>();
        player=run?run.player:null;
        biomes=run && run.dungeon?run.dungeon.GetComponent<DungeonBiomes>():null;
        nextCheck=nextProfile=0;
        activeArea=MusicArea.Base;
        foreach(var v in voices)if(v)v.Stop();
        if(menu)current=null;
    }
    public static void Play(SoundCue cue,Vector3? position=null,AudioClip clip=null)
    {
        if(instance && instance.isActiveAndEnabled)instance.Emit(cue,position,clip);
    }
    void Emit(SoundCue cue,Vector3? position,AudioClip clip)
    {
        int key=(int)cue;
        bool ui=cue>=SoundCue.Click && cue<=SoundCue.Invalid;
        if(key<0 || key>=nextCue.Length || (!ui && Time.timeScale<=0) || Time.unscaledTime<nextCue[key])return;
        if(!clip && bank)clip=bank[cue];
        if(!clip)return;
        float gain=ui?.48f:cue==SoundCue.Step || cue==SoundCue.Belt || cue==SoundCue.Generator?.19f:.57f;
        float pan=0;
        if(position.HasValue && player)
        {
            Vector2 d=position.Value-player.position;
            if(d.sqrMagnitude>=324)return;
            gain*=1-d.magnitude/18;
            pan=Mathf.Clamp(d.x*.08f,-.78f,.78f);
        }
        if(gain<=.01f)return;
        int start=ui?10:cue==SoundCue.Intro || cue==SoundCue.Shift || cue==SoundCue.Victory?8:0;
        int end=start==0?8:start+2;
        for(int i=start;i<end;i++)
        {
            var v=voices[i];
            if(v.isPlaying || (!ui && paused))continue;
            nextCue[key]=Time.unscaledTime+(cue==SoundCue.Belt || cue==SoundCue.Generator?.85f:cue==SoundCue.Shortage?3f:cue==SoundCue.Alert?.32f:.065f);
            levels[i]=gain;
            v.clip=clip;v.panStereo=pan;v.volume=gain*PolishOptions.Gain(ui?4:2);v.Play();
            break;
        }
    }
    void Profile()
    {
        if(!bank)return;
        bool crystal=biomes && biomes.Active?.id=="crystal_infestation";
        SoundCue id=menu?SoundCue.Menu:activeArea==MusicArea.Base?SoundCue.Base:!crystal?SoundCue.Ruins:
            activeArea==MusicArea.Boss?SoundCue.Core:SoundCue.Crystal;
        AudioClip clip=id==SoundCue.Crystal && biomes.crystalLoop?biomes.crystalLoop:
            id==SoundCue.Ruins && biomes && biomes.industrialLoop?biomes.industrialLoop:bank[id];
        if(!clip || bed && bed.clip==clip && bed.isPlaying)return;
        foreach(var b in beds)if(b.clip==clip && b.isPlaying){bed=b;return;}
        int index=mix[0]<=mix[1]?0:1;
        bed=beds[index];bed.Stop();bed.clip=clip;mix[index]=bed.volume=0;bed.Play();
    }
    static void PauseDeck(AudioSource v,bool stop){if(stop)v.Pause();else v.UnPause();}
    bool MixSound()
    {
        bool stop=Time.timeScale<=0 && !menu;
        if(stop!=paused)
        {
            paused=stop;
            PauseDeck(first,stop);PauseDeck(second,stop);
            foreach(var b in beds)PauseDeck(b,stop);
            for(int i=0;i<10;i++)PauseDeck(voices[i],stop);
        }
        for(int i=0;i<12;i++)if(voices[i].isPlaying)voices[i].volume=levels[i]*PolishOptions.Gain(i>=10?4:2);
        if(stop)return false;
        if(Time.unscaledTime>=nextProfile){nextProfile=Time.unscaledTime+.2f;Profile();}
        for(int i=0;i<2;i++)
        {
            mix[i]=Mathf.MoveTowards(mix[i],beds[i]==bed?1:0,Time.unscaledDeltaTime);
            beds[i].volume=mix[i]*ambienceLevel*PolishOptions.Gain(3);
            if(mix[i]==0 && beds[i].isPlaying)beds[i].Stop();
        }
        var focus=RefactoryUILayout.CurrentPanel;
        if(lastModal!=focus){Play(focus?SoundCue.Open:SoundCue.Close);lastModal=focus;}
        return true;
    }
}
