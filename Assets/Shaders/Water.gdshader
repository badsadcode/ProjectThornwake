shader_type spatial;
render_mode cull_disabled;
uniform vec2 offset;
uniform bool channels=false;
varying vec3 stream;
uniform sampler2D terrain_depth : hint_depth_texture, repeat_disable, filter_nearest;
uniform vec3 sunlight;
uniform float day=1.;
varying vec3 wp;
void vertex(){ stream=channels?vec3(COLOR.rg*2.-1.,COLOR.b):vec3(0.); wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; }
float hash(vec2 p){
 vec3 v=fract(vec3(p.xyx)*vec3(.1031,.11369,.13787));
 v+=dot(v,v.yzx+19.19);
 return fract((v.x+v.y)*v.z);
}
float noise2(vec2 p){
 vec2 i=floor(p),u=fract(p);u=u*u*(3.-2.*u);
 return mix(mix(hash(i),hash(i+vec2(1.,0.)),u.x),mix(hash(i+vec2(0.,1.)),hash(i+1.),u.x),u.y);
}
float whitewater(vec2 q){
 vec2 v=q*vec2(1.7,.78);
 return .48*noise2(v)+.27*noise2(v*2.35)+.17*noise2(v*5.2)+.08*noise2(v*12.6);
}
void fragment(){
 vec2 p=wp.xz+offset;
 float t=TIME;
 float rapid=stream.z;
 float speed=length(stream.xy);
 vec2 drift=stream.xy*(.75+2.35*rapid);
 float phase=fract(t*.19);
 vec2 q=p-drift*phase/.19;
 vec2 r=p-drift*(fract(phase+.5))/.19;
 float blend=abs(phase*2.-1.);
 float streak=mix(sin(q.x*4.+sin(q.y*1.93))*sin(q.y*3.+q.x),sin(r.x*4.+sin(r.y*1.93))*sin(r.y*3.+r.x),blend);
 p+=stream.xy*streak*.06;
 float a=sin(p.y*6.+t*1.6+sin(p.x*1.7+t))+sin(p.y*11.-t*1.2+sin(p.x*2.3+p.y)*2.)*.5;
 float b=sin(p.x*3.+t+sin(p.y*4.+t));
 vec3 v=normalize(CAMERA_POSITION_WORLD-wp);
 float detail=1.-smoothstep(34.,145.,length(CAMERA_POSITION_WORLD-wp));
 vec3 base=mat3(INV_VIEW_MATRIX)*NORMAL;
 vec3 norm=normalize(mix(vec3(0.,1.,0.),base,rapid*.66)+vec3(.04*b,0.,.068*a)*detail+vec3(streak*.034,0.,streak*.036)*speed);
 vec3 ref=reflect(-v,norm);
 float light=pow(max(0.,dot(ref,sunlight)),130.);
 float f=pow(1.-max(v.y,0.),4.);
 vec3 col=mix(vec3(.025,.185,.165),mix(vec3(.21,.41,.53),vec3(.8,.49,.25),1.-smoothstep(.05,.4,sunlight.y)),f);
 vec3 distant=col;
 float currents=sin(p.x*.081+sin(p.y*.037)*3.+t*.08)+sin(p.y*.18+sin(p.x*.046)*4.);
 col*=1.+.046*currents;
 vec4 bottom=INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,textureLod(terrain_depth,SCREEN_UV,0.).x,1.);
 float depth=max(0.,VERTEX.z-bottom.z/bottom.w)*max(.18,v.y);
 col=mix(vec3(.15,.36,.25),col,smoothstep(0.,2.8,depth));
 col=mix(col,vec3(.014,.093,.13),.71*smoothstep(2.,8.,depth));
 col+=vec3(.19,.21,.17)*(1.-smoothstep(.0,.11+.028*a,depth));
 float froth=0.;
 if(rapid>.01){
    float churn=mix(whitewater(q),whitewater(r),blend);
    float bands=noise2(p*.47+vec2(3.2,0.))-.5;
    froth=rapid*smoothstep(.31,.7,churn+.26*bands+.06*a);
    col=mix(col,vec3(.033,.23,.235),rapid*.64);
 }
 col=mix(col,vec3(.75,.91,.89),froth*.89);
 col+=vec3(.07,.1,.09)*speed*detail*smoothstep(.55,.93,streak);
 col=mix(col,distant,smoothstep(310.,610.,length(wp-CAMERA_POSITION_WORLD)));
 ALBEDO=col*.35;
 EMISSION=(col*.78+light*vec3(3.,1.65,.53)+vec3(.32)*detail*smoothstep(1.31,1.48,a)*max(0.,b))*(.065+day);
 ROUGHNESS=.29;
 NORMAL=mat3(VIEW_MATRIX)*norm;
}
