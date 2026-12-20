in vec3 wp,vn,tone;
 void main(){
  if(pass==1.&&wp.y<0.)discard;
  vec3 v=normalize(cameraPosition-wp);
  vec3 n=normalize(vn);if(dot(v,n)<0.)n=-n;
  float key=shade(wp);
  float gloss=pow(max(0.,dot(n,normalize(sun+v))),34.);
  vec3 c=tone*(vec3(.56,.643,.745)*(.71+.29*n.y)+key*vec3(.94,.79,.61)*max(0.,dot(n,sun)));
  c+=gloss*vec3(1.,.9,.8)*.59*key*smoothstep(.3,1.,length(tone));
  c+=vec3(.3,.29,.26)*pow(1.-max(dot(v,n),0.),4.)*(.57+.43*n.y);
  if(wp.y<0.) c*=vec3(.45,.61,.58);
  frag=vec4(c,1.);
 }