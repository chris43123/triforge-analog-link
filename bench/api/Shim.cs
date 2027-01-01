// bench only: the few members of the API the mod uses, over the real engine (GameMemory and LinkSpeeds are the real files)
using System; using System.Collections.Generic; using System.Linq;
namespace Microsoft.Xna.Framework { public struct Vector2 { public float X,Y; public Vector2(float x,float y){X=x;Y=y;} public static Vector2 Zero=>default; public float Length()=>MathF.Sqrt(X*X+Y*Y); public static bool operator==(Vector2 a,Vector2 b)=>a.X==b.X&&a.Y==b.Y; public static bool operator!=(Vector2 a,Vector2 b)=>!(a==b); public static Vector2 operator+(Vector2 a,Vector2 b)=>new(a.X+b.X,a.Y+b.Y); public static Vector2 operator-(Vector2 a,Vector2 b)=>new(a.X-b.X,a.Y-b.Y); public static Vector2 operator*(Vector2 a,float f)=>new(a.X*f,a.Y*f); public override bool Equals(object o)=>false; public override int GetHashCode()=>0; } }
// the debug view's: drawn nowhere here
namespace Microsoft.Xna.Framework { public struct Color { public Color(int r,int g,int b){} public static Color White=>default; public static Color Black=>default; public static Color operator*(Color c,float f)=>c; } public struct Rectangle { public int X,Y,Width,Height; public Rectangle(int x,int y,int w,int h){X=x;Y=y;Width=w;Height=h;} public int Top=>Y; public int Right=>X+Width; public int Bottom=>Y+Height; } }
namespace Microsoft.Xna.Framework.Input { public enum Keys { None=0,G=71 } }
namespace Triforge.Presentation.Ui { using Microsoft.Xna.Framework; public enum UiTextSize { Small,Normal,Large,Title }
 public sealed class UiPainter { public float GameScale=>1; public Rectangle GameView=>new(0,0,256,224); public void Disc(Vector2 c,float r,Color k){} public void Line(Vector2 a,Vector2 b,float w,Color k){} public void Fill(Rectangle r,Color k){} public float LineHeight(UiTextSize s)=>8; public Vector2 Measure(string t,UiTextSize s)=>new(t.Length*8,8); public float Text(string t,float x,float y,Color c,UiTextSize s=UiTextSize.Normal)=>0; } }
namespace Triforge.Api {
 using Microsoft.Xna.Framework; using Triforge.ZeldaGame;
 [Flags] public enum Buttons { None=0,B=1,Y=2,Select=4,Start=8,Up=16,Down=32,Left=64,Right=128,A=256,X=512,L=1024,R=2048 }
 public enum HandlerOrder { First,Early,Normal,Late,Last }
 public enum OptionsPage { GameFile,Touch,Video,HdEffects,Audio,Controls,System }
 public readonly record struct FrameArgs(long Frame);
 public sealed class GameEvent<T> { readonly List<(HandlerOrder o,Action<T> h)> _h=new(); public IDisposable Subscribe(Action<T> h)=>Subscribe(h,HandlerOrder.Normal); public IDisposable Subscribe(Action<T> h,HandlerOrder o){_h.Add((o,h));return null;} public void Raise(T a){foreach(var x in _h.OrderBy(x=>x.o))x.h(a);} }
 public sealed class PlayerController { public bool IsUsed{get;set;}=true; public bool TakesTheOnlyOne{get;set;} public Vector2 LeftStick{get;set;} public Buttons Released{get;set;} }
 public sealed class ModSettings { public T Get<T>(string k,T f=default)=>f; public void Set<T>(string k,T v){} }
 public enum Facing { Up,Down,Left,Right } public enum BodyPose:byte { Walking=0,ClimbingUp=25,SwingingSword=39 } public readonly record struct LinkShown(BodyPose Pose,int Step,Facing Facing,int X,int Y,int Z,bool IsSeen);
 public sealed class ModImage { public ModImage(int w,int h,uint[] p){Width=w;Height=h;_p=p;} uint[] _p; public int Width,Height; public uint[] GetPixels()=>_p; } public sealed record ActorPicture(ModImage Image,int OffsetX,int OffsetY);
 public sealed class LinkSprite { public const int PaletteSize=120; public byte[] Sheet=>null; public LinkSprite(byte[] s,byte[] p){} } public sealed class LinkLook { public LinkSprite Sprite{get;init;} public bool ShowsSword{get;init;} public bool ShowsShield{get;init;} public ActorPicture Picture(BodyPose p,int s=0,Facing f=Facing.Down)=>null; }
 public sealed class Graphics_ { public LinkGraphics_ Link{get;}=new(); } public sealed class LinkGraphics_ { public LinkSprite Original=>null; }
 [Flags] public enum LinkParts { None=0,Body=1,Held=2,Shield=4,Ground=8 }
 public sealed class ModServer {}
 public sealed class GameEvent { public IDisposable Subscribe(Action h)=>null; }
 public sealed class ControlInput { public static ControlInput OfKey(Microsoft.Xna.Framework.Input.Keys k)=>new(); }
 public sealed class ModControl { public GameEvent Pressed{get;}=new(); }
 public sealed class Hud_ { public static List<Action<Triforge.Presentation.Ui.UiPainter>> Drawn=new(); public void AddFixed(Action<Triforge.Presentation.Ui.UiPainter> d)=>Drawn.Add(d); }
 public sealed class Ui_ { public Hud_ Hud{get;}=new(); }
 public sealed class ModFileData { public Dictionary<string,object> V=new(); public T Get<T>(string k,T f=default)=>V.TryGetValue(k,out var v)?(T)v:f; public void Set<T>(string k,T v)=>V[k]=v; }
 [Flags] public enum ToolWork { None=0,Grass=1,Bushes=2,Pots=4,Switches=4096,Enemies=8192 }
 public enum Weapon { Boomerang=0,Beam=1 }
 public readonly record struct Box(int X,int Y,int Width,int Height){ public int Right=>X+Width; public int Bottom=>Y+Height; public bool Overlaps(Box o)=>X<o.Right&&o.X<Right&&Y<o.Bottom&&o.Y<Bottom; }
 public sealed class Sprite_ { public int Slot; }
 public readonly record struct ToolHit(ToolWork Work,int X,int Y,Sprite_ Sprite=null);
 public sealed class ToolUse {}
 public sealed class Tool { public ToolWork Works{get;set;} public int Push{get;set;} public Weapon? HitsAs{get;set;} public Func<ToolUse,ToolHit,bool> CanDo{get;set;} public Action<ToolUse,ToolHit> Did{get;set;} public static List<Box> Used=new(); public static int Hits;
  // enemies as ToolRunner.Touch does it (HitsAs)
  public ToolUse Use(Box a,int? floor=null,object by=null){ Used.Add(a); for(int k=0;k<16;k++){ if(Ram.sprite_state[k]!=9)continue; var body=new Box(Ram.sprite_x_lo[k]|Ram.sprite_x_hi[k]<<8,Ram.sprite_y_lo[k]|Ram.sprite_y_hi[k]<<8,16,16); if(!a.Overlaps(body))continue; var h=new ToolHit(ToolWork.Enemies,0,0,new Sprite_{Slot=k}); if(!CanDo(null,h)||Ram.sprite_hit_timer[k]!=0||(Ram.sprite_flags3[k]&0x40)!=0)continue; Sprite.Sprite_Func15(k,(int)HitsAs); if(Ram.sprite_give_damage[k]==0)continue; Hits++; Did(null,h);} return null; } }
 public sealed class ModContext { public List<PlayerController> Pads=new(); public ModSettings Settings{get;}=new(); public ModFileData FileData{get;}=new(); public Tool AddTool(string i,string n=null)=>new(); public Dictionary<string,Action<int>> Options=new(); public ModControl AddControl(string i,string n,string h,ControlInput k,ControlInput c)=>new();
  public PlayerController AddPlayer(int p=2){var c=new PlayerController();Pads.Add(c);return c;}
  public void AddOption(OptionsPage p,string l,string h,string[] c,Func<int> g,Action<int> s)=>Options[l]=s;
  public void AddOption(OptionsPage p,string l,string h,Func<bool> g,Action<bool> s)=>Options[l]=v=>s(v!=0); }
 public abstract class Mod { public abstract string Id{get;} public abstract string Name{get;} public abstract Version Version{get;} public virtual string Author=>null; public virtual string Description=>null; public abstract void Load(ModContext c); public abstract void LoadServer(ModServer s); public virtual void Unload(){} public virtual void OnSaving(ModFileData d){} }
 public sealed class Link_ { public LinkSpeeds Speeds=>LinkSpeeds.Instance; public object CurrentMove=>null; public Func<LinkShown,ActorPicture> BodyPicture{get;set;} public LinkParts HiddenParts{get;set;} public int X=>Ram.link_x_coord; public int Y=>Ram.link_y_coord; }
 public sealed class World_ { public bool IsPlaying => (Ram.main_module_index is 7 or 9 or 11) && Ram.submodule_index==0; public Vector2 PointOn(Triforge.Presentation.Ui.UiPainter p,float x,float y)=>new(x,y); }
 public sealed class Players_ { public IReadOnlyList<int> Links=>new[]{1}; }
 public sealed class Frame_ { public GameEvent<FrameArgs> Starting{get;}=new(); public GameEvent<FrameArgs> Ended{get;}=new(); }
 public sealed class Events_ { public Frame_ Frame{get;}=new(); }
 public static class Game { public static Graphics_ Graphics{get;}=new(); public static Ui_ Ui{get;}=new(); public static GameMemory Memory=>GameMemory.Instance; public static Link_ Link{get;}=new(); public static World_ World{get;}=new(); public static Players_ Players{get;}=new(); public static Events_ Events{get;}=new(); }
}
