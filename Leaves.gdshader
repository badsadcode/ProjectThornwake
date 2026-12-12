shader_type spatial;
render_mode cull_disabled;
void fragment(){
 if(length(VERTEX)<1.9)discard;
 ALBEDO=pow(COLOR.rgb,vec3(1.44));ROUGHNESS=1.;
}
