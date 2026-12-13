// Grass tufts (Tufts.cs): the blade shading darkens toward the root, each tuft takes its colour from the
// ground beneath (MultiMesh instance colour, multiplied into COLOR), sways in a light breeze and lets a
// little sunlight through, so a meadow glows softly against the sun.
shader_type spatial;
render_mode cull_disabled, specular_disabled;
varying float root;
void vertex(){
    vec3 w=MODEL_MATRIX[3].xyz;
    root=smoothstep(0.,.42,VERTEX.y);
    float gust=sin(TIME*1.53+w.x*.29+w.z*.14)+.46*sin(TIME*2.78+w.z*.55);
    VERTEX.xz+=VERTEX.y*VERTEX.y*vec2(.42,.14)*gust;
}
void fragment(){
    ALBEDO=pow(COLOR.rgb,vec3(2.2))*mix(.42,1.18,root);   // dark at the root, light at the tip (as v2)
    ROUGHNESS=1.;
    NORMAL=normalize(mix(NORMAL,mat3(VIEW_MATRIX)*vec3(0,1,0),.8));
    BACKLIGHT=ALBEDO*vec3(.45,.55,.25);
}
