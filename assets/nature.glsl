in vec3 wp,vn,tone;
in vec2 tex;
uniform sampler2D surface,moss,albedo;
void main(){
 if(pass==1. && wp.y<-.02)discard;
 vec3 c=tone;
 #if defined(TREE) || defined(LEAF)
 if(onFoot>.5&&pass==0.&&distance(wp,cameraPosition)<5.8)discard;
 vec4 image=texture(surface,tex);
 if(image.a<.31) discard;
 c*=image.rgb;
 #endif
 if(pass==2.){ frag=vec4(1.);return;}
 #if defined(TREE) || defined(LEAF)
 if(pass==1.&&budget>.5){frag=vec4(air(c*.74,wp),1.);return;}
 #endif
 float lit=shade(wp);
 vec3 n=normalize(vn);
 float lam=dot(n,sun);
 vec3 amb=vec3(.44,.54,.638);
 vec3 key=vec3(1.25,1.1,.86);
 #ifdef GROUND
 vec2 uv=(wp.xz+wp.y*vec2(.52,.39));
 vec3 green=texture(moss,uv*.18).rgb;
 vec3 gravel=texture(surface,uv*.26).rgb;
 vec3 mixsoil=mix(gravel*vec3(1.08,1.08,1.),green*vec3(1.07,1.27,1.1),smoothstep(-.12,.65,wp.y+.45*(noise2(wp.xz)-.5)));
 c*=mixsoil*(.76+.46*texture(surface,uv*.049).r);
 c*=mix(.62,1.,smoothstep(.08,.38,abs(wp.y)));
 #elif defined(ROCK) || defined(PEAK)
 vec3 a=n*n;
 #ifdef PEAK
 vec3 p=wp*.027;
 p.y*=.48;
 #else
 vec3 p=wp*.54;
 #endif
 vec3 stone=texture(surface,p.zy).rgb*a.x+texture(surface,p.xz).rgb*a.y+texture(surface,p.xy).rgb*a.z;
 stone*=vec3(.91,1.078,1.22);
 #ifdef PEAK
 float val=cloud(wp.xz*.074+wp.y*.017);
 float bush=smoothstep(.34,.88,n.y+val*.66-.34);
 c*=mix(stone*vec3(.86,.91,.97),vec3(.115,.218,.173)*(.44+val),bush);
 c*=.68+.52*noise2(wp.xz*.64);
 lit=.85;
 #else
 vec3 green=texture(moss,p.xz*.67).rgb;
 if(budget<.5)lit=(shade(wp+n*.11)+shade(wp+n*.139+vec3(.042,0.,-.035))+shade(wp+n*.117+vec3(-.045,0.,.036)))/3.;
 lam+=.58*(stone.r-.49);
 c*=mix(stone,green*vec3(1.02,1.17,1.16),smoothstep(.62,1.24,n.y*.57+noise2(wp.xz*.76)*.71+green.g*.6)*smoothstep(-.14,.5,wp.y));
 c*=mix(.56,1.,smoothstep(.05,.39,abs(wp.y)));
 #endif
 #elif defined(BARK)
 c*=texture(surface,tex).rgb;
 #endif
 #ifdef TREE
 c*=(vec3(.5,.61,.68)+lit*vec3(.57,.5,.32))*(.62+.38*smoothstep(.0,6.,wp.y));
 #elif defined(LEAF) || defined(REED)
 c*=amb*.89+lit*key*(.23+.5*abs(lam));
 #else
 c*=amb*(.63+.37*n.y)+key*lit*max(0.,lam);
 #endif
 if(wp.y<0.){
   float oc=hullShade(wp);
   c*=vec3(.86,.94,.96)*(.6+.4*oc)*(1.+caustics(wp.xz-wp.y*.35)*lit*oc*1.19);
 }
 frag=vec4(air(c,wp),1.);
}
