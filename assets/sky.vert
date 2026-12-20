out vec3 wp;
void main(){wp=position+cameraPosition;gl_Position=VP*vec4(wp,1.);}
