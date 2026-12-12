shader_type spatial;
render_mode cull_disabled;

// Keep the strata fixed to the carving when the floating origin shifts.
varying vec3 stone_pos;
varying float upward;
void vertex() {
    stone_pos = VERTEX;
    upward = NORMAL.y;
}
float grain(vec3 p) {
    vec3 a = fract(p * vec3(0.1031, 0.1030, 0.0973));
    a += dot(a, a.yzx + 33.33);
    return fract((a.x + a.y) * a.z);
}
float cloud(vec3 p) {
    vec3 i = floor(p);
    vec3 t = smoothstep(vec3(0.0), vec3(1.0), fract(p));
    vec3 x = vec3(1,0,0), y = x.zxy, z = x.yzx;
    return mix(mix(mix(grain(i), grain(i+x), t.x), mix(grain(i+y), grain(i+x+y), t.x), t.y),
               mix(mix(grain(i+z), grain(i+x+z), t.x), mix(grain(i+y+z), grain(i+1.0), t.x), t.y), t.z);
}
void fragment() {
    vec3 p = stone_pos;
    float damp = cloud(p * vec3(3.3,1.8,3.3));
    float fleck = cloud(p * 21.0);
    float bands = cloud(p * vec3(1.4,12.0,1.4) + damp);
    float close_up = 1.0 - smoothstep(9.0, 32.0, length(VERTEX));
    float stain = damp * 0.58 + fleck * 0.27 + bands * 0.15;
    float moss = smoothstep(0.69,0.77,stain + max(upward,0.0)*0.10 - smoothstep(2.4,4.8,p.y)*0.09);
    float footing = smoothstep(-0.2,0.66,p.y);
    vec3 base = pow(COLOR.rgb,vec3(2.2));
    vec3 patina = base * (1.22 - 0.54*stain + 0.32*(fleck-0.5) + 0.21*(bands-0.5));
    patina = mix(patina,vec3(0.105,0.126,0.032)*(0.5+fleck),moss*0.84);
    ALBEDO = mix(base,patina,close_up) * mix(0.68,1.0,footing);
    ROUGHNESS = 0.98;
}
