package id.ranu.nativegl;
import static java.lang.Math.*;
class Game {
 static float s(float a){return (float)sin(a);}
 static float c(float a){return (float)cos(a);}
 static float limit(float v,float a,float b){return min(b,max(a,v));}
 static float smooth(float a,float b,float v){float t=limit((v-a)/(b-a),0,1);return t*t*(3-2*t);}
 static float wave(float x,float z,float t){return .021f*s(1.4f*x+.79f*z+t*1.3f)+.023f*s(-.691f*x+1.045f*z-t*1.35f);}
 volatile float x,z,angle,speed,time,thrust,steer,tilt=.32f,orbit=.22f,zoom=8.86f;
 volatile boolean fishing,lite,tour,reset;
 volatile int day,rain,controls,level=1,fish,cam;
 volatile String name="Pelaut",message="";volatile long until;
 float yawRate,roll,pitch,bob,wind,cast,trip,splash,bolt;
 float[] land,rocks;
 final float[] spring=new float[3],vel=new float[3];
 final float[] outline={0,-2.42f,.56f,-1.65f,-.56f,-1.65f,.81f,-.4f,-.81f,-.4f,.85f,1.05f,-.85f,1.05f,.73f,2.25f,-.73f,2.25f,0,2.84f};
 void say(String text){message=text;until=System.currentTimeMillis()+3100;}
 void camera(int n){cam=n%5;orbit=new float[]{.22f,1.38f,.03f,.21f,2.25f}[cam];tilt=new float[]{.32f,.14f,1.19f,-.19f,.19f}[cam];zoom=new float[]{8.86f,7.1f,11,7,4.93f}[cam];tour=false;}
 static float rand(int i,int j,int salt){int k=i*747796405^j*(int)2891336453L^salt;k=(k^(k>>>16))*0x7feb352d;k=(k^(k>>>15))*0x846ca68b;return ((k^(k>>>16))&0xffffffffL)/4294967296f;}
 static int tile(float x){return (int)floor((x+32)/64);}
 static boolean home(int i,int j){return abs(i)<=2&&j>=-3&&j<=1;}
 static float island(float x,float z){
  int i=tile(x),j=tile(z);
  float u=x-64*i-(rand(i,j,3)-.5f)*9,v=z-64*j-(rand(i,j,4)-.5f)*9;
  float a=u/(10+rand(i,j,1)*13),b=v/(10+rand(i,j,2)*13);
  return limit((1-a*a-b*b-.14f*s(u*.45f)*c(v*.23f))*(3.2f+6*rand(i,j,6))+.22f*s(u+v*1.4f)+.07f*c(v*3),-6,11);
 }
 float height(float x,float z){
  if(!home(tile(x),tile(z)))return island(x,z);
  if(land==null)return -3;
  int lo=0,hi=148;
  while(hi-lo>1){int mid=(lo+hi)/2;if(land[mid*11]<x)lo=mid;else hi=mid;}
  int i=lo;lo=0;hi=163;
  while(hi-lo>1){int mid=(lo+hi)/2;if(land[mid*1639+2]<z)lo=mid;else hi=mid;}
  int k=i*11+lo*1639;
  float a=(x-land[k])/(land[k+11]-land[k]),b=(z-land[k+2])/(land[k+1641]-land[k+2]);
  float p=land[k+1],q=land[k+12],r=land[k+1640],t=land[k+1651];
  return a+b<1?p+(q-p)*a+(r-p)*b:t+(q-t)*(1-b)+(r-t)*(1-a);
 }
 float contact(float a,float b,float f){
  float h=-10,si=s(f),co=c(f);
  for(int k=0;k<outline.length;k+=2){
   float u=a+outline[k]*co-outline[k+1]*si,v=b+outline[k]*si+outline[k+1]*co;
   h=max(h,height(u,v));
  }
  if(rocks!=null)for(int i=0;i<rocks.length;i+=3){
   float dx=rocks[i]-a,dz=rocks[i+1]-b,r=rocks[i+2];
   if(abs(dx)>r+3||abs(dz)>r+3)continue;
   float forward=dx*si-dz*co,side=dx*co+dz*si;
   float end=forward-limit(forward,-1.84f,1.86f);
   h=max(h,r*.91f+.64f-(float)sqrt(side*side+end*end));
  }
  return h;
 }
 void move(float dt){
  time+=dt;wind=rain==0?.93f:rain==1?1.27f:1.58f;
  if(reset){x=z=speed=angle=yawRate=0;reset=false;fishing=false;camera(0);}
  float gas=thrust;
  if(tour){trip+=dt;orbit=.22f+1.44f*s(trip*.34f);tilt=.28f-.49f*(float)exp(-pow(trip-5,2));gas=trip>7&&trip<19?.7f:0;if(trip>23)camera(0);}
  if(abs(gas)>.07)fishing=false;
  if(fishing){cast+=dt;float period=cycle();if(cast>=period){fish++;cast=0;say("Ikan tertangkap   ·   "+fish);}}else cast=0;
  speed+=(gas*(gas<0?3.4f:10.7f)-speed)*(1-(float)exp(-dt*(fishing?5.5:gas==0?.77:1.31)));
  yawRate+=(steer-yawRate)*(1-(float)exp(-5*dt));
  float next=angle+(fishing?0:yawRate*dt*(.54f+min(.44f,abs(speed)*.06f))*(speed<-.1?-1:1));
  if(next!=angle){float h=contact(x,z,next);if(h<-.024f||h<=contact(x,z,angle))angle=next;}
  if(abs(speed)>.001){
   float dx=s(angle)*speed*dt,dz=-c(angle)*speed*dt;
   float h=contact(x+dx,z+dz,angle);
   if(h<-.024f||h<contact(x,z,angle)){x+=dx;z+=dz;}
   else{float start=0,end=1;for(int i=0;i<6;i++){float f=(start+end)*.5f;if(contact(x+dx*f,z+dz*f,angle)<-.024f)start=f;else end=f;}x+=dx*start;z+=dz*start;speed=0;}
  }
  float a=s(angle),b=-c(angle),v=abs(speed)*.093f;
  spring(0,.053f+wave(x,z,time)*wind+v*.055f,dt);
  spring(1,(wave(x+a*1.7f,z+b*1.7f,time)-wave(x-a*1.7f,z-b*1.7f,time))*wind/3.4f+v*.029f,dt);
  spring(2,(wave(x-.8f*b,z+.8f*a,time)-wave(x+.8f*b,z-.8f*a,time))*wind/1.6f-yawRate*v*.092f,dt);
  bob=spring[0];pitch=spring[1];roll=spring[2];splash=max(0,splash-dt*.65f);
  bolt=rain==2?max(0,1-(time%14)*6):0;
 }
 float cycle(){return 3.55f+6.6f/(1+.25f*(level-1));}
 void spring(int i,float value,float dt){for(int j=0;j<4;j++){vel[i]+=((value-spring[i])*75-vel[i]*12)*dt*.25f;spring[i]+=vel[i]*dt*.25f;}}
}
