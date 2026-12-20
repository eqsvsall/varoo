out vec3 ray;
out vec2 uv0;
uniform mat4 inv;
void main(){
 vec2 p=vec2(gl_VertexID==1?3.:-1.,gl_VertexID==2?3.:-1.);
 uv0=p*.5+.5;
 ray=(inv*vec4(p,1.,1.)).xyz;
 gl_Position=vec4(p,0.,1.);
}
