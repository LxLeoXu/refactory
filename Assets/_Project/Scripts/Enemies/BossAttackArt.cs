using UnityEngine;

// Shared point-filtered pixel textures; no per-projectile texture allocations.
public static class BossAttackArt
{
    static readonly Sprite[,] shots = new Sprite[2,2];
    static Sprite lane, ring;
    public static Sprite Shot(BossCombatKind kind, int frame)
    {
        int k=(int)kind, f=frame & 1;
        if(shots[k,f]!=null) return shots[k,f];
        var pixels=new Color[16*16];
        for(int y=0;y<16;y++) for(int x=0;x<16;x++)
        {
            float dx=x-7.5f, dy=y-7.5f, d=Mathf.Sqrt(dx*dx+dy*dy);
            if(d>7.5f) continue;
            Color c;
            if(kind==BossCombatKind.ForgeHeart)
            {
                float heat=d+(((x+y+f*2)%4)==0 ? 1.2f : 0f);
                c=heat>6f ? new Color32(106,29,22,255) : heat>4.2f ? new Color32(238,70,19,255) : heat>2.3f ? new Color32(255,175,35,255) : new Color32(255,244,178,255);
            }
            else
            {
                c=d>6.2f ? new Color32(31,49,66,255) : dx+dy<-2 ? new Color32(212,240,244,255) : new Color32(78,133,159,255);
                if(Mathf.Abs(dy)<1.5f && Mathf.Abs(dx)<4.5f) c=f==0 ? new Color32(62,222,255,255) : Color.white;
                if(d>4.5f && d<5.7f) c=new Color32(130,168,185,255);
            }
            pixels[y*16+x]=c;
        }
        return shots[k,f]=Make("BossShot_"+kind+"_"+f,16,16,16,pixels);
    }
    public static Sprite Lane
    {
        get
        {
            if(lane!=null) return lane;
            var p=new Color[16*8];
            for(int y=0;y<8;y++) for(int x=0;x<16;x++)
            {
                int tip=11-Mathf.Abs(y-3);
                if(x==tip || x==tip-1 || ((y==3 || y==4) && x>=2 && x<8)) p[y*16+x]=Color.white;
                else if(y==0 || y==7) p[y*16+x]=new Color(1,1,1,0.25f);
            }
            return lane=Make("BossWarning_Arrows",16,8,16,p);
        }
    }
    public static Sprite Ring
    {
        get
        {
            if(ring!=null) return ring;
            var p=new Color[64*64];
            for(int y=0;y<64;y++) for(int x=0;x<64;x++)
            {
                float dx=x-31.5f, dy=y-31.5f, d=Mathf.Sqrt(dx*dx+dy*dy);
                bool tick=Mathf.Abs(dx)<1.5f || Mathf.Abs(dy)<1.5f || Mathf.Abs(Mathf.Abs(dx)-Mathf.Abs(dy))<1f;
                if(d>=29f && d<=31.5f) p[y*64+x]=Color.white;
                else if(d>=24f && d<=27f && tick) p[y*64+x]=Color.white;
                else if(d<29f && ((x+y)%8==0)) p[y*64+x]=new Color(1,1,1,0.14f);
            }
            return ring=Make("BossWarning_Shockwave",64,64,64,p);
        }
    }
    static Sprite Make(string name,int width,int height,int ppu,Color[] pixels)
    {
        var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
        texture.name=name; texture.filterMode=FilterMode.Point; texture.wrapMode=TextureWrapMode.Clamp;
        texture.SetPixels(pixels); texture.Apply();
        var sprite=Sprite.Create(texture,new Rect(0,0,width,height),Vector2.one*0.5f,ppu,0,SpriteMeshType.FullRect);
        sprite.name=name; return sprite;
    }
}
