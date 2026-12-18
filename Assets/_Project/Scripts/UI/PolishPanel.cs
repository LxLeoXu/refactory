using UnityEngine;
using UnityEngine.InputSystem;



// In-game IMGUI skin, and the settings screen as used by the main menu and the pause menu.
public sealed class PolishPanel
{
    static readonly Color Ink=new Color(.045f,.073f,.112f),Edge=new Color(.25f,.37f,.48f),Mint=new Color(.29f,.92f,.9f);
    static GUISkin skin;
    static Texture2D Plate(Color fill,Color edge)
    {
        var tex=new Texture2D(8,8,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Point};
        for(int i=0;i<64;i++)tex.SetPixel(i%8,i/8,i%8==0 || i%8==7 || i<8 || i>=56?edge:fill);
        tex.Apply(false,true);return tex;
    }
    public static GUISkin Skin
    {
        get
        {
            if(skin)return skin;
            skin=Object.Instantiate(GUI.skin);skin.hideFlags=HideFlags.HideAndDontSave;
            var button=skin.button;
            button.border=new RectOffset(2,2,2,2);
            button.normal.background=Plate(new Color(.1f,.16f,.23f),Edge);
            button.hover.background=Plate(new Color(.1f,.26f,.31f),Mint);
            button.active.background=Plate(new Color(.09f,.37f,.41f),Color.white);
            button.normal.textColor=Color.white;button.hover.textColor=Mint;
            button.fontSize=14;
            skin.box.border=new RectOffset(2,2,2,2);
            skin.box.normal.background=Plate(Ink,Edge);skin.box.normal.textColor=Color.white;
            skin.label.normal.textColor=new Color(.9f,.95f,1);
            return skin;
        }
    }
    SettingsScreen screen;
    CanvasGroup below;
    public bool Open=>screen;
    public void Show(CanvasGroup menu=null,int tab=SettingsScreen.Audio)
    {
        if(Open)return;
        below=menu;
        if(below)below.interactable=false;
        screen=SettingsScreen.Show(tab,()=>{if(below)below.interactable=true;below=null;screen=null;});
        GJGameMusic.Play(SoundCue.Open);
    }
    public void Close(){if(Open)screen.Close();}
    public void Input()
    {
        var k=Keyboard.current;
        if(k!=null && (k.escapeKey.wasPressedThisFrame || k.f2Key.wasPressedThisFrame))
        {Close();GJGameMusic.Play(SoundCue.Close);}
    }
}
