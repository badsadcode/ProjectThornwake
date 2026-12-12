shader_type spatial;
render_mode cull_disabled;
uniform vec2 centre;
uniform vec3 sunlight;
uniform float day;
varying vec3 wp;
void vertex(){
    // Dip under the detailed terrain one sector before its outer skirt.
    vec2 d=abs((MODEL_MATRIX*vec4(VERTEX,1.)).xz-centre);
    float r=max(d.x,d.y);
    VERTEX.y-=.38+42.*(1.-smoothstep(530.,666.,r));
    wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    ALBEDO=pow(COLOR.rgb,vec3(2.2));
    ROUGHNESS=1.;
    if (COLOR.a<.5) {
        vec3 v=normalize(CAMERA_POSITION_WORLD-wp);
        float f=pow(1.-max(v.y,0.),4.);
        vec3 col=mix(vec3(.025,.185,.165),mix(vec3(.21,.41,.53),vec3(.8,.49,.25),1.-smoothstep(.05,.4,sunlight.y)),f);
        float light=pow(max(0.,dot(reflect(-v,vec3(0.,1.,0.)),sunlight)),130.);
        ALBEDO=col*.35;
        EMISSION=(col*.78+light*vec3(3.,1.65,.53))*(.065+day);
        NORMAL=mat3(VIEW_MATRIX)*vec3(0.,1.,0.);
        ROUGHNESS=.29;
    }
}
