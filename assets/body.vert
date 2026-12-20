out vec3 wp,vn,tone;
void main(){
 tone=color;
 wp=(modelMatrix*vec4(position,1.)).xyz;
 vn=transpose(inverse(mat3(modelMatrix)))*normal;
 gl_Position=VP*vec4(wp,1.);
}
