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
    ALBEDO=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2)); // pow of a negative is NaN: a white firefly that bloom turns into an orb
    ROUGHNESS=1.;
    if (COLOR.a<.5) {
        // Distant water: lit like the near water's deep body. The sky reflection and sun glint
        // come from the engine, so they follow the weather (no hand-made glint that ignores clouds).
        ALBEDO=vec3(.02,.12,.12);
        NORMAL=mat3(VIEW_MATRIX)*vec3(0.,1.,0.);
        ROUGHNESS=.18;
        SPECULAR=.5;
    }
}
