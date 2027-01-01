using Microsoft.Xna.Framework; using Triforge.Api; using Triforge.ZeldaGame; using AnalogLink; using Game=Triforge.Api.Game;
var ctx=new ModContext(); var mod=new AnalogLinkMod(); mod.Load(ctx); long frame=0; Vector2 last=default;
const int X0=0x80, Y0=0x80;
void Reset(){ Array.Clear(Ram.g_ram); Ram.main_module_index=7; Ram.player_is_indoors=1; Ram.tilemap_location_calc_mask=0x1ff; Ram.link_x_coord=X0; Ram.link_y_coord=Y0; Ram.link_direction_facing=2; Ram.sram_progress_indicator=2; last=default; Game.Link.Speeds.Reset(); }
Buttons Dirs(Vector2 s)=>(s.X>.3f?Buttons.Right:0)|(s.X<-.3f?Buttons.Left:0)|(s.Y<-.3f?Buttons.Up:0)|(s.Y>.3f?Buttons.Down:0);
ushort Pad(Buttons b)=>(ushort)(int)b;
void Step(Vector2 s){ var pad=ctx.Pads[0]; pad.LeftStick=s.Length()<=.3f?default:s; pad.Released=Dirs(last)&~Dirs(s); last=s;
  Game.Events.Frame.Starting.Raise(new FrameArgs(frame)); Ram.frame_counter++; Player.Link_Main(); Game.Events.Frame.Ended.Raise(new FrameArgs(frame)); Nmi.NMI_ReadJoypads(Pad(Dirs(s))); frame++; }
Vector2 At(double deg,double len=1)=>new((float)(Math.Cos(deg*Math.PI/180)*len),(float)(-Math.Sin(deg*Math.PI/180)*len));
int gameHits=0; int fails=0; void Check(bool ok,string t){ if(!ok){fails++;} Console.WriteLine((ok?"ok   ":"FAIL ")+t); }
(double ang,double spd,int flips,int maxStep,double err) Walk(double deg,double len,int n){ Reset(); int flips=0,max=0; double worst=0; int f=-1; int px=X0,py=Y0; double ux=Math.Cos(deg*Math.PI/180),uy=-Math.Sin(deg*Math.PI/180);
  for(int i=0;i<n;i++){ Step(At(deg,len)); if(f>=0&&Ram.link_direction_facing!=f)flips++; f=Ram.link_direction_facing; max=Math.Max(max,Math.Max(Math.Abs(Ram.link_x_coord-px),Math.Abs(Ram.link_y_coord-py))); px=Ram.link_x_coord;py=Ram.link_y_coord;
    double dx=px-X0,dy=py-Y0; worst=Math.Max(worst,Math.Abs(dx*uy-dy*ux)); }
  double ex=px-X0,ey=py-Y0; return ((Math.Atan2(-ey,ex)*180/Math.PI+360)%360,Math.Sqrt(ex*ex+ey*ey)/n,flips,max,worst); }
Console.WriteLine($"speed table entry 0,1: {Game.Link.Speeds.Original[0]},{Game.Link.Speeds.Original[1]}");
double wa=0,ws=0,we=0; int wf=0;
for(int d=0;d<360;d+=1){ var r=Walk(d,1,60); double near=Math.Round(d/90.0)*90, want=Math.Abs(d-near)<6?near%360:d; double da=Math.Abs((r.ang-want+540)%360-180); wa=Math.Max(wa,da); ws=Math.Max(ws,Math.Abs(r.spd-1.5)); wf+=r.flips; if(want==d||d%90==0) we=Math.Max(we,r.err); }
Check(wa<1.6&&ws<0.04&&wf==0,$"360 ways, full tilt, 60 frames each: worst angle off {wa:F2} deg, worst speed off {ws:F3} px/frame, facing flips {wf}, furthest from the line {we:F2} px");
foreach(var len in new[]{.35,.5,.7,.9}){ wa=0;double lo=9,hi=0;int fl=0; for(int d=8;d<360;d+=3){ if(Math.Abs(d-Math.Round(d/90.0)*90)<7)continue; var r=Walk(d,len,75); wa=Math.Max(wa,Math.Abs((r.ang-d+540)%360-180)); lo=Math.Min(lo,r.spd);hi=Math.Max(hi,r.spd); fl+=r.flips;} double e=1.5*Math.Clamp(len/.9,.35,1); Check(wa<2.6&&hi-lo<.06&&Math.Abs(hi-e)<.05&&fl==0,$"tilt {len}: speed {lo:F2}-{hi:F2} (wanted {e:F2}), worst angle off {wa:F2}, flips {fl}"); }
for(int p=1;p<5;p++){ ctx.Options["Walking speed (stick)"](p); double lo=9,hi=0; wa=0; int fl=0; for(int d=0;d<360;d+=5){ var r=Walk(d,1,50); lo=Math.Min(lo,r.spd);hi=Math.Max(hi,r.spd); fl+=r.flips;} Check(fl==0&&hi-lo<.12,$"speed {100+10*p}%: {lo:F2}-{hi:F2} (wanted {1.5*(1+.1*p):F2}), flips {fl}"); } ctx.Options["Walking speed (stick)"](0);
// release
Reset(); for(int i=0;i<20;i++)Step(At(20)); int rx=Ram.link_x_coord,ry=Ram.link_y_coord; Step(default); Check(rx==Ram.link_x_coord&&ry==Ram.link_y_coord,"stops the frame the stick is let go");
Check(Game.Link.Speeds.Table==null,"the game's speeds are back after a frame");
// walls: a column at the right (tile 1), all angles into it
void Wall(Func<int,int,bool> w,byte t=1){ for(int y=0;y<64;y++)for(int x=0;x<64;x++) if(w(x,y)) Ram.Set_dung_bg2_attr_table(y*64+x,t); }
int through=0,push=0; double slideMin=9;
for(int d=-80;d<=80;d+=4){ Reset(); Wall((x,y)=>x>=20); int maxx=0; for(int i=0;i<60;i++){Step(At(d)); maxx=Math.Max(maxx,Ram.link_x_coord); if(i>30&&Math.Abs(d)>8&&(Ram.bitmask_of_dragstate&0x0d)!=0)push++;} if(maxx+16>20*8)through++; if(Math.Abs(d)>=30) slideMin=Math.Min(slideMin,Math.Abs(Ram.link_y_coord-Y0)/60.0/Math.Abs(Math.Sin(d*Math.PI/180)*1.5)); }
Check(through==0,"no way through a wall, 41 angles"); Console.WriteLine($"     push frames while sliding: {push}; slide speed at least {slideMin:P0} of the way along the wall");
// random maze fuzz: never inside a wall
var rnd=new Random(5); int inside=0; for(int run=0;run<200;run++){ Reset(); var set=new HashSet<(int,int)>(); for(int k=0;k<60;k++){int bx=rnd.Next(4,28)&~1,by=rnd.Next(4,28)&~1; if(bx>=14&&bx<=20&&by>=14&&by<=20)continue; for(int a=0;a<4;a++)set.Add((bx+(a&1),by+(a>>1)));} for(int k=0;k<32;k++){set.Add((k,2));set.Add((2,k));set.Add((k,29));set.Add((29,k));} Wall((x,y)=>set.Contains((x,y)));
 Vector2 s=default; for(int i=0;i<600;i++){ if(i%25==0)s=At(rnd.Next(360),rnd.Next(4)==0?0:.35+.65*rnd.NextDouble()); Step(s); int cx=Ram.link_x_coord+8>>3, cy=Ram.link_y_coord+16>>3; if(set.Contains((cx&63,cy&63))){inside++;break;} } }
Check(inside==0,$"200 random mazes, 120000 frames: centre of Link ended in a wall {inside} times");
// save-state: same RAM + same sticks = same walk (nothing kept in the mod)
Reset(); for(int i=0;i<37;i++)Step(At(23)); var snap=(byte[])Ram.g_ram.Clone(); long f0=frame; var l0=last; for(int i=0;i<80;i++)Step(At(23+i,.9)); var a1=(byte[])Ram.g_ram.Clone(); for(int i=0;i<9;i++)Step(At(200)); Array.Copy(snap,Ram.g_ram,snap.Length); frame=f0; last=l0; for(int i=0;i<80;i++)Step(At(23+i,.9)); Check(a1.AsSpan().SequenceEqual(Ram.g_ram),"a state put back plays the same, byte for byte");
// off = untouched
ctx.Options["Analog movement"](0); Reset(); for(int i=0;i<40;i++)Step(At(45)); int ox=Ram.link_x_coord-X0; ctx.Options["Analog movement"](1); Check(ox==39,$"off: the game's own diagonal ({ox} px in 40 frames, one of delay)");
// diagonal walls: random rooms of slopes and blocks, with the mod and without
foreach(var on in new[]{1,0}){ ctx.Options["Analog movement"](on); var rn=new Random(9); int stuck=0,moved=0,out_=0; for(int run=0;run<200;run++){ Reset(); int cx0=rn.Next(20,26); for(int y=0;y<64;y++)for(int x=0;x<64;x++){ if(x<=3||y<=3||x>=29||y>=29) Ram.Set_dung_bg2_attr_table(y*64+x,1); int dd=(x-16)+(y-16); int c=cx0-16; if(dd==c&&x>16-9&&y>16-9) Ram.Set_dung_bg2_attr_table(y*64+x,0x13); else if(dd>c) Ram.Set_dung_bg2_attr_table(y*64+x,1);} 
  double a=rn.Next(-85,-4); int sx=0,sy=0; for(int i=0;i<150;i++){ Step(At(a)); if(i==100){sx=Ram.link_x_coord;sy=Ram.link_y_coord;} } int ddl=((Ram.link_x_coord+8)>>3)-16+((Ram.link_y_coord+16)>>3)-16; if(ddl>cx0-16+1)out_++; if(sx==Ram.link_x_coord&&sy==Ram.link_y_coord)stuck++; else moved++; }
 Console.WriteLine($"     diagonal wall, {(on==1?"analog":"original")}: slid {moved}, still {stuck}, through {out_}"); if(on==1)Check(out_==0,"no way through a diagonal wall"); } ctx.Options["Analog movement"](1);
// slowed, carrying
Reset(); Ram.link_speed_setting=12; for(int i=0;i<80;i++)Step(At(0)); Console.WriteLine($"     slowed walk: {(Ram.link_x_coord-X0)/80.0:F2} px/frame (table {Game.Link.Speeds.Original[12]/16.0:F2})");

// ---- the sword
Buttons B=0; void SStep(Vector2 s,bool b,bool dpad=false){ var pad=ctx.Pads[0]; pad.LeftStick=dpad||s.Length()<=.3f?default:s; pad.Released=Dirs(last)&~Dirs(s); last=s; var held=Dirs(s)|(b?Buttons.B:0);
  Game.Events.Frame.Starting.Raise(new FrameArgs(frame)); Ram.frame_counter++; Player.Link_Main(); 
  for(int k=0;k<16;k++) if(Ram.sprite_state[k]==9){ if(Ram.sprite_hit_timer[k]!=0){} byte t=Ram.sprite_give_damage[k]; Ram.cur_object_index=(byte)k; byte ht=Ram.sprite_hit_timer[k]; Sprite.Sprite_CheckDamageFromLink(k); if(Ram.sprite_hit_timer[k]!=ht&&Ram.sprite_hit_timer[k]!=0) gameHits++; }
  Game.Events.Frame.Ended.Raise(new FrameArgs(frame)); Nmi.NMI_ReadJoypads(Pad(held)); frame++; }
int Swing(double deg,int sword,bool on,bool dpad,double enemyDeg,double enemyDist,out int frames,out int total,out int face){ ctx.Options["Diagonal sword"](on?1:0); ctx.FileData.V.Clear(); Reset(); Ram.link_sword_type=(byte)sword; Ram.link_health_capacity=24; Ram.link_health_current=8; Tool.Used.Clear(); Tool.Hits=0; gameHits=0; Ram.player_oam_y_offset=0x80;
  for(int i=0;i<12;i++) SStep(At(deg),false,dpad);
  if(enemyDist>0){ int k=3; double ex=Ram.link_x_coord+8+Math.Cos(enemyDeg*Math.PI/180)*enemyDist, ey=Ram.link_y_coord+12-Math.Sin(enemyDeg*Math.PI/180)*enemyDist; Ram.sprite_state[k]=9; Ram.sprite_type[k]=0x08; Ram.sprite_health[k]=40; int sx=(int)Math.Round(ex)-8,sy=(int)Math.Round(ey)-8; Ram.sprite_x_lo[k]=(byte)sx;Ram.sprite_x_hi[k]=(byte)(sx>>8);Ram.sprite_y_lo[k]=(byte)sy;Ram.sprite_y_hi[k]=(byte)(sy>>8); Ram.Set_enemy_damage_data(0x08*16|sword,1); }
  frames=0; face=Ram.link_direction_facing; SStep(default,true); SStep(default,false); frames++; int guard=0; while((Ram.button_mask_b_y&0x80)!=0&&guard++<60){ SStep(default,false); frames++; } total=gameHits+Tool.Hits; return total; }
int vf=0; Swing(0,2,false,false,0,0,out vf,out _,out _);
foreach(int sword in new[]{1,2,4}) foreach(bool dpad in new[]{false,true}){ string a="",o=""; int bad=0,maxf=0,minf=99; for(int d=45;d<360;d+=90) foreach(int off in new[]{-10,0,10}){ int off_=Swing(d+(dpad?0:off),sword,false,dpad,d,27,out _,out _,out _); int h=Swing(d+(dpad?0:off),sword,true,dpad,d,27,out int f,out _,out int face); a+=h; o+=off_; if(h!=1)bad++; maxf=Math.Max(maxf,f); minf=Math.Min(minf,f);} Check(bad==0,$"sword {sword}, {(dpad?"D-pad":"stick")}: enemy on each corner, hits per swing: mod {a}, original {o}; swing {minf}-{maxf} frames (original {vf})"); }
{ int bad=0; for(int d=0;d<360;d+=90) for(int s1=1;s1<=4;s1++){ int g=Swing(d,s1,false,false,d,26,out int f0a,out _,out _), h=Swing(d,s1,true,false,d,26,out int f1,out _,out _); if(g!=1||h!=1||f1<10||f0a!=f1||Tool.Used.Count!=0)bad++; } Check(bad==0,"straight swings are the game's own, to the frame"); }
{ int bad=0; for(int d=45;d<360;d+=90) for(int s1=1;s1<=2;s1++){ if(Swing(d,s1,true,false,d+180,27,out _,out _,out _)!=0)bad++; } Check(bad==0,"nothing behind him is hit"); }
{ int bad=0; for(int d=45;d<360;d+=90){ Swing(d,2,true,false,0,0,out _,out _,out _); Reset(); ctx.FileData.V.Clear(); Ram.link_sword_type=2; Ram.link_health_capacity=24; Ram.link_health_current=24; for(int i=0;i<12;i++)SStep(At(d),false); SStep(default,true); SStep(default,false); int k=-1; for(int i=0;i<10;i++) if(Ram.ancilla_type[i]==0x0c)k=i; if(k<0){bad++;continue;} int vx=(sbyte)Ram.ancilla_x_vel[k],vy=(sbyte)Ram.ancilla_y_vel[k]; if(Math.Sign(vx)!=Math.Sign(Math.Cos(d*Math.PI/180))||Math.Sign(vy)!=-Math.Sign(Math.Sin(d*Math.PI/180))||Math.Abs(vx)!=45)bad++; } Check(bad==0,"the beam goes off diagonally, as fast as ever"); }
{ Swing(45,2,true,false,0,0,out _,out _,out _); Reset(); ctx.FileData.V.Clear(); Ram.link_sword_type=2; for(int i=0;i<12;i++)SStep(At(45),false); for(int i=0;i<90;i++)SStep(default,true); int c=Ram.link_spin_attack_step_counter; SStep(default,false);SStep(default,false); Check(c>=48&&Ram.link_player_handler_state==3,$"held after a diagonal cut: charges ({c}) and spins"); }
{ Reset(); ctx.FileData.V.Clear(); Ram.link_sword_type=2; int swings=0,prev=0; for(int i=0;i<12;i++)SStep(At(135),false); for(int i=0;i<120;i++){ SStep(At(135),i%8<4); if(Ram.button_b_frames==2&&prev!=2)swings++; prev=Ram.button_b_frames; } Check((Ram.button_mask_b_y&0x80)!=0||swings>3,$"hammering the button: {swings} cuts in 120 frames, no hang"); }
Console.WriteLine($"{fails} failed"); 
foreach(int d in new[]{45,135,225,315}) foreach(bool on in new[]{true,false}){ ctx.Options["Diagonal sword"](on?1:0); ctx.FileData.V.Clear(); Reset(); Ram.link_sword_type=2; for(int i=0;i<12;i++)SStep(At(d),false); SStep(default,true); string t=""; int g=0; do{ SStep(default,false); t+=Ram.button_b_frames; }while((Ram.button_mask_b_y&0x80)!=0&&g++<40); Console.WriteLine($"{d} facing {Ram.link_direction_facing} {(on?"mod ":"orig")} steps {t}"); }
