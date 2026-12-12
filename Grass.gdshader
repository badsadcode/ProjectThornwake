shader_type spatial;
render_mode cull_disabled;
void vertex(){
 vec3 w=MODEL_MATRIX[3].xyz;
 VERTEX.x+=max(VERTEX.y,0.)*.23*sin(TIME*2.+w.x*.48+w.z*.69);
}
void fragment(){ALBEDO=pow(COLOR.rgb,vec3(1.7));ROUGHNESS=1.;NORMAL=normalize(mix(NORMAL,mat3(VIEW_MATRIX)*vec3(0,1,0),.78));}
