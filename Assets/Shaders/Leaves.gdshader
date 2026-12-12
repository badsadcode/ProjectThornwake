shader_type spatial;
render_mode cull_disabled;
varying float canopy;
varying float variation;
void vertex(){
    // The local basis is stable through world rebases.
    float phase=dot(MODEL_MATRIX[0].xz,vec2(13.71,7.29));
    variation=sin(phase);
    canopy=smoothstep(.8,8.,VERTEX.y);
    float gust=sin(TIME*1.12+phase)*.71+sin(TIME*2.35+VERTEX.y*.67)*.29;
    VERTEX.xz+=canopy*canopy*gust*vec2(.105,.036);
}
void fragment(){
    if(length(VERTEX)<1.9)discard;
    vec3 tint=mix(vec3(.91,.97,1.04),vec3(1.11,1.025,.83),variation*.5+.5);
    ALBEDO=pow(COLOR.rgb,vec3(1.78))*tint*mix(.63,1.12,canopy);
    ROUGHNESS=1.;
}
