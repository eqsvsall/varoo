package id.ranu.nativegl;
import android.opengl.*;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.content.res.AssetManager;
import javax.microedition.khronos.egl.EGLConfig;
import javax.microedition.khronos.opengles.GL10;
import java.util.*;
import java.io.*;
import java.nio.*;
import static android.opengl.GLES30.*;
import static id.ranu.nativegl.Game.*;
import static java.lang.Math.*;

final class Scene implements GLSurfaceView.Renderer {
 final Lake app;final Game g; final AssetManager assets;
 Scene(Lake app,Game g){this.app=app;this.g=g;assets=app.getAssets();}
 static final String header="#version 300 es\nprecision highp float;\nprecision highp int;\nprecision highp sampler2D;\n";
 static class Mesh {int vbo,ibo,count;}
 class Item {
  String type;int vao,instances,count,map,buffer;Program program;
  void draw(){
   glBindVertexArray(vao);
   if(instances>0)glDrawElementsInstanced(GL_TRIANGLES,count,GL_UNSIGNED_INT,0,instances);
   else glDrawElements(GL_TRIANGLES,count,GL_UNSIGNED_INT,0);
  }
 }
 class Program{
  int id;HashMap<String,Integer> locs=new HashMap<>();
  int loc(String name){Integer val=locs.get(name);if(val==null){val=glGetUniformLocation(id,name);locs.put(name,val);}return val;}
  void f(String k,float v){glUniform1f(loc(k),v);}
  void m(String k,float[] a){glUniformMatrix4fv(loc(k),1,false,a,0);}
  void tex(String k,int unit,int name){glActiveTexture(GL_TEXTURE0+unit);glBindTexture(GL_TEXTURE_2D,name);glUniform1i(loc(k),unit);}
  Program(String type,boolean inst)throws Exception{
   String defs=header+"#define "+type+" 1\n"+(inst?"#define USE_INSTANCING\n":"");
   boolean sky=type.equals("SKY"),body=type.equals("BOAT"),water=type.equals("WATER");
   String vs=defs+text("input.vert")+text(sky?"sky.vert":water?"screen.vert":body?"body.vert":"world.vert");
   String fs=defs+"out vec4 frag;uniform vec3 cameraPosition;\n"+text("common.glsl")+(water?text("weather.glsl"):"")+text(sky?"sky.glsl":body?"body.glsl":water?"water.glsl":"nature.glsl");
   int a=shader(GL_VERTEX_SHADER,vs),b=shader(GL_FRAGMENT_SHADER,fs);
   id=glCreateProgram();glAttachShader(id,a);glAttachShader(id,b);glLinkProgram(id);glDeleteShader(a);glDeleteShader(b);
   glGetProgramiv(id,GL_LINK_STATUS,tmp,0);if(tmp[0]==0)throw new IOException(type+glGetProgramInfoLog(id));
  }
  void use(){
   glUseProgram(id);
   m("VP",vp);m("shadowVP",shadowVP);m("modelMatrix",identity);
   f("pass",pass);f("clockT",g.time);f("wind",g.wind);f("budget",g.lite?1:0);
   glUniform3f(loc("cameraPosition"),cx,cy,cz);
   glUniform3f(loc("sun"),sx,sy,sz);
   glUniform3f(loc("craft"),g.x,g.bob,g.z);
   glUniform3f(loc("heading"),s(g.angle),0,-c(g.angle));
   tex("noiseMap",0,noise);tex("shadows",1,pass==2?noise:shadow.depth);tex("moss",2,maps.get("ground"));
  }
 }
 final int[] tmp=new int[1];
 final float[] identity=new float[16],vp=new float[16],shadowVP=new float[16],view=new float[16],proj=new float[16],inv=new float[16],pose=new float[16],part=new float[16],temp=new float[16],world=new float[16];
 final HashMap<String,Program> programs=new HashMap<>();
 final HashMap<String,Integer> maps=new HashMap<>();
 final HashMap<String,Item> parts=new HashMap<>();
 final ArrayList<Item> scenery=new ArrayList<>();
 final ArrayList<Chunk> chunks=new ArrayList<>();
 Item sky,tree;Mesh treeMesh;
 int noise,width,height,pass,frame;long last;
 float cx,cy,cz,aim,sx,sy,sz,shadowX,shadowZ;
 boolean broken,below,small;
 Program body,water;
 Target shadow,mirror,main;
 static ByteBuffer direct(int n){return ByteBuffer.allocateDirect(n).order(ByteOrder.nativeOrder());}
 ByteBuffer read(String file)throws IOException{
  try(InputStream in=assets.open(file)){
   ByteArrayOutputStream out=new ByteArrayOutputStream();byte[] page=new byte[32768];int n;
   while((n=in.read(page))!=-1)out.write(page,0,n);
   return ByteBuffer.wrap(out.toByteArray()).order(ByteOrder.LITTLE_ENDIAN);
  }
 }
 String text(String f)throws IOException{return new String(read(f).array(),"UTF-8")+"\n";}
 String word(ByteBuffer b)throws IOException{byte[] a=new byte[b.getInt()];b.get(a);return new String(a,"UTF-8");}
 int shader(int kind,String src)throws Exception{
  int n=glCreateShader(kind);glShaderSource(n,src);glCompileShader(n);glGetShaderiv(n,GL_COMPILE_STATUS,tmp,0);
  if(tmp[0]==0)throw new IOException(glGetShaderInfoLog(n));return n;
 }
 int texture(boolean mip,boolean depth){
  glGenTextures(1,tmp,0);int id=tmp[0];glBindTexture(GL_TEXTURE_2D,id);
  glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_MIN_FILTER,mip?GL_LINEAR_MIPMAP_LINEAR:depth?GL_NEAREST:GL_LINEAR);
  glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_MAG_FILTER,depth?GL_NEAREST:GL_LINEAR);
  glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_WRAP_S,mip?GL_REPEAT:GL_CLAMP_TO_EDGE);
  glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_WRAP_T,mip?GL_REPEAT:GL_CLAMP_TO_EDGE);
  return id;
 }
 void loadMap(String k,String file)throws IOException{
  try(InputStream stream=assets.open(file)){
   BitmapFactory.Options op=new BitmapFactory.Options();op.inScaled=false;op.inPremultiplied=false;op.inPreferredConfig=Bitmap.Config.ARGB_8888;
   Bitmap bm=BitmapFactory.decodeStream(stream,null,op);
   int w=bm.getWidth(),h=bm.getHeight();
   ByteBuffer px=direct(w*h*4);int[] row=new int[w];
   for(int y=h-1;y>=0;y--){bm.getPixels(row,0,w,0,y,w,1);for(int v:row)px.putInt((v&0xff00ff00)|((v>>16)&255)|((v&255)<<16));}
   bm.recycle();px.flip();maps.put(k,texture(true,false));glTexImage2D(GL_TEXTURE_2D,0,GL_RGBA8,w,h,0,GL_RGBA,GL_UNSIGNED_BYTE,px);glGenerateMipmap(GL_TEXTURE_2D);
  }
 }
 class Target{
  int id,rgb,depth,w,h;
  Target(int w,int h){
   this.w=w;this.h=h;glGenFramebuffers(1,tmp,0);id=tmp[0];bind();
   rgb=texture(false,false);glTexImage2D(GL_TEXTURE_2D,0,GL_RGBA8,w,h,0,GL_RGBA,GL_UNSIGNED_BYTE,null);
   glFramebufferTexture2D(GL_FRAMEBUFFER,GL_COLOR_ATTACHMENT0,GL_TEXTURE_2D,rgb,0);
   depth=texture(false,true);glTexImage2D(GL_TEXTURE_2D,0,GL_DEPTH_COMPONENT24,w,h,0,GL_DEPTH_COMPONENT,GL_UNSIGNED_INT,null);
   glFramebufferTexture2D(GL_FRAMEBUFFER,GL_DEPTH_ATTACHMENT,GL_TEXTURE_2D,depth,0);
   if(glCheckFramebufferStatus(GL_FRAMEBUFFER)!=GL_FRAMEBUFFER_COMPLETE)throw new RuntimeException("Framebuffer "+w+"x"+h);
  }
  void bind(){glBindFramebuffer(GL_FRAMEBUFFER,id);glViewport(0,0,w,h);}
  void free(){glDeleteFramebuffers(1,new int[]{id},0);glDeleteTextures(2,new int[]{rgb,depth},0);}
 }
 int upload(int target,ByteBuffer buf,int bytes){
  glGenBuffers(1,tmp,0);int id=tmp[0];glBindBuffer(target,id);
  ByteBuffer d=buf;
  if(!buf.isDirect()){d=direct(bytes);d.put(buf.array(),buf.position(),bytes);buf.position(buf.position()+bytes);d.flip();}
  glBufferData(target,bytes,d,GL_STATIC_DRAW);return id;
 }
 void attrib(int i,int n,int stride,int offset,int div){
  glEnableVertexAttribArray(i);glVertexAttribPointer(i,n,GL_FLOAT,false,stride,offset);glVertexAttribDivisor(i,div);
 }
 Item make(Mesh mesh,String kind,int tex,int count,ByteBuffer b,Program prog){
  Item item=new Item();item.type=kind;item.map=tex;item.count=mesh.count;item.instances=count;item.program=prog;
  glGenVertexArrays(1,tmp,0);item.vao=tmp[0];glBindVertexArray(item.vao);
  glBindBuffer(GL_ARRAY_BUFFER,mesh.vbo);glBindBuffer(GL_ELEMENT_ARRAY_BUFFER,mesh.ibo);
  attrib(0,3,44,0,0);attrib(1,3,44,12,0);attrib(2,3,44,24,0);attrib(3,2,44,36,0);
  if(count>0){
   item.buffer=upload(GL_ARRAY_BUFFER,b,76*count);
   for(int i=0;i<4;i++)attrib(4+i,4,76,i*16,1);attrib(8,3,76,64,1);
  }
  glBindVertexArray(0);return item;
 }
 void loadScene()throws Exception{
  ByteBuffer b=read("lake.bin");Mesh[] meshes=new Mesh[b.getInt()];
  for(int i=0;i<meshes.length;i++){
   Mesh mesh=meshes[i]=new Mesh();int n=b.getInt();
   if(i==1){g.land=new float[n];b.asFloatBuffer().get(g.land);}
   mesh.vbo=upload(GL_ARRAY_BUFFER,b,4*n);mesh.count=b.getInt();mesh.ibo=upload(GL_ELEMENT_ARRAY_BUFFER,b,mesh.count*4);
  }
  body=new Program("BOAT",false);water=new Program("WATER",false);
  int total=b.getInt();
  for(int i=0;i<total;i++){
   String kind=word(b),map=word(b);int id=b.getInt(),count=b.getInt();
   Program p=body;
   if(id<12){p=programs.get(kind);if(p==null){p=new Program(kind,count>0);programs.put(kind,p);}}
   Item obj=make(meshes[id],kind,maps.get(map),count,b,p);
   if(kind.equals("SKY"))sky=obj;else if(id>=12)parts.put(kind,obj);else scenery.add(obj);
   if(kind.equals("TREE")){treeMesh=meshes[id];tree=obj;}
  }
  g.rocks=new float[b.getInt()*3];b.asFloatBuffer().get(g.rocks);
  b=read("flight.bin");
  for(String name:new String[]{"Jet","Gull","Wing"}){
   Mesh mesh=new Mesh();mesh.count=b.getInt();mesh.vbo=upload(GL_ARRAY_BUFFER,b,mesh.count*44);
   ByteBuffer idx=direct(mesh.count*4);for(int i=0;i<mesh.count;i++)idx.putInt(i);idx.flip();
   mesh.ibo=upload(GL_ELEMENT_ARRAY_BUFFER,idx,idx.capacity());parts.put(name,make(mesh,name,noise,0,null,body));
  }
 }
 @Override public void onSurfaceCreated(GL10 unused,EGLConfig config){
  try{
   broken=false;maps.clear();parts.clear();programs.clear();scenery.clear();chunks.clear();main=mirror=shadow=null;
   Matrix.setIdentityM(identity,0);glActiveTexture(GL_TEXTURE0);
   for(String n:new String[]{"earth","rock","ground","bark","water"})loadMap(n,n+".jpg");
   loadMap("trees","trees.webp");loadMap("oak","oak_color.png");loadMap("ash","ash_color.png");
   byte[] r=new byte[256*256*4];new Random(821).nextBytes(r);ByteBuffer buff=direct(r.length);buff.put(r);buff.flip();
   noise=texture(true,false);glTexImage2D(GL_TEXTURE_2D,0,GL_RGBA8,256,256,0,GL_RGBA,GL_UNSIGNED_BYTE,buff);glGenerateMipmap(GL_TEXTURE_2D);
   loadScene();last=System.nanoTime();shadowX=99999;
  }catch(Exception e){fail(e);}
 }
 void fail(Exception e){broken=true;android.util.Log.e("Ranu","OpenGL",e);g.say("Grafis gagal: "+e.getMessage());g.until=Long.MAX_VALUE;}
 void resize(){
  if(main!=null){main.free();mirror.free();shadow.free();}
  small=g.lite;float scale=min(1f,(small?960f:1920f)/max(width,height));
  int w=max(1,(int)(width*scale)),h=max(1,(int)(height*scale));
  main=new Target(w,h);mirror=new Target(max(1,w*2/5),max(1,h*2/5));shadow=new Target(small?1024:2048,small?1024:2048);shadowX=99999;
 }
 @Override public void onSurfaceChanged(GL10 unused,int w,int h){width=w;height=h;if(!broken)try{resize();}catch(Exception e){fail(e);}}
 class Chunk{
  int i,j;Item ground,trees;Mesh m;
  Chunk(int i,int j){
   this.i=i;this.j=j;m=new Mesh();
   ByteBuffer v=direct(1089*44),idx=direct(1024*24);
   for(int k=0;k<1089;k++){
    float x=i*64-32+2*(k%33),z=j*64-32+2*(k/33);
    v.putFloat(x).putFloat(island(x,z)).putFloat(z);
    v.putFloat(island(x-1,z)-island(x+1,z)).putFloat(2).putFloat(island(x,z-1)-island(x,z+1));
    v.putFloat(.89f).putFloat(.89f).putFloat(.89f).putFloat(0).putFloat(0);
    if(k%33!=32&&k<1056)idx.putInt(k).putInt(k+33).putInt(k+1).putInt(k+1).putInt(k+33).putInt(k+34);
   }
   v.flip();idx.flip();m.count=6144;m.vbo=upload(GL_ARRAY_BUFFER,v,v.capacity());m.ibo=upload(GL_ELEMENT_ARRAY_BUFFER,idx,idx.capacity());
   ground=make(m,"GROUND",maps.get("earth"),0,null,programs.get("GROUND"));
   Random r=new Random(i*31337+j*17539);ByteBuffer data=direct(76*105);int n=0;
   for(int k=0;k<270&&n<105;k++){
    float x=i*64+r.nextFloat()*48-24,z=j*64+r.nextFloat()*48-24,y=island(x,z);
    if(y<.41f)continue;
    float w=2+r.nextFloat()*9;
    for(int a=0;a<16;a++)data.putFloat(a==0?.86f*w:a==5?w:a==10||a==15?1:a==12?x:a==13?y-.37f:a==14?z:0);
    data.putFloat(.8f).putFloat(.86f).putFloat(r.nextInt(8)+.1f);n++;
   }
   data.flip();if(n>0)trees=make(treeMesh,"TREE",tree.map,n,data,tree.program);
  }
  void free(){
   glDeleteBuffers(3,new int[]{m.vbo,m.ibo,trees==null?0:trees.buffer},0);
   glDeleteVertexArrays(2,new int[]{ground.vao,trees==null?0:trees.vao},0);
  }
 }
 void stream(){
  int i=tile(g.x),j=tile(g.z);
  for(int n=chunks.size()-1;n>=0;n--){Chunk k=chunks.get(n);if(abs(k.i-i)>4||abs(k.j-j)>4){k.free();chunks.remove(n);}}
  for(int d=0;d<=3;d++)for(int a=i-d;a<=i+d;a++)for(int b=j-d;b<=j+d;b++){
   if(home(a,b))continue;
   boolean found=false;for(Chunk k:chunks)if(k.i==a&&k.j==b){found=true;break;}
   if(!found){chunks.add(new Chunk(a,b));if(abs(a-i)<=1&&abs(b-j)<=1)shadowX=99999;return;}
  }
 }
 void setView(float tx,float ty,float tz){
  Matrix.setLookAtM(view,0,cx,cy,cz,tx,ty,tz,0,1,0);
  Matrix.multiplyMM(vp,0,proj,0,view,0);
 }
 void drawWorld(){
  glClearColor(.56f,.73f,.8f,1);glClear(GL_COLOR_BUFFER_BIT|GL_DEPTH_BUFFER_BIT);glEnable(GL_DEPTH_TEST);
  if(pass!=2){glDepthMask(false);sky.program.use();sky.draw();glDepthMask(true);}
  Program prev=null;
  for(Item it:scenery){
   if(pass==2&&it.type.equals("PEAK")||pass!=0&&it.type.equals("REED"))continue;
   if(prev!=it.program){prev=it.program;prev.use();}
   prev.tex("surface",3,it.map);it.draw();
  }
  Program p=programs.get("GROUND");p.use();p.tex("surface",3,maps.get("earth"));for(Chunk ch:chunks)ch.ground.draw();
  p=tree.program;p.use();p.tex("surface",3,tree.map);for(Chunk ch:chunks)if(ch.trees!=null)ch.trees.draw();
  if(pass!=2){body.use();actors();}
  glBindVertexArray(0);
 }
 void render(){
  if(small!=g.lite)resize();
  stream();
  float yy=g.day==1?.112f:g.day==2?.41f:.245f;
  float norm=1/(float)sqrt(1+.165*.165+yy*yy);
  sx=.165f*norm;sy=yy*norm;sz=-norm;
  if(abs(g.x-shadowX)>41||abs(g.z-shadowZ)>41||lastDay!=g.day){
   shadowX=g.x;shadowZ=g.z;lastDay=g.day;
   pass=2;cx=g.x+180*sx;cy=180*sy;cz=g.z+180*sz;
   Matrix.orthoM(proj,0,-84,84,-83,83,.1f,370);setView(g.x,0,g.z);
   System.arraycopy(vp,0,shadowVP,0,16);shadow.bind();drawWorld();
  }
  float az=g.orbit-g.angle,dist=g.zoom*c(g.tilt);
  cy=g.zoom*s(g.tilt)+.13f;
  for(float r=1.6f;r<=dist;r+=.36f){
   float land=g.height(g.x+s(az)*r,g.z+c(az)*r);
   if(land>-.08f&&(cy<0||land+2.1f>cy*r/dist)){dist=max(3.4f,r-.88f);if(cy>0)cy=max(cy,2.5f);break;}
  }
  cx=g.x+s(az)*dist;cz=g.z+c(az)*dist;
  cy=max(cy,g.height(cx,cz)+(cy<0?.33f:.82f));
  if(abs(cy)<.06f)cy=cy<0?-.06f:.06f;
  if(below&&cy>0)g.splash=.84f;below=cy<0;
  aim=-.34f+1.7f*smooth(-.74f,1.05f,cy);
  Matrix.perspectiveM(proj,0,54,(float)width/height,.065f,900);
  if(!below&&(!small||frame%2==0)){
   pass=1;cy=-cy;setView(g.x,-aim,g.z);mirror.bind();drawWorld();cy=-cy;
  }
  pass=0;setView(g.x,aim,g.z);main.bind();drawWorld();
  app.net.project(vp,width,height);
  view[12]=view[13]=view[14]=0;
  Matrix.multiplyMM(temp,0,proj,0,view,0);Matrix.invertM(inv,0,temp,0);
  glBindFramebuffer(GL_FRAMEBUFFER,0);glViewport(0,0,width,height);glDisable(GL_DEPTH_TEST);
  water.use();water.m("inv",inv);water.f("throttle",abs(g.speed)/10.7f);
  water.f("rain",g.rain);water.f("day",g.day);water.f("splash",g.splash);water.f("bolt",g.bolt);
  glUniform2f(water.loc("resolution"),main.w,main.h);glUniform3f(water.loc("look"),-view[2],-view[6],-view[10]);
  water.tex("viewMap",2,main.rgb);water.tex("depthMap",3,main.depth);water.tex("reflection",4,mirror.rgb);water.tex("normalMap",5,maps.get("water"));
  glDrawArrays(GL_TRIANGLES,0,3);
 }
 int lastDay=-1;
 void instance(String id,float[] model){body.m("modelMatrix",model);parts.get(id).draw();}
 void relative(String id){
  Matrix.multiplyMM(world,0,pose,0,part,0);instance(id,world);
 }
 void local(float x,float y,float z){Matrix.setIdentityM(part,0);Matrix.translateM(part,0,x,y,z);}
 void ball(String id,float x,float y,float z,float r){
  local(x,y,z);Matrix.scaleM(part,0,r,r,r);relative(id);
 }
 void segment(String id,float x,float y,float z,float u,float v,float w,float r){
  local((x+u)*.5f,(y+v)*.5f,(z+w)*.5f);
  float a=u-x,b=v-y,d=w-z,len=(float)sqrt(a*a+b*b+d*d);
  if(len<.0001f)return;
  if(abs(a)+abs(d)>.00001f)Matrix.rotateM(part,0,(float)toDegrees(acos(limit(b/len,-1,1))),d,0,-a);
  Matrix.scaleM(part,0,r,len*(id.equals("ARM")?.58f:1),r);relative(id);
 }
 void boat(float x,float y,float z,float heading,boolean fishing,float timer,int level){
  Matrix.setIdentityM(pose,0);Matrix.translateM(pose,0,x,y,z);Matrix.rotateM(pose,0,-heading*57.29578f,0,1,0);
  Matrix.rotateM(pose,0,g.pitch*57.29578f,1,0,0);Matrix.rotateM(pose,0,g.roll*57.29578f,0,0,1);
  instance("BOAT",pose);
  float t=fishing?timer:0,end=3.55f+6.6f/(1+.25f*(level-1)),back=smooth(0,.65f,t)*(1-smooth(.65f,1,t)),reach=smooth(.6f,1,t)*(1-smooth(1,1.9f,t));
  float pull=smooth(end-1.9f,end-.29f,t),lift=pull*(1-smooth(end-.32f,end,t));
  local(-.34f,.52f,1.38f);Matrix.rotateM(part,0,12*back-10*reach+6*lift+1.1f*s(g.time*2),1,0,0);Matrix.translateM(part,0,.34f,-.52f,-1.38f);relative("PERSON");
  float hy=.77f+.45f*back+.22f*lift+.12f*reach,hz=.87f+.24f*back-.09f*reach;
  for(int side=-1;side<=1;side+=2){
   float ax=-.34f+side*.21f,hx=fishing?-.34f+side*.055f:side==1?.205f:-.506f;
   float y1=fishing?hy:side==1?.571f:.624f,z1=fishing?hz+.065f*side:side==1?1.336f:.987f;
   float ex=(ax+hx)*.5f+side*.132f,ey=(.99f+y1)*.5f-.14f,ez=(1.33f+z1)*.5f+.1f+.09f*back;
   segment("ARM",ax,.99f,1.33f+.08f*back,ex,ey,ez,.098f);ball("ARM",ex,ey,ez,.086f);
   segment("ARM",ex,ey,ez,hx,y1,z1,.076f);ball("HAND",hx,y1,z1,.072f);
  }
  if(!fishing)return;
  float theta=.39f+1.46f*back-.21f*reach+.7f*lift+.03f*s(t*4);
  float tipY=hy+2.84f*s(theta),tipZ=hz-2.84f*c(theta);
  segment("ROD",-.34f,hy-.27f*s(theta),hz+.27f*c(theta),-.34f,tipY,tipZ,.021f);
  float release=limit((t-.93f)/1.1f,0,1),frac=release*(1-pull);
  float by=(tipY-.53f)*(1-frac)+5.34f*release*(1-release)+frac*(.03f-y+.026f*s(t*5));
  float bz=tipZ*(1-frac)-7.4f*frac;
  segment("LINE",-.34f,tipY,tipZ,-.34f,by,bz,.006f);ball("BOB",-.34f,by,bz,.067f);
  if(pull>0&&by>.15f&&t<end-.13f){local(-.34f,by-.21f,bz);Matrix.rotateM(part,0,25*s(t*22),1,0,0);Matrix.scaleM(part,0,.07f,.21f,.10f);relative("FISH");}
 }
 float flyX,flyZ;int route=-1;
 void actors(){
  boat(g.x,g.bob,g.z,g.angle,g.fishing,g.cast,g.level);
  for(Lan.Peer peer:app.net.people.values())if(peer.dist<340)boat(peer.x,g.bob,peer.z,peer.a,peer.f,peer.cast,peer.level);
  float t=g.time;
  if(route!=(int)(t/46)){route=(int)(t/46);flyX=g.x;flyZ=g.z;}
  if(t%46<13){
   local(flyX-345+68*(t%46),66+.7f*(t%46),flyZ-178);Matrix.rotateM(part,0,-90,0,1,0);Matrix.rotateM(part,0,4,0,0,1);instance("Jet",part);
  }
  for(int j=0;j<5;j++){
   float a=t*.19f+j*.61f;Matrix.setIdentityM(pose,0);Matrix.translateM(pose,0,g.x+30*s(a),8+j+1.3f*c(2*a),g.z-30*c(a));
   Matrix.rotateM(pose,0,-90-a*57.29578f,0,1,0);instance("Gull",pose);
   for(int side=-1;side<=1;side+=2){local(0,0,0);Matrix.rotateM(part,0,side*30*s(t*6+j)*max(.08f,c(t+j)),0,0,1);Matrix.scaleM(part,0,side,1,1);relative("Wing");}
  }
 }
 @Override public void onDrawFrame(GL10 unused){
  if(broken||main==null)return;
  try{long now=System.nanoTime();float dt=limit((now-last)*1e-9f,0,.066f);last=now;g.move(dt);render();frame++;}
  catch(Exception e){fail(e);}
 }
}
