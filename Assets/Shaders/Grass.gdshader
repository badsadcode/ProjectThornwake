shader_type spatial;
render_mode cull_disabled;
varying float root;
void vertex(){
    vec3 w=MODEL_MATRIX[3].xyz;
    root=smoothstep(-.02,.37,VERTEX.y);
    float gust=sin(TIME*1.53+w.x*.29+w.z*.14)+.46*sin(TIME*2.78+w.z*.55);
    VERTEX.xz+=max(VERTEX.y,0.)*vec2(.154,.052)*gust;
}
void fragment(){
    ALBEDO=pow(COLOR.rgb,vec3(1.94))*mix(.39,1.,root);
    ROUGHNESS=1.;
    NORMAL=normalize(mix(NORMAL,mat3(VIEW_MATRIX)*vec3(0,1,0),.78));
}
