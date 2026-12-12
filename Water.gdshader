shader_type spatial;
render_mode cull_disabled;
uniform vec2 offset;
uniform sampler2D terrain_depth : hint_depth_texture, repeat_disable, filter_nearest;
uniform vec3 sunlight;
uniform float day=1.;
varying vec3 wp;
void vertex(){ wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; }
void fragment(){
 vec2 p=wp.xz+offset;
 float t=TIME;
 float a=sin(p.y*6.+t*1.6+sin(p.x*1.7+t))+sin(p.y*11.-t*1.2+sin(p.x*2.3+p.y)*2.)*.5;
 float b=sin(p.x*3.+t+sin(p.y*4.+t));
 vec3 v=normalize(CAMERA_POSITION_WORLD-wp);
 float detail=1.-smoothstep(34.,145.,length(CAMERA_POSITION_WORLD-wp));
 vec3 norm=normalize(vec3(.04*b*detail,1.,.068*a*detail));
 vec3 ref=reflect(-v,norm);
 float light=pow(max(0.,dot(ref,sunlight)),130.);
 float f=pow(1.-max(v.y,0.),4.);
 vec3 col=mix(vec3(.025,.185,.165),mix(vec3(.21,.41,.53),vec3(.8,.49,.25),1.-smoothstep(.05,.4,sunlight.y)),f);
 float currents=sin(p.x*.081+sin(p.y*.037)*3.+t*.08)+sin(p.y*.18+sin(p.x*.046)*4.);
 col*=1.+.046*currents;
 vec4 bottom=INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,textureLod(terrain_depth,SCREEN_UV,0.).x,1.);
 float depth=max(0.,VERTEX.z-bottom.z/bottom.w)*max(.18,v.y);
 col=mix(vec3(.15,.36,.25),col,smoothstep(0.,2.8,depth));
 col=mix(col,vec3(.014,.093,.13),.71*smoothstep(2.,8.,depth));
 col+=vec3(.19,.21,.17)*(1.-smoothstep(.0,.11+.028*a,depth));
 ALBEDO=col*.35;
 EMISSION=(col*.78+light*vec3(3.,1.65,.53)+vec3(.32)*detail*smoothstep(1.31,1.48,a)*max(0.,b))*(.065+day);
 ROUGHNESS=.29;
 NORMAL=mat3(VIEW_MATRIX)*norm;
}
