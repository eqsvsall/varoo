in vec3 wp;
void main(){
 vec3 d=normalize(wp-cameraPosition);
 float y=max(0.,d.y);
 vec3 c=mix(haze(d),vec3(.235,.505,.745),1.-exp(-y*3.9));
 float s=clamp(dot(d,sun),0.,1.);
 vec2 uv=d.xz/(.06+y)*1.43+vec2(clockT*.004,0.);
 float n=cloud(uv+1.8*cloud(uv*.7));
 float cirrus=cloud(uv*vec2(.45,2.6));
 float lum=smoothstep(.47,.77,n)*.9+.1;
 c=mix(c,mix(vec3(.72,.773,.82),vec3(1.,.99,.95),lum)+vec3(.09,.057,0.)*s,smoothstep(.44,.68,n+.14*(cirrus-.5))*smoothstep(.005,.18,y)*.87);
 c+=vec3(.175,.138,.105)*pow(s,9.)+vec3(.47,.37,.21)*pow(s,110.)+vec3(.69,.64,.47)*pow(s,830.)+vec3(1.)*smoothstep(.99983,.9999,s);
 frag=vec4(c,1.);
}
