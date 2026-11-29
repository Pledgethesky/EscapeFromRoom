using System;
using UnityEngine;

public static class EscapeUI
{
    public static readonly Color Ink=new Color(.045f,.052f,.068f,.94f);
    public static readonly Color Text=new Color(.89f,.88f,.83f);
    public static readonly Color Muted=new Color(.60f,.63f,.66f);
    public static readonly Color Metal=new Color(.51f,.47f,.37f,.65f);
    private static Font font;
    private static GUIStyle rounded;
    private static Texture2D glow,wand,orb;
    private static readonly Texture2D[] lights=new Texture2D[4];
    public static float Scale=>Mathf.Min(Screen.width/1280f,Screen.height/720f);
    public static float Width=>Screen.width/Scale;
    public static float Height=>Screen.height/Scale;
    public readonly struct Frame:IDisposable
    {
        private readonly Matrix4x4 matrix;private readonly Color color,content,background;private readonly int depth;
        public Frame(int uiDepth){matrix=GUI.matrix;color=GUI.color;content=GUI.contentColor;background=GUI.backgroundColor;depth=GUI.depth;GUI.matrix=Matrix4x4.Scale(Vector3.one*Scale);GUI.color=GUI.contentColor=GUI.backgroundColor=Color.white;GUI.depth=uiDepth;}
        public void Dispose(){GUI.matrix=matrix;GUI.color=color;GUI.contentColor=content;GUI.backgroundColor=background;GUI.depth=depth;}
    }
    public static Frame Begin(int depth=0)=>new Frame(depth);
    public static GUIStyle Style(int size=16,TextAnchor alignment=TextAnchor.MiddleCenter,Color? color=null)
    {
        if(font==null)font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Noto Sans CJK KR"},20);
        var s=new GUIStyle(GUI.skin.label){font=font,fontSize=size,alignment=alignment,wordWrap=true,richText=false};s.normal.textColor=color??Text;return s;
    }
    public static void Label(Rect r,string text,int size=16,Color? color=null,TextAnchor alignment=TextAnchor.MiddleCenter)=>GUI.Label(r,text,Style(size,alignment,color));
    public static void Fill(Rect r,Color color){var previous=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=previous;}
    private static GUIStyle Rounded
    {
        get{
            if(rounded==null||rounded.normal.background==null){var t=new Texture2D(32,32,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};for(int y=0;y<32;y++)for(int x=0;x<32;x++){var p=new Vector2(Mathf.Max(Mathf.Abs(x-15.5f)-7.5f,0),Mathf.Max(Mathf.Abs(y-15.5f)-7.5f,0));t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(8.3f-p.magnitude)));}t.Apply();rounded=new GUIStyle{border=new RectOffset(9,9,9,9)};rounded.normal.background=t;}
            return rounded;
        }
    }
    public static void Round(Rect r,Color color){if(r.width<18||r.height<18){Fill(r,color);return;}var previous=GUI.color;GUI.color=color;GUI.Box(r,GUIContent.none,Rounded);GUI.color=previous;}
    public static void Panel(Rect r,bool selected=false)
    {
        Round(new Rect(r.x-3,r.y+3,r.width+6,r.height+3),new Color(0,0,0,.25f));Round(r,selected?new Color(.73f,.66f,.47f,.85f):Metal);Round(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),Ink);
    }
    public static bool Button(Rect r,string label,int size=18)
    {
        bool over=r.Contains(Event.current.mousePosition);Round(r,over?new Color(.19f,.20f,.23f,.95f):new Color(.08f,.09f,.11f,.88f));Label(r,label,size,over?Text:Muted);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    public static void Prompt(string action)
    {
        var style=Style(16);float width=style.CalcSize(new GUIContent(action)).x+67;float x=(Width-width)/2,y=Height/2+36;
        Round(new Rect(x,y,width,36),new Color(.025f,.03f,.04f,.78f));Round(new Rect(x+8,y+6,25,24),new Color(.75f,.73f,.65f,.15f));Label(new Rect(x+8,y+6,25,24),"E",13);Label(new Rect(x+42,y,width-50,36),action,16);
    }
    public static Color LightColor(CandleFlameColor color)=>CandleToggle.GetFlameColor(color);
    public static string ColorName(CandleFlameColor color)=>color==CandleFlameColor.Purple?"보라":color==CandleFlameColor.Red?"빨강":color==CandleFlameColor.Green?"초록":"노랑";
    public static Texture2D LightTexture(CandleFlameColor color)
    {
        int index=(int)color;if(lights[index]!=null)return lights[index];Color tint=LightColor(color);
        return lights[index]=MakeTexture(128,p=>{
            float d=p.magnitude,edge=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.54f,.61f,d));float halo=Mathf.Exp(-d*d*4)*.17f;
            float highlight=Mathf.Exp(-((p-new Vector2(-.18f,.22f)).sqrMagnitude)*55);
            float rim=Mathf.Exp(-Mathf.Pow((d-.53f)*32,2))*.28f;
            var c=Color.Lerp(tint*.27f,tint,Mathf.Clamp01(1-d*.85f+p.y*.25f));c=Color.Lerp(c,new Color(.98f,.97f,.88f),highlight*.85f);c+=tint*rim;
            return new Color(c.r,c.g,c.b,Mathf.Max(edge,halo*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.7f,1,d)))));
        });
    }
    public static void Light(Rect r,CandleFlameColor color,bool lit=true){DrawTexture(r,LightTexture(color),lit?Color.white:new Color(.34f,.36f,.4f,.6f));}
    public static void Halo(Rect r,Color tint)
    {
        if(glow==null)glow=MakeTexture(64,p=>new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-p.magnitude),2)*.55f));DrawTexture(r,glow,tint);
    }
    public static void DrawTexture(Rect r,Texture texture,Color? color=null){var previous=GUI.color;GUI.color=color??Color.white;GUI.DrawTexture(r,texture,ScaleMode.ScaleToFit,true);GUI.color=previous;}
    private static float Segment(Vector2 p,Vector2 a,Vector2 b){var ab=b-a;return Vector2.Distance(p,a+ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude));}
    public static Texture2D ItemIcon(bool crystal)
    {
        if(crystal&&orb!=null)return orb;if(!crystal&&wand!=null)return wand;
        var t=MakeTexture(192,p=>{
            if(crystal){var q=(p-new Vector2(0,.12f))/.72f;float d=q.magnitude;float baseAlpha=Mathf.Clamp01((.19f-Mathf.Abs(p.y+.66f))*20)*Mathf.Clamp01((.49f-Mathf.Abs(p.x))*20);float highlight=Mathf.Exp(-(q-new Vector2(-.3f,.4f)).sqrMagnitude*42);float core=Mathf.Exp(-q.sqrMagnitude*14);float shell=Mathf.Exp(-Mathf.Pow((d-.91f)*23,2));var c=Color.Lerp(new Color(.13f,.25f,.34f),new Color(.47f,.74f,.83f),Mathf.Clamp01(core+shell*.65f+highlight));c=Color.Lerp(c,Color.white,highlight*.8f);float a=Mathf.Clamp01((1-d)*35)*.9f;if(baseAlpha>a)return new Color(.50f,.43f,.29f,baseAlpha);return new Color(c.r,c.g,c.b,a);}
            float shaft=Segment(p,new Vector2(-.50f,-.67f),new Vector2(.35f,.44f));float aS=Mathf.Clamp01((.065f-shaft)*100);float facet=Mathf.Abs((p.x-.45f)*.8f-(p.y-.59f)*.6f)+Mathf.Abs((p.x-.45f)*.6f+(p.y-.59f)*.8f)*.6f;float aC=Mathf.Clamp01((.19f-facet)*65);if(aC>aS){float shine=Mathf.Exp(-(p-new Vector2(.40f,.65f)).sqrMagnitude*100);return Color.Lerp(new Color(.35f,.70f,.78f,aC),new Color(.91f,.96f,.94f,aC),shine);}return new Color(.63f,.49f,.29f,aS);
        });
        if(crystal)orb=t;else wand=t;return t;
    }
    private static Texture2D MakeTexture(int size,Func<Vector2,Color> pixel)
    {
        var t=new Texture2D(size,size,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};var data=new Color[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++)data[y*size+x]=pixel(new Vector2((x+.5f)/size*2-1,(y+.5f)/size*2-1));t.SetPixels(data);t.Apply();return t;
    }
}
