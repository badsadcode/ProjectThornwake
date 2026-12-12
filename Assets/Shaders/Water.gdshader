// Rivers and lakes. Light model after E:\Claude\Projects\River (docs/WATER.md there):
//   ALBEDO   = light scattered inside the water body; lit by the sun, so it takes shadows and dusk colour
//   EMISSION = the bed seen through the water (refracted screen), absorbed along the path, teal first
//   specular = the engine's sky reflection and sun glint (ReflectedLightSource = Sky)
// Foam comes from Assets/Textures/Water/foam.png (v2 masks, made seamless and packed):
//   R = flowing streaks, G = fine bubble lace, B = broken patches (whitewater).
// Vertex COLOR carries the current: rg = direction in world xz (0.5 = none), b = rapids 0..1.
shader_type spatial;
render_mode cull_disabled, specular_schlick_ggx;

uniform vec2 offset;              // floating-origin shift, keeps patterns fixed to the world
uniform bool channels = false;    // false for the flat lake plane of the old valley
uniform vec3 sunlight;
uniform float day = 1.;
uniform sampler2D terrain_depth : hint_depth_texture, repeat_disable, filter_nearest;
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform sampler2D foam : filter_linear_mipmap, repeat_enable;

uniform vec3 absorption = vec3(.62, .16, .2);        // per metre of path; red goes first, so depth turns teal
uniform vec3 body_color : source_color = vec3(.035, .2, .19);
uniform float body_density = .5;                    // per metre: how quickly the water clouds over
uniform vec3 foam_color : source_color = vec3(.86, .93, .91);
uniform float refraction = .03;

varying vec3 stream;
varying vec3 wp;

void vertex(){
    stream = channels ? vec3(COLOR.rg * 2. - 1., COLOR.b) : vec3(0.);
    wp = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
}

vec3 view_at(vec2 uv, mat4 inv_proj){
    vec4 v = inv_proj * vec4(uv * 2. - 1., textureLod(terrain_depth, uv, 0.).x, 1.);
    return v.xyz / v.w;
}

// Two-phase flow map: two copies drift with the current half a cycle apart and cross-fade,
// so the pattern moves downstream without ever stretching too far.
vec3 drift(vec2 p, vec2 flow, float scale, float cycle, float t, float jitter){
    float a = fract(t / cycle + jitter), b = fract(t / cycle + jitter + .5);
    float w = 1. - abs(1. - 2. * a);
    vec3 s0 = texture(foam, (p - flow * a * cycle) / scale).rgb;
    vec3 s1 = texture(foam, (p - flow * b * cycle) / scale + vec2(.37, .61)).rgb;
    return mix(s1, s0, w);
}

// Ripple slope at q: a few crossing wavelets, cheap and in keeping with the faceted look.
vec2 ripple(vec2 q, float t){
    float a = cos(q.y * 1.7 + t * 1.4 + 1.3 * sin(q.x * .6 + t * .2));
    float b = cos(q.x * 1.3 - t * 1.1 + 1.1 * sin(q.y * .8 + t * .3));
    float c = cos((q.x + q.y) * 3.3 + t * 2.3) * .45;
    float d = cos((q.x - q.y) * 5.1 - t * 3.1) * .25;
    return vec2(.5 * b + c + d, .5 * a + c - d);
}

void fragment(){
    float t = TIME;
    vec2 p = wp.xz + offset;
    vec3 eye = CAMERA_POSITION_WORLD - wp;
    float dist = length(eye);
    float near = 1. - smoothstep(40., 260., dist);
    float rapid = stream.z;
    float moving = length(stream.xy);
    vec2 flow = stream.xy * (.6 + 2.4 * rapid);          // m/s, along the surface
    float jitter = textureLod(foam, p * .004, 6.).g * .8;   // breaks up the cross-fade pulse

    // Surface normal: ripples carried by the current, rougher in rapids, calm at a distance.
    float pa = fract(t / 2.2 + jitter), pb = fract(t / 2.2 + jitter + .5);
    float pw = 1. - abs(1. - 2. * pa);
    vec2 slope = mix(ripple(p - flow * pb * 2.2 + 17.3, t), ripple(p - flow * pa * 2.2, t), pw);
    float choppy = .05 + .05 * moving + .16 * rapid;
    vec3 n = normalize(vec3(-slope.x * choppy * near, 1., -slope.y * choppy * near));
    NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.)).xyz);

    // How much water lies behind this pixel, and the bed seen through it.
    vec3 behind = view_at(SCREEN_UV, INV_PROJECTION_MATRIX);
    float thick = max(0., VERTEX.z - behind.z);
    vec3 v = normalize(eye);
    float vertical = thick * max(.12, abs(v.y));            // roughly the depth straight down
    vec2 ruv = SCREEN_UV + n.xz * refraction * clamp(thick, 0., 2.5) / (1. + dist * .05);
    vec3 behind_r = view_at(ruv, INV_PROJECTION_MATRIX);
    if (behind_r.z > VERTEX.z - .02) { ruv = SCREEN_UV; behind_r = behind; }   // sample would be above water
    float path = max(0., VERTEX.z - behind_r.z);
    vec3 bed = textureLod(screen, ruv, clamp(path * .3, 0., 3.)).rgb;
    vec3 through = bed * exp(-absorption * path);
    float cloud = 1. - exp(-body_density * path);

    // Foam. Shores and rocks: wherever the water is thin, lapping in slow bands.
    vec3 f1 = drift(p, flow, 6.5, 3.4, t, jitter);
    vec3 f2 = drift(p * 1.9, flow * 1.15, 6.5, 2.6, t, jitter + .37);
    float lap = .5 + .5 * sin(t * 1.25 - vertical * 7. + f1.g * 3.);
    float shore = (1. - smoothstep(0., .42 + .3 * moving, vertical)) * mix(.45, 1., lap);
    float streaks = moving * (.16 + .2 * f2.g) * near;
    float white = rapid * (.55 + .35 * f2.b);
    float cover = clamp(max(max(shore, streaks), white), 0., .92);
    float pattern = max(f1.r * mix(1., .55, rapid), f1.b * rapid) + (f2.g - .5) * .35;
    float edge = 1. - cover;
    float froth = smoothstep(edge, edge + .16, pattern) * smoothstep(.02, .08, cover);
    froth *= mix(.55, 1., f2.g) * (1. - smoothstep(300., 700., dist));

    // Fresnel weight for the transmitted light; the engine adds the matching reflection.
    float facing = clamp(dot(NORMAL, normalize(-VERTEX)), 0., 1.);
    float fresnel = .02 + .98 * pow(1. - facing, 5.);
    vec3 body = body_color * cloud;
    // Keep a little body colour even at grazing angles, so a pale sky does not turn the water grey.
    ALBEDO = mix(body * (1. - .8 * fresnel), foam_color * (.7 + .3 * f2.g), froth);
    EMISSION = through * (1. - fresnel) * (1. - froth);
    ROUGHNESS = mix(.05 + .1 * rapid + .12 * smoothstep(80., 600., dist), .8, froth);
    SPECULAR = mix(.5, .1, froth);
}
