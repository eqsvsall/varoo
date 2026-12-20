package id.ranu.nativegl;
import android.graphics.*;
import android.view.*;
import android.os.SystemClock;
import id.ranu.audio.LakeMusic;
import java.util.*;
import static java.lang.Math.*;
import static id.ranu.nativegl.Game.*;

final class Hud extends View {
 final Game g;final Lake app;
 final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
 final Path path=new Path();final RectF rect=new RectF();
 final Typeface bold=Typeface.create("sans-serif-medium",Typeface.NORMAL);
 final Typeface black=Typeface.create("sans-serif",Typeface.BOLD);
 static final int WHITE=0xfff7fbf6,MINT=0xff83e8cd,GOLD=0xffffd491,FADE=0xd0cbdedb,INK=0xff0c2426,DARK=0xb50b2021;
 final String[] compass={"U","TL","T","TG","S","BD","B","BL"},tabs={"Danau","Aktivitas","Kontrol","Teman"};
 final String[] days={"Siang","Sore","Malam"},rains={"Cerah","Hujan","Hujan + petir"},modes={"Tombol","Joystick","Setir"};
 int tab=-1,camId=-1,padId=-1;boolean hidden=false;
 float w,h,k,fx,fy,px,py;Canvas canvas;
 final int[] button=new int[32];
 Hud(Lake a){super(a);app=a;g=a.g;setFocusable(true);setWillNotDraw(false);}
 void style(int color,float stroke){p.setShader(null);p.setColor(color);p.setStyle(stroke==0?Paint.Style.FILL:Paint.Style.STROKE);p.setStrokeWidth(stroke);p.setStrokeCap(Paint.Cap.ROUND);}
 void text(String s,float x,float y,float size,int col,boolean center){
  style(col,0);p.setTextAlign(center?Paint.Align.CENTER:Paint.Align.LEFT);p.setTypeface(size>=17?black:bold);p.setTextSize(size);canvas.drawText(s,x,y+size*.345f,p);
 }
 void disk(float x,float y,float r,int col){style(col,0);canvas.drawCircle(x,y,r,p);}
 void ring(float x,float y,float r,int col,float d){style(col,d);canvas.drawCircle(x,y,r,p);}
 void line(float x,float y,float x2,float y2,int col,float d){style(col,d);canvas.drawLine(x,y,x2,y2,p);}
 void pill(float x,float y,float width,float height,int col,float r){
  rect.set(x-width*.5f,y-height*.5f,x+width*.5f,y+height*.5f);style(col,0);canvas.drawRoundRect(rect,r,r,p);
 }
 void icon(float x,float y,int which){
  disk(x,y,18,DARK);ring(x,y,18,0x40ffffff,.7f);
  if(which==0){
   for(int i=-1;i<=1;i++){
    float cy=y+i*5;line(x-7,cy,x+7,cy,WHITE,1.2f);disk(x+(i==0?-3:3),cy,2,WHITE);
   }
  }else if(which==1){
   line(x-4,y-6,x-4,y+4,WHITE,1.5f);line(x-4,y-6,x+6,y-8,WHITE,2);line(x+6,y-8,x+6,y+2,WHITE,1.5f);
   disk(x-6,y+5,3,WHITE);disk(x+4,y+3,3,WHITE);
   if(LakeMusic.state()==1)disk(x+11,y-11,3,MINT);
  }else if(which==2){
   for(int a:new int[]{-1,1})for(int b:new int[]{-1,1}){
    line(x+7*a,y+7*b,x+3*a,y+7*b,WHITE,1.6f);line(x+7*a,y+7*b,x+7*a,y+3*b,WHITE,1.6f);
   }
  }else{
   style(WHITE,1.5f);canvas.drawRoundRect(x-8,y-5,x+8,y+6,2,2,p);ring(x,y,3,WHITE,1.2f);line(x-3,y-7,x+3,y-7,WHITE,1.5f);
  }
 }
 void gauge(float x,float y){
  style(0,0);p.setShader(new RadialGradient(x,y,50,0xbb001818,0x16001214,Shader.TileMode.CLAMP));canvas.drawCircle(x,y,50,p);
  rect.set(x-44,y-44,x+44,y+44);style(0x77ffffff,.8f);canvas.drawArc(rect,145,250,false,p);
  for(int i=0;i<=40;i++){
   float a=(145+i*6.25f)*.01745329f,r=i%5==0?34:37;
   line(x+c(a)*r,y+s(a)*r,x+c(a)*40,y+s(a)*40,abs(g.speed)*3.6>=i?GOLD:0x94ffffff,1);
  }
  float a=(145+min(250,abs(g.speed)*22.5f))*.01745329f;
  disk(x+c(a)*44,y+s(a)*44,2.6f,GOLD);
  text(""+round(abs(g.speed)*3.6f),x,y-2,26,WHITE,true);text("K M  /  J",x,y+20,7.6f,WHITE,true);
 }
 @Override protected void onDraw(Canvas c){
  super.onDraw(c);postInvalidateDelayed(33);
  k=min(getHeight()/400f,getWidth()/790f);if(k<=0)return;
  w=getWidth()/k;h=getHeight()/k;
  if(hidden)return;
  canvas=c;c.save();c.scale(k,k);
  style(0,0);p.setShader(new LinearGradient(0,0,0,95,0xa504151b,0,Shader.TileMode.CLAMP));c.drawRect(0,0,w,95,p);
  p.setShader(new LinearGradient(0,h,0,h-116,0x89021019,0,Shader.TileMode.CLAMP));c.drawRect(0,h-116,w,h,p);
  float mid=w*.5f;
  if(tab>=0){panel(mid,h*.5f);c.restore();return;}
  line(25,37,35,24,WHITE,1.9f);line(35,24,49,37,WHITE,1.9f);line(27,38,47,38,WHITE,1.5f);line(30,34,40,34,WHITE,1);disk(45,24,3,GOLD);
  text("R A N U",59,31,14,WHITE,false);
  int bearing=(round(g.angle*57.29578f)%360+360)%360;
  for(int i=0;i<72;i++){
   int d=(i*5-bearing+540)%360-180;if(abs(d)>62)continue;
   float xx=mid+d*2.26f;
   line(xx,16,xx,i%3==0?23:19,FADE,1);
   if(i%3==0)text(i%9==0?compass[i/9]:""+i*5,xx,32,i%9==0?11:9,WHITE,true);
  }
  path.reset();path.moveTo(mid-4,47);path.lineTo(mid,39);path.lineTo(mid+4,47);path.close();style(GOLD,0);c.drawPath(path,p);
  icon(w-126,31,1);icon(w-80,31,0);icon(w-34,31,2);
  int row=0;
  for(Lan.Peer other:app.net.people.values()){
   float rel=(float)toDegrees(atan2(other.x-g.x,g.z-other.z)-g.angle);
   rel=rel-360*(float)floor((rel+180)/360);
   float xx=mid+limit(rel,-70,70)*2.2f,yy=61+row++*19;
   pill(xx,yy,118,18,DARK,9);text((rel<0?"L ":"R ")+abs(round(rel))+"°    "+round(other.dist)+" m",xx,yy,10,MINT,true);
   if(other.dist<=30&&other.py>0){
    xx=other.px/k;yy=other.py/k;pill(xx,yy,190,23,DARK,11);
    text(other.name+"  #"+other.id+"   "+round(other.dist)+" m",xx,yy,11,WHITE,true);
   }
  }
  gauge(71,h-67);
  int mode=g.controls;
  if(mode==0){key(149,h-54,"Kiri",1);key(218,h-54,"Kanan",2);}
  else{
   float x=198,y=h-76;
   disk(x,y,54,0x710d2728);ring(x,y,54,0x99fffffe,1);
   if(mode==1){disk(x+px*35,y+py*35,19,0xd9f9fff8);disk(x+px*35,y+py*35,13,0xc72a7868);}
   else{
    ring(x,y,44,0xc9deeee4,5);
    for(int i=0;i<3;i++){float t=px*1.65f+1.57f+i*2.094f;line(x,y,x+42*c(t),y+42*s(t),FADE,4);}
    disk(x,y,14,INK);disk(x+44*s(px*1.65f),y-44*c(px*1.65f),4,GOLD);
   }
  }
  if(mode!=1){key(w-54,h-99,"Maju",3);key(w-54,h-48,"Mundur",4);}
  float base=w-(mode==1?21:97);
  icon(base-158,h-45,3);pill(base-65,h-45,126,39,WHITE,21);
  text(g.tour?"Akhiri tur":"Tur sinematik",base-65,h-45,12,INK,true);
  pill(base-65,h-96,126,39,g.fishing?MINT:DARK,21);
  text(g.fishing?"Stop mancing":"Mancing",base-65,h-96,12,g.fishing?INK:WHITE,true);
  if(g.fishing){pill(mid,h-38,180,28,DARK,14);text("Joran "+g.level+"    /    "+g.fish+" ikan",mid,h-38,12,WHITE,true);}
  if(System.currentTimeMillis()<g.until){
   pill(mid,96,min(w-64,365),34,DARK,17);text(g.message.length()>49?g.message.substring(0,49):g.message,mid,96,12,WHITE,true);
  }
  c.restore();
 }
 void key(float x,float y,String s,int id){
  boolean down=false;for(int i:button)if(i==id)down=true;
  pill(x,y,64,44,down?MINT:DARK,18);text(s,x,y,11,down?INK:WHITE,true);
 }
 String value(int i){
  if(tab==0)return i==0?days[g.day]:i==1?rains[g.rain]:g.lite?"Ringan":"Penuh";
  if(tab==1)return i==0?"Pilih lagu":i==1?new String[]{"Putar","Jeda","Lanjutkan","Memuat"}[LakeMusic.state()]:g.level>=8?"Maksimum":"Upgrade  ·  "+g.level*2+" ikan";
  if(tab==2)return i==0?modes[g.controls]:i==1?"Ganti kamera":"Kembali ke teluk";
  return i==0?g.name:i==1?app.net.socket==null?"Buat sesi":"Keluar sesi":"Masukkan IP host";
 }
 final String[][] labels={{"Waktu","Cuaca","Grafis"},{"Musik lokal","Pemutar","Joran"},{"Jenis kontrol","Sudut pandang","Lokasi"},{"Nama","Wi-Fi / hotspot","Gabung sesi"}};
 void panel(float x,float y){
  canvas.drawColor(0x8803141c);pill(x,y,574,334,0xf110272b,21);
  text("R A N U    /    Pengaturan",x-258,y-132,15,WHITE,false);text("Tutup",x+227,y-132,13,MINT,true);
  for(int i=0;i<4;i++){
   float tx=x+(i-1.5f)*132;pill(tx,y-83,125,40,i==tab?MINT:0xff213c40,12);text(tabs[i],tx,y-83,13,i==tab?INK:WHITE,true);
  }
  for(int i=0;i<3;i++){
   float ty=y-27+54*i;text(labels[tab][i],x-252,ty,13,FADE,false);
   pill(x+104,ty,304,44,0xff234348,12);text(value(i),x+104,ty,14,WHITE,true);
  }
  String note=tab==3?"#"+app.net.id+"   ·   "+app.net.status:tab==2?new String[]{"Tahan tombol untuk berlayar","Geser tuas untuk arah dan kecepatan","Geser roda dan tahan gas"}[g.controls]:tab==1?"Joran "+g.level+"     /     "+g.fish+" ikan":"Ketuk nilai untuk mengganti pilihan";
  text(note,x,y+135,12,MINT,true);
 }
 void action(int row){
  if(tab==0){if(row==0)g.day=(g.day+1)%3;else if(row==1)g.rain=(g.rain+1)%3;else g.lite=!g.lite;}
  else if(tab==1){
   if(row<2){app.music(row==0);if(row==0)tab=-1;}
   else{tab=-1;if(g.fishing)g.say("Hentikan pancing dahulu");else if(g.level>=8)g.say("Level maksimum");else if(g.fish<2*g.level)g.say("Perlu "+(g.level*2-g.fish)+" ikan lagi");else{g.fish-=2*g.level;g.level++;g.say("Joran naik level");}}
  }else if(tab==2){
   if(row==0)g.controls=(g.controls+1)%3;
   else{tab=-1;if(row==1)g.camera(g.cam+1);else g.reset=true;}
  }else if(row==0)app.edit(false);else if(row==1){if(app.net.socket!=null)app.net.stop();else app.net.open("");}else app.edit(true);
  app.save();
 }
 void clear(){Arrays.fill(button,0);camId=padId=-1;g.thrust=g.steer=px=py=0;}
 void down(int id,float x,float y){
  if(hidden){hidden=false;return;}
  if(tab>=0){
   float u=x-w*.5f,v=y-h*.5f;
   if(abs(u)>287||abs(v)>167||v< -106&&u>168){tab=-1;return;}
   if(abs(v+83)<23&&abs(u)<264){tab=(int)((u+264)/132);return;}
   int r=round((v+27)/54);if(u> -48&&u<256&&r>=0&&r<=2&&abs(v+27-54*r)<23)action(r);return;
  }
  if(y<59&&x>w-150){
   clear();if(x>w-57)hidden=true;else if(x>w-103)tab=0;else app.music(false);return;
  }
  int mode=g.controls;
  if(mode>0&&hypot(x-198,y-h+76)<69){padId=id;g.tour=false;pad(x,y);return;}
  if(mode==0&&y>h-83&&x>115&&x<252){button[id]=x<184?1:2;g.tour=false;return;}
  if(mode!=1&&x>w-90&&y>h-124){button[id]=y>h-73?4:3;g.tour=false;return;}
  float base=w-(mode==1?21:97);
  if(x>base-132&&x<base&&y>h-118&&y<h-21){
   if(y<h-71){g.tour=false;if(abs(g.speed)>.95f)g.say("Perlambat kapal dahulu");else{g.fishing=!g.fishing;g.cast=0;}}
   else{if(g.tour)g.camera(0);else{g.camera(0);g.trip=0;g.tour=true;}}return;
  }
  if(hypot(x-base+158,y-h+45)<26){g.camera(g.cam+1);return;}
  camId=id;fx=x;fy=y;g.tour=false;
 }
 void pad(float x,float y){px=(x-198)/47;py=g.controls==1?(y-h+76)/47:0;float d=max(1,(float)hypot(px,py));px/=d;py/=d;if(abs(py)<.12f)py=0;}
 @Override public boolean onTouchEvent(MotionEvent e){
  if(k==0)return true;
  int action=e.getActionMasked(),i=e.getActionIndex(),id=e.getPointerId(i);
  if(action==MotionEvent.ACTION_CANCEL){clear();return true;}
  if(action==0||action==5)down(id,e.getX(i)/k,e.getY(i)/k);
  if(action==1||action==6){button[id]=0;if(id==camId)camId=-1;if(id==padId){padId=-1;px=py=0;}}
  if(action==2)for(int j=0;j<e.getPointerCount();j++){
   int pointer=e.getPointerId(j);float x=e.getX(j)/k,y=e.getY(j)/k;
   if(pointer==padId)pad(x,y);
   if(pointer==camId){g.orbit-=(x-fx)*.006f;g.tilt=limit(g.tilt-(y-fy)*.005f,-.31f,1.4f);fx=x;fy=y;}
  }
  float gas=-py,turn=px;for(int n:button){if(n==1)turn--;if(n==2)turn++;if(n==3)gas++;if(n==4)gas--;}
  g.thrust=limit(gas,-1,1);g.steer=limit(turn,-1,1);invalidate();return true;
 }
}
