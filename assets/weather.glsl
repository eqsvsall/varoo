uniform sampler2D viewMap;
uniform vec2 resolution;
uniform float rain,splash,bolt;
vec2 hashPair(vec2 p){return fract(sin(vec2(dot(p,vec2(137.31,311.3)),dot(p,vec2(283.7,172.9))))*43758.53);}
float streak(vec2 uv, float k){
 uv=uv*vec2(91.,6.)*k;
 uv.x-=uv.y*1.67;uv.y+=clockT*(5.7+.93*k);
 vec2 h=hashPair(floor(uv));
 return (1.-smoothstep(.0,.082,abs(fract(uv.x)-h.x)))*smoothstep(.07,.88,fract(uv.y))*step(.71,h.y);
}
vec3 lens(vec3 c,vec2 screen){
 vec2 uv=screen*vec2(resolution.x/resolution.y,1.);
 if(rain>0.&&cameraPosition.y>0.){
  float drops=streak(uv,.97)+streak(uv,1.64);
  c+=vec3(.21,.24,.27)*drops;
 }
 if(cameraPosition.y>0.&&(splash>0.||rain>0.)){
  vec2 a=uv*9.;
  a.y+=.92*(1.-splash)+.12*clockT*min(1.,rain);
  vec2 h=hashPair(floor(a));
  vec2 d=fract(a)-.23-.54*h;
  d.y*=.8;
  float r=length(d)/max(.002,(.036+.14*h.x)*max(splash,.52*min(rain,1.)));
  if(r<1.&&h.y<.53){
   vec3 behind=texture(viewMap,clamp(screen+d*.13,.001,.999)).rgb;
   c=mix(c,behind,.26)+vec3(.53)*exp(-length(d+vec2(.045,-.048))*81.)+.12*smoothstep(.77,1.,r)-.073;
  }
 }
 return c;
}
vec3 grade(vec3 c,vec3 dir){
 float val=dot(c,vec3(.213,.715,.072));
 c=mix(vec3(val),c,1.16);
 if(day==1.)c=c*vec3(1.12,.812,.669)+vec3(.109,.016,.055)*val;
 if(day==2.){
  c=c*vec3(.26,.39,.61)+vec3(.012,.024,.049);
  if(dir.y>.05&&val>.66){
   float l=length(dir-sun);
   c+=vec3(.64,.7,.83)*(1.-smoothstep(.016,.019,l)+.36*exp(-l*13.));
   vec2 st=dir.xz/dir.y*270.;
   c+=step(.997,hashPair(floor(st)).r)*(1.-smoothstep(.05,.42,length(fract(st)-.5)))*.74;
  }
 }
 if(rain>0.){
  c=mix(c,vec3(.42,.505,.564)*val,.57)+bolt*vec3(.38,.446,.56);
  if(bolt>.04&&dir.y>.03){
   float line=dir.x-.19-.08*dir.y-.064*(noise2(vec2(dir.y*44.,floor(clockT*.5)))-.5)-.016*noise2(vec2(dir.y*175.,1.));
   c+=bolt*exp(-abs(line)*384.)*vec3(.86,.92,1.);
  }
 }
 return c;
}
