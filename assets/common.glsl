uniform float onFoot,budget,clockT,pass,day,wind;
uniform vec3 sun,craft,heading;
uniform sampler2D noiseMap,shadows;
uniform mat4 shadowVP;
float noise2(vec2 p){return texture(noiseMap,p/256.).x;}
float cloud(vec2 p){
 return .54*noise2(p)+.26*noise2(p*2.13)+.125*noise2(p*4.4)+.065*noise2(p*9.1)+.035*noise2(p*18.5);
}
vec3 haze(vec3 v) {
 float s=max(0.,dot(v,sun));
 return mix(vec3(.70,.804,.844),vec3(.961,.872,.767),pow(s,6.)*.87)+vec3(.12,.104,.084)*pow(s,22.);
}
vec3 air(vec3 c,vec3 p){
 float d=distance(p,cameraPosition);
 vec3 v=normalize(p-cameraPosition);
 float fog=max(d-7.,0.)*(.0038+.005*exp(-abs(p.y)*.094));
 return mix(c,haze(v),1.-exp(-fog*.84)) + vec3(.072,.054,.042)*pow(max(dot(sun,v),0.),24.)*smoothstep(0.,50.,d);
}
float shade(vec3 p){
 vec4 v=shadowVP*vec4(p,1.);
 vec3 q=v.xyz*.5+.5;
 if(any(greaterThan(abs(q.xy-.5),vec2(.496))))return 1.;
 return smoothstep(-.00051,.00054,texture(shadows,q.xy).r-q.z+.00033);
}
float hullShade(vec3 p){
 vec2 d=p.xz-craft.xz-sun.xz*(p.y-0.58)*1.55;
 vec2 q=vec2(dot(d,heading.zx*vec2(-1.,1.)),dot(d,heading.xz));
 return smoothstep(.25,1.32,length(q/vec2(1.1,3.2)));
}
float caustics(vec2 p){
 vec2 a=p*.54+clockT*vec2(.096,-.055);
 vec2 q=texture(noiseMap,a*.0123).yz-.5;
 vec2 b=p*.84+q*.45;
 float l=abs(noise2(b*1.3+q+clockT*.25)-.5);
 float m=abs(noise2(b*1.52-q-clockT*.23)-.5);
 return exp(-min(l,m)*54.)*.62+exp(-(m+l)*19.)*1.25;
}
