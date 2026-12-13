shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
// A faint, low hint of spray over whitewater: small puffs that rise a metre or so and fade out
// beyond about 50 m, so rapids sparkle without veiling the view behind them.
uniform float daylight = 1.;
varying vec2 particle;
varying float fade;
void vertex(){
 float age=fract(TIME*.56+COLOR.z);
 vec4 center=MODELVIEW_MATRIX*vec4(VERTEX,1.);
 particle=COLOR.xy*2.-1.;
 center.xy+=particle*(.42+age*.9);
 center.x+=sin(COLOR.z*123.)*age*.8;
 center.y+=age*(.9+.5*COLOR.z);
 fade=sin(age*3.14159)*smoothstep(1.,5.,-center.z)*(1.-smoothstep(25.,55.,-center.z));
 POSITION=PROJECTION_MATRIX*center;
}
void fragment(){
 float soft=max(0.,1.-dot(particle,particle));
 ALBEDO=vec3(.69,.85,.89)*(.06+.94*daylight);
 ALPHA=.1*fade*soft*soft;
}
