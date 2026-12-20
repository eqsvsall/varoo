layout(location=0) in vec3 position;
layout(location=1) in vec3 normal;
layout(location=2) in vec3 color;
layout(location=3) in vec2 uv;
layout(location=4) in mat4 instanceMatrix;
layout(location=8) in vec3 instanceColor;
uniform mat4 VP,modelMatrix;
uniform vec3 cameraPosition;
