// Distant tree clumps on the far landscape (Horizon.cs). Each instance carries its tint in COLOR.
// Clumps inside the detailed tile ring hide themselves, so the near trees take over there, and
// they sink with the far terrain where it dips under the detailed tiles (same curve as Horizon).
shader_type spatial;
render_mode cull_back;

uniform vec2 centre;   // centre of the detailed ring, local coordinates

vec3 to_linear(vec3 c){
    return mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), step(.04045, c));
}

void vertex(){
    vec2 d = abs((MODEL_MATRIX * vec4(0., 0., 0., 1.)).xz - centre);
    float r = max(d.x, d.y);
    if (r < 652.) VERTEX = vec3(0.);                       // the detailed tiles have real trees here
    VERTEX.y -= (.38 + 42. * (1. - smoothstep(530., 666., r))) / max(.001, length(MODEL_MATRIX[1].xyz));
}

void fragment(){
    ALBEDO = to_linear(max(COLOR.rgb, vec3(0.)));
    ROUGHNESS = 1.;
}
