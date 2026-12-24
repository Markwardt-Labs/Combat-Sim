shader_type spatial;
render_mode cull_back;

// Rock with fire in it: the stone of a falling meteor or of the spikes an upheaval drives out of the ground. Dark and rough, with veins that glow and a rim that burns as far as its heat says.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
uniform vec3 rock : source_color = vec3(0.075, 0.062, 0.055);
uniform vec3 pale : source_color = vec3(0.27, 0.25, 0.23);
instance uniform vec4 tint = vec4(1.0, 0.4, 0.1, 0.0);
// How hot the rock is, a seed, how much of its rim burns, and how pale its stone is, from the black of a meteor to the gray of the ground.
instance uniform vec4 look = vec4(1.0, 0.0, 1.0, 0.0);
varying vec3 local;

void vertex() {
	local = VERTEX;
}

void fragment() {
	vec3 weight = abs(normalize(local));
	weight /= weight.x + weight.y + weight.z;
	float grain = texture(noise_tex, local.yz * 0.7 + look.y).r * weight.x
		+ texture(noise_tex, local.xz * 0.7 + look.y).r * weight.y
		+ texture(noise_tex, local.xy * 0.7 - look.y).r * weight.z;
	float veins = pow(max(1.0 - abs(grain - 0.5) * 2.0, 0.0), 7.0);
	float facing = clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0);
	ALBEDO = mix(rock, pale, look.w) * (0.55 + 0.9 * grain);
	ROUGHNESS = 0.92;
	SPECULAR = 0.3;
	EMISSION = tint.rgb * (veins * 2.4 + pow(1.0 - facing, 3.0) * 0.9 * look.z) * look.x;
}
