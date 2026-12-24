shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;

// A fire: one card that turns to whoever looks at it, with tongues of flame cut out of scrolling noise.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
uniform vec3 inner : source_color = vec3(1.0, 0.84, 0.46);
uniform vec3 outer : source_color = vec3(1.0, 0.3, 0.05);
uniform float energy = 4.0;
instance uniform float phase = 0.0;

void vertex() {
	vec3 anchor = MODEL_MATRIX[3].xyz;
	vec3 toward = CAMERA_POSITION_WORLD - anchor;
	toward.y = 0.0;
	vec3 side = normalize(cross(vec3(0.0, 1.0, 0.0), toward + vec3(0.0, 0.0, 0.0001)));
	float size = length(MODEL_MATRIX[1].xyz);
	vec3 world = anchor + (side * VERTEX.x + vec3(0.0, 1.0, 0.0) * VERTEX.y) * size;
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(world, 1.0);
}

void fragment() {
	float up = 1.0 - UV.y;
	float rise = TIME * 1.25 + phase;
	float slow = texture(noise_tex, vec2(UV.x * 0.55 + phase, UV.y * 0.45 + rise)).r;
	float quick = texture(noise_tex, vec2(UV.x * 1.3 - phase, UV.y * 0.95 + rise * 1.8)).r;
	float across = abs(UV.x - 0.5 + (slow - 0.5) * 0.5 * up);
	float width = mix(0.4, 0.02, pow(up, 1.25));
	float body = 1.0 - smoothstep(width * 0.45, width, across);
	float tongues = smoothstep(up * 1.2 - 0.2, up * 1.2 + 0.22, quick * 0.75 + slow * 0.5);
	float flame = body * tongues * smoothstep(0.0, 0.08, up);
	float heat = flame * (1.0 - up * 0.65);
	ALBEDO = mix(outer, inner, smoothstep(0.25, 0.85, heat)) * energy * flame;
	ALPHA = flame;
}
