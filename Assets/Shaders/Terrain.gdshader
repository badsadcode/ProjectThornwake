// Ground of the streamed tiles. Vertex colours carry the climate, soils and beaches (Land.cs,
// per corner in Wake worlds); this shader adds what reads best per pixel:
//   - steep facets turn to rock one facet at a time, keeping the low-poly look crisp
//   - gentle colour breakup anchored to the world, so nothing tiles or repeats on a grid
//   - rain darkens the ground and gives it a sheen
shader_type spatial;
render_mode cull_disabled;

uniform vec2 offset;            // floating-origin shift (same as the water), keeps patterns on the world
uniform float wet = 0.;         // 0 dry .. 1 soaked, from the storm level

varying vec3 wp;

void vertex(){
    wp = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
}

float hash2(vec2 p){
    vec3 v = fract(vec3(p.xyx) * vec3(.1031, .11369, .13787));
    v += dot(v, v.yzx + 19.19);
    return fract((v.x + v.y) * v.z);
}
float noise2(vec2 p){
    vec2 i = floor(p), u = fract(p); u = u * u * (3. - 2. * u);
    return mix(mix(hash2(i), hash2(i + vec2(1., 0.)), u.x), mix(hash2(i + vec2(0., 1.)), hash2(i + 1.), u.x), u.y);
}
vec3 to_linear(vec3 c){
    return mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), step(.04045, c));
}

void fragment(){
    vec3 col = to_linear(COLOR.rgb);
    vec2 p = wp.xz + offset;
    float dist = length(CAMERA_POSITION_WORLD - wp);
    float near = 1. - smoothstep(60., 320., dist);

    // Rock on steep facets. The facet normal is flat, so each face decides on its own.
    vec3 up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.)).xyz;
    float steep = 1. - abs(up.y);
    float rock = smoothstep(.36, .58, steep + (noise2(p * .21) - .5) * .08);
    float grey = dot(col, vec3(.3, .55, .15));
    vec3 stone = mix(vec3(grey), col, .45) * vec3(.86, .88, .92);
    col = mix(col, stone, rock * .75);

    // Breakup: broad patches of light and shade, a slight warm/cool drift, fine grain close by.
    float broad = noise2(p * .043) * .6 + noise2(p * .11 + 7.3) * .4;
    float drift = noise2(p * .021 - 3.1);
    float grain = noise2(p * .9) * .5 + noise2(p * 2.3) * .5;
    col *= .9 + .2 * broad;
    col *= mix(vec3(1.03, 1., .95), vec3(.96, 1., 1.04), drift);
    col *= 1. + (grain - .5) * .1 * near;

    // Rain: wet ground is darker and slightly glossy; rock dries least.
    float soak = wet * (.8 + .2 * rock);
    ALBEDO = col * mix(1., .6, soak);
    ROUGHNESS = mix(1., .38, soak);
    SPECULAR = mix(.5, .65, soak);
}
