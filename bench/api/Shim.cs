// bench only: the few members of the API the mod uses, over the real engine (GameMemory and LinkSpeeds are the real files)
using System; using System.Collections.Generic; using System.Linq;
namespace Microsoft.Xna.Framework { public struct Vector2 { public float X,Y; public Vector2(float x,float y){X=x;Y=y;} public static Vector2 Zero=>default; public float Length()=>MathF.Sqrt(X*X+Y*Y); public static bool operator==(Vector2 a,Vector2 b)=>a.X==b.X&&a.Y==b.Y; public static bool operator!=(Vector2 a,Vector2 b)=>!(a==b); public override bool Equals(object o)=>false; public override int GetHashCode()=>0; } }
namespace Triforge.Api {
 using Microsoft.Xna.Framework; using Triforge.ZeldaGame;
 [Flags] public enum Buttons { None=0,B=1,Y=2,Select=4,Start=8,Up=16,Down=32,Left=64,Right=128,A=256,X=512,L=1024,R=2048 }
 public enum HandlerOrder { First,Early,Normal,Late,Last }
 public enum OptionsPage { GameFile,Touch,Video,HdEffects,Audio,Controls,System }
 public readonly record struct FrameArgs(long Frame);
 public sealed class GameEvent<T> { readonly List<(HandlerOrder o,Action<T> h)> _h=new(); public IDisposable Subscribe(Action<T> h)=>Subscribe(h,HandlerOrder.Normal); public IDisposable Subscribe(Action<T> h,HandlerOrder o){_h.Add((o,h));return null;} public void Raise(T a){foreach(var x in _h.OrderBy(x=>x.o))x.h(a);} }
 public sealed class PlayerController { public bool IsUsed{get;set;}=true; public bool TakesTheOnlyOne{get;set;} public Vector2 LeftStick{get;set;} public Buttons Released{get;set;} }
 public sealed class ModSettings { public T Get<T>(string k,T f=default)=>f; public void Set<T>(string k,T v){} }
 public sealed class ModServer {}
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
 public sealed class ModContext { public List<PlayerController> Pads=new(); public ModSettings Settings{get;}=new(); public ModFileData FileData{get;}=new(); public Tool AddTool(string i,string n=null)=>new(); public Dictionary<string,Action<int>> Options=new();
  public PlayerController AddPlayer(int p=2){var c=new PlayerController();Pads.Add(c);return c;}
  public void AddOption(OptionsPage p,string l,string h,string[] c,Func<int> g,Action<int> s)=>Options[l]=s;
  public void AddOption(OptionsPage p,string l,string h,Func<bool> g,Action<bool> s)=>Options[l]=v=>s(v!=0); }
 public abstract class Mod { public abstract string Id{get;} public abstract string Name{get;} public abstract Version Version{get;} public virtual string Author=>null; public virtual string Description=>null; public abstract void Load(ModContext c); public abstract void LoadServer(ModServer s); public virtual void Unload(){} public virtual void OnSaving(ModFileData d){} }
 public sealed class Link_ { public LinkSpeeds Speeds=>LinkSpeeds.Instance; public object CurrentMove=>null; public int X=>Ram.link_x_coord; public int Y=>Ram.link_y_coord; }
 public sealed class World_ { public bool IsPlaying => (Ram.main_module_index is 7 or 9 or 11) && Ram.submodule_index==0; }
 public sealed class Players_ { public IReadOnlyList<int> Links=>new[]{1}; }
 public sealed class Frame_ { public GameEvent<FrameArgs> Starting{get;}=new(); public GameEvent<FrameArgs> Ended{get;}=new(); }
 public sealed class Events_ { public Frame_ Frame{get;}=new(); }
 public static class Game { public static GameMemory Memory=>GameMemory.Instance; public static Link_ Link{get;}=new(); public static World_ World{get;}=new(); public static Players_ Players{get;}=new(); public static Events_ Events{get;}=new(); }
}
