shader_type sky;
uniform vec3 sun = vec3(.3,.18,-.9);
uniform float day=1.;
uniform float storm=0.;
// The sky also renders the radiance map that lights the scene and tints the distance (aerial
// perspective). Kept out of that pass, the sun's disc and sharp glow light nothing white by themselves.
uniform bool sun_in_light=false;
float hash(vec2 p){
    vec3 q=fract(p.xyx*vec3(.1031,.11369,.13787));
    q+=dot(q,q.yzx+19.19);
    return fract((q.x+q.y)*q.z);
}
float n(vec2 p){
    vec2 a=floor(p),u=fract(p);
    u=u*u*(3.-2.*u);
    return mix(mix(hash(a),hash(a+vec2(1,0)),u.x),mix(hash(a+vec2(0,1)),hash(a+1.),u.x),u.y);
}
void sky(){
    vec3 d=EYEDIR;
    float h=max(d.y,0.);
    float facing=max(dot(d,sun),0.);
    float glow=pow(facing,6.);
    float dusk=1.-smoothstep(.015,.53,sun.y);
    vec3 horizon=mix(vec3(.55,.74,.92),mix(vec3(.74,.37,.31),vec3(1.64,.53,.155),glow),dusk);
    vec3 zenith=mix(vec3(.048,.205,.474),vec3(.058,.093,.239),dusk);
    vec3 c=mix(horizon,zenith,1.-exp(-h*4.65));
    bool lighting=AT_CUBEMAP_PASS && !sun_in_light;
    c+=glow*vec3(1.,.51,.18)*(lighting?.15:.5);
    // Two wind layers, with a bright edge where sunlight grazes the cloud bank.
    vec2 p=d.xz/(h+.105)*1.46+vec2(TIME*.006,0.);
    float high=n(p*vec2(1.2,5.)-TIME*.011)*.68+n(p*8.)*.32;
    c+=vec3(.22,.19,.16)*smoothstep(.58,.88,high)*smoothstep(.08,.27,h);
    float detail=n(p*6.4)*.14+n(p*14.3)*.06+n(p*30.)*.03;
    float vapour=n(p)*.49+n(p*2.37)*.28+detail+.245*storm;
    float cover=smoothstep(.50,.62,vapour)*smoothstep(.008,.127,h);
    float edge=1.-smoothstep(.53,.69,vapour);
    vec3 shadow=mix(vec3(.37,.49,.665),vec3(.28,.155,.235),dusk);
    vec3 lit=mix(vec3(1.21,1.15,.98),vec3(1.42,.545,.233),dusk);
    c=mix(c,mix(shadow,lit,clamp(.24+edge*.65+glow*.42+detail*.36,0.,1.)),cover);
    if(!lighting) c+=(vec3(1.6,.69,.23)*pow(facing,90.)+vec3(8.,5.6,2.4)*smoothstep(.99953,.99966,facing))*(1.-cover*.94);
    vec3 night=mix(vec3(.049,.064,.13),vec3(.004,.012,.048),smoothstep(.0,.48,h));
    vec2 star=d.xz/(1.+h)*580.;
    night+=step(.996,hash(floor(star)))*(1.-smoothstep(.06,.32,length(fract(star)-.5)))*smoothstep(.03,.24,h)*(1.-cover);
    c=mix(night,c,day);
    // Full overcast by storm .85, so the very bright sun disc cannot shine through heavy rain.
    COLOR=mix(c,vec3(.23,.30,.39)*(.09+day)*(.49+vapour*.68),smoothstep(0.,.85,storm));
}
