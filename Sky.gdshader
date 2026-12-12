shader_type sky;
uniform vec3 sun = vec3(0.3,.18,-.9);
uniform float day=1.;
uniform float storm=0.;
float hash(vec2 p){return fract(sin(dot(mod(p,1000.),vec2(91.23,31.71)))*4375.3);}
float n(vec2 p){
 vec2 a=floor(p),u=fract(p);u=u*u*(3.-2.*u);
 return mix(mix(hash(a),hash(a+vec2(1,0)),u.x),mix(hash(a+vec2(0,1)),hash(a+1.),u.x),u.y);
}
void sky(){
 vec3 d=EYEDIR;
 float h=max(d.y,0.);
 float glow=pow(max(0.,dot(d,sun)),6.);
 float dusk=1.-smoothstep(.04,.48,sun.y);
 vec3 horizon=mix(vec3(.86,.82,.68),vec3(1.,.51,.21),dusk);
 vec3 zenith=mix(vec3(.095,.33,.61),vec3(.09,.145,.32),dusk);
 vec3 c=mix(horizon,zenith,smoothstep(-.04,.62,h));
 c+=glow*vec3(1.,.54,.18)*.61;
 vec2 p=d.xz/(h+.08)*1.45+vec2(TIME*.008,0.);
 float cloud=n(p)*.54+n(p*2.7)*.29+n(p*7.2)*.12+n(p*18.)*.05;
 c=mix(c,mix(vec3(.94,.88,.79),vec3(.68,.35,.29),dusk)+glow*vec3(.75,.41,.13),smoothstep(.47,.67,cloud)*smoothstep(.0,.13,h));
 c=mix(vec3(.014,.028,.074)*(1.3-h)+step(.998,hash(floor(d.xy*450.)))*.5, c,day);
 c+=vec3(7.,4.,1.4)*(smoothstep(.99945,.99964,dot(d,sun)));
 COLOR=mix(c,vec3(.29,.36,.44)*(.12+day)*(.7+cloud*.5),storm*.94);
}
