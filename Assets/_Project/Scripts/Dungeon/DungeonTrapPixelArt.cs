using UnityEngine;

// Code-native 32x32 pixel art: no imported texture settings or existing PNGs
// are changed. Four shared, point-filtered frames are reused by every trap.
public static class DungeonTrapPixelArt
{
    static Sprite[] frames;
    public static Sprite Frame(DungeonSpikeTrap.Phase phase,bool pulse=false)
    {
        if(frames==null || frames[0]==null)
        {
            frames=new Sprite[4];
            for(int i=0;i<4;i++) frames[i]=Create(i);
        }
        return frames[phase==DungeonSpikeTrap.Phase.Active ? 3 : phase==DungeonSpikeTrap.Phase.Warning ? (pulse ? 2 : 1) : 0];
    }
    static Sprite Create(int frame)
    {
        var tex=new Texture2D(32,32,TextureFormat.RGBA32,false);
        tex.name="TrapPixelArt_"+frame; tex.filterMode=FilterMode.Point; tex.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[32*32];
        Color32 edge=new Color32(17,24,33,255), dark=new Color32(37,49,62,255), mid=new Color32(67,84,98,255), light=new Color32(114,139,153,255);
        System.Action<int,int,int,int,Color32> rect=(x,y,w,h,color)=>{for(int j=y;j<y+h;j++) for(int i=x;i<x+w;i++) if(i>=0&&i<32&&j>=0&&j<32) pixels[j*32+i]=color;};
        rect(2,1,28,28,new Color32(7,12,20,170));
        rect(1,3,30,28,edge); rect(3,5,26,24,dark); rect(3,28,26,1,light); rect(3,5,26,2,mid);
        rect(5,8,22,18,edge); rect(6,9,20,16,new Color32(44,57,68,255));
        // Recessed slots, amber warning bars and bright metal spikes.
        for(int row=0;row<3;row++) for(int col=0;col<3;col++)
        {
            int x=8+col*6,y=10+row*5;
            rect(x-1,y-1,5,2,edge); rect(x,y-1,3,1,mid);
            if(frame==3)
            {
                for(int h=0;h<6;h++)
                {
                    int half=(5-h)/2;
                    rect(x+1-half,y+h,half*2+1,1,light);
                    rect(x+1-half,y+h,half+1,1,new Color32(205,226,229,255));
                }
                rect(x+1,y+5,1,1,new Color32(246,249,228,255));
            }
            else if(frame==1 || frame==2) rect(x,y,3,1,new Color32((byte)(frame==2?255:178),(byte)(frame==2?188:116),35,255));
        }
        foreach(int x in new[]{4,26}) foreach(int y in new[]{7,26}) { rect(x,y,2,2,light); rect(x+1,y,1,1,edge); }
        Color32 lamp=frame==3 ? new Color32(255,73,44,255) : frame>0 ? new Color32(255,(byte)(frame==2?209:148),44,255) : new Color32(71,147,142,255);
        rect(10,4,12,2,edge); rect(11,4,3,1,lamp);rect(18,4,3,1,lamp);
        tex.SetPixels32(pixels);tex.Apply(false,false);
        var sprite=Sprite.Create(tex,new Rect(0,0,32,32),Vector2.one*0.5f,32f,0,SpriteMeshType.FullRect);
        sprite.name=tex.name;return sprite;
    }
}
