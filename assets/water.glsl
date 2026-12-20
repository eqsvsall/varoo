uniform sampler2D depthMap,reflection,normalMap,foam;
uniform vec3 look;
uniform float throttle;
float foamWake(vec2 q){float aft=-dot(q,heading.xz);float side=abs(dot(q,heading.zx*vec2(-1.,1.)));return throttle*smoothstep(1.,3.,aft)*(1.-smoothstep(4.,20.,aft))*(.75*exp(-1.65*abs(side-.31*aft-.28))+.44*exp(-.35*side));}
in vec3 ray;
in vec2 uv0;
float distanceAt(vec2 uv){
 float z=texture(depthMap,uv).x;
 return .065/(1.-z*(1.-.065/900.));
}
vec3 waterNormal(vec2 p,float d){
 float t=clockT*(.55+wind*.45);
 vec2 u=p*vec2(1.,1.31);
 vec2 s=texture(normalMap,u*.025+vec2(.004,.012)*t).rg;
 s+=texture(normalMap,u.yx*.062+vec2(.013,-.009)*t).gr*.56;
 s+=texture(normalMap,u*.138-vec2(.031,.019)*t).rg*.32;
 s+=texture(normalMap,u*.281+vec2(.016,-.035)*t).gr*.179;
 s=(s-1.0295)*(.406+wind*.37);
 s.x+=.031*sin(dot(p,vec2(1.4,.79))+t*1.3);
 s.y+=.027*cos(dot(p,vec2(-.691,1.045))-t*1.35);
 return normalize(vec3(s.x,1.,s.y));
}
vec3 lake(vec3 dir,float df,vec3 base,bool below){
 float dist=-cameraPosition.y/dir.y;
 vec3 p=cameraPosition+dir*dist;
 vec3 n=waterNormal(p.xz,dist);
 float theta=clamp(abs(dot(-dir,n)),0.,1.);
 vec3 refl=reflect(dir,n);
 float shadow=mix(.093,1.,shade(p))*mix(.21,1.,hullShade(p));
 float deep=max(.0,df-dist);
 float facing=max(.05,dot(dir,look));
 vec2 offset=n.xz*min(.043,1.3/dist)*smoothstep(.0,1.7,deep);
 vec2 st=clamp(uv0+offset,.001,.999);
 float d2=distanceAt(st)/facing-dist;
 if(d2<0.){st=uv0;d2=deep;}
 vec3 through=texture(viewMap,st).rgb;
 if(below){
  vec3 aqua=mix(vec3(.055,.24,.23),vec3(.42,.548,.484),max(0.,dot(dir,sun)));
  float total=1.-smoothstep(.58,.78,theta);
  vec3 sky=mix(through*vec3(.87,1.,.95),aqua,total*.76);
  float sunray=pow(max(dot(normalize(dir+n*vec3(1.,0.,1.)),sun),.0),34.);
  return sky*.89+vec3(1.,.91,.59)*(.76*sunray+.15);
 }
 vec3 murk=mix(vec3(.023,.143,.15),vec3(.047,.251,.236),noise2(p.xz*.117));
 murk*=.61+.39*shadow;
 vec3 trans=exp(-vec3(.48,.327,.38)*d2);
 vec3 body=mix(murk,through*vec3(.91,1.04,.94),trans);
 vec2 refuv=vec2(uv0.x,1.-uv0.y)+n.xz*vec2(.159,.42)*smoothstep(.02,.52,deep);
 refuv=clamp(refuv,.001,.999);
 vec3 mir=texture(reflection,refuv).rgb;
 float fres=.081+.886*pow(1.-theta,4.4);
 vec3 c=mix(body,mir*vec3(.86,.944,.97),fres);
 float spec=clamp(dot(sun,refl),0.,1.);
 float streak=pow(max(.0,dot(normalize(refl.xz),normalize(sun.xz))),24.);
 float glint=pow(spec,620.)*3.15+pow(spec,105.)*.406+pow(spec,22.)*.097;
 c+=vec3(1.,.881,.62)*glint*shadow;
 c+=vec3(.13,.094,.056)*streak*shadow*(.5+.5*pow(spec,15.));
 vec2 q=p.xz-craft.xz;
 if(max(abs(q.x),abs(q.y))<21.){
  vec2 uv=(q+n.xz*2.1)/42.+.5;
  float pattern=foamWake(q)*(1.-smoothstep(9.,20.8,max(abs(q.x),abs(q.y))));
  vec2 r=p.xz*2.25+clockT*.44;
  float a=noise2(r*2.74+n.xz*2.54)+.67*noise2(r*6.-clockT*.46)+.36*noise2(r*11.);
  float white=smoothstep(.958,1.74,a+pattern*.68);
  float f=min(1.,pattern*(.12+.89*white)*(.42+.58*smoothstep(.45,1.37,a)));
  vec2 l=vec2(dot(q,heading.zx*vec2(-1.,1.)),dot(q,heading.xz));
  float hull=length(l/vec2(.91,2.6));
  f+=smoothstep(.96,1.,hull)*(1.-smoothstep(1.,1.13,hull))*(.14+.75*throttle)*white;
  c=mix(c,vec3(.84,.954,.964)*(.61+.39*shadow),min(1.,f));
 }
 vec2 local=p.xz-craft.xz;
 float contact=length(vec2(dot(local,heading.zx*vec2(-1.,1.)),dot(local,heading.xz)*.367));
 c*=mix(.59,1.,smoothstep(.77,1.31,contact));
 return mix(c,haze(dir),smoothstep(61.,230.,dist)*.78);
}
void main(){
 vec3 dir=normalize(ray);
 float df=distanceAt(uv0)/dot(look,dir);
 float dw=-cameraPosition.y/dir.y;
 if(dw>0. && dw<45.){
  vec2 at=cameraPosition.xz+dw*dir.xz;
  float wave=(.021*sin(dot(at,vec2(1.4,.79))+clockT*1.3)+.023*sin(dot(at,vec2(-.691,1.045))-clockT*1.35))*min(wind,1.3);
  dw+=wave/dir.y*(1.-smoothstep(14.,45.,dw));
 }
 bool below=cameraPosition.y<0.;
 vec3 c=texture(viewMap,uv0).rgb;
 vec2 hit=cameraPosition.xz+dw*dir.xz-craft.xz;
 float forward=dot(hit,heading.xz);
 float beamWidth=.81-.19*max(forward,0.)-.26*max(forward-1.33,0.);
 bool inside=!below&&forward<2.25&&forward> -2.31&&abs(dot(hit,heading.zx*vec2(-1.,1.)))<beamWidth;
 if(dw>0.&&dw<df&&!inside)c=lake(dir,df,c,below);
 float facing=max(0.,dot(dir,sun));
 if(below){
   float path=(dw>0.)?min(dw,df):df;
   vec3 fog=vec3(.12,.305,.285)+vec3(.325,.264,.17)*pow(facing,4.);
   vec3 k=exp(-vec3(.106,.085,.08)*path);
   c=mix(fog,c,k);
   float beam=0.;
   for(int i=0;i<6;i++){
    vec3 p=cameraPosition+dir*min(path,12.)*(.05+float(i)*.164);
    vec2 r=p.xz-sun.xz*p.y*1.3;
    beam+=pow(noise2(r*1.85+clockT*.29),3.);
   }
   c+=vec3(.126,.103,.062)*beam*(.19+facing)*smoothstep(.2,4.,path);
 }else{
  c+=vec3(.11,.084,.049)*pow(facing,15.);
 }
 if(budget<.5&&(dw<0. || dw>=df)){
   vec2 d=.67/resolution;
   vec3 v1=texture(viewMap,uv0+vec2(d.x,d.y)).rgb;
   vec3 v2=texture(viewMap,uv0-vec2(d.x,d.y)).rgb;
   vec3 v3=texture(viewMap,uv0+vec2(d.x,-d.y)).rgb;
   vec3 v4=texture(viewMap,uv0-vec2(d.x,-d.y)).rgb;
   vec3 avg=(v1+v2+v3+v4)*.25;
   if(!below)c+=(avg-texture(viewMap,uv0).rgb)*smoothstep(.07,.47,length(v1-v2)+length(v3-v4))*.52;
 }
 c=lens(grade(c,dir),uv0);
 vec2 center=uv0-.5;
 c*=1.055-.51*dot(center,center);
 c=clamp((c-.35)*1.066+.35,0.,1.);
 c+=vec3(.003,.014,.021)*(1.-c);
 float grain=fract(52.982*fract(dot(gl_FragCoord.xy,vec2(.06711,.005837))));
 frag=vec4(c+(grain-.5)*.012,1.);
}
