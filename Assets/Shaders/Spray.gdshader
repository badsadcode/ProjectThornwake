shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
uniform float daylight = 1.;
varying vec2 particle;
varying float fade;
void vertex(){
 float age=fract(TIME*.56+COLOR.z);
 vec4 center=MODELVIEW_MATRIX*vec4(VERTEX,1.);
 particle=COLOR.xy*2.-1.;
 center.xy+=particle*(.64+age*1.7);
 center.x+=sin(COLOR.z*123.)*age*1.7;
 center.y+=age*(1.9+COLOR.z);
 fade=sin(age*3.14159)*smoothstep(1.,5.,-center.z);
 POSITION=PROJECTION_MATRIX*center;
}
void fragment(){
 float soft=max(0.,1.-dot(particle,particle));
 ALBEDO=vec3(.69,.85,.89)*(.06+.94*daylight);
 ALPHA=.22*fade*soft*soft;
}
