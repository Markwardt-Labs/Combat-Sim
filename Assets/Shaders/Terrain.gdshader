shader_type spatial;
render_mode cull_back;

// The ground of the valley: seven texture sets laid out by a control map and by the slope, blended by their own relief, with rain that darkens, polishes and gathers into rippling puddles.
uniform sampler2D control : filter_linear, repeat_disable;
uniform sampler2D noise_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform float extent = 105.0;
uniform sampler2D floor_color : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D floor_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D floor_orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D litter_color : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D litter_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D litter_orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D dirt_color : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D dirt_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D dirt_orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D mud_color : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D mud_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D mud_orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D cobble_color : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D cobble_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D cobble_orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tiles_color : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tiles_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tiles_orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rock_color : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rock_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rock_orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
global uniform float wetness;
global uniform float rain;

varying vec3 world_position;
varying vec3 world_normal;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

// Rings that spread from raindrops falling on a grid of cells, as a slope to add to the normal.
vec2 ripples(vec2 position, float time) {
	vec2 slope = vec2(0.0);
	for (int layer = 0; layer < 2; layer++) {
		vec2 scaled = position * (layer == 0 ? 2.3 : 3.7) + float(layer) * 7.3;
		vec2 cell = floor(scaled);
		vec2 seed = fract(sin(vec2(dot(cell, vec2(127.1, 311.7)), dot(cell, vec2(269.5, 183.3)))) * 43758.5453);
		float age = fract(time * (0.7 + 0.5 * seed.x) + seed.y);
		vec2 offset = fract(scaled) - 0.25 - 0.5 * seed;
		float distance_to = length(offset);
		float ring = sin((distance_to - age * 0.45) * 60.0) * smoothstep(0.06, 0.0, abs(distance_to - age * 0.45)) * (1.0 - age);
		slope += normalize(offset + 0.0001) * ring;
	}
	return slope;
}

void fragment() {
	vec2 place = world_position.xz;
	vec2 dx = dFdx(place);
	vec2 dy = dFdy(place);
	vec4 paint = texture(control, place / (2.0 * extent) + 0.5);
	float broad = texture(noise_tex, place * 0.021).r;
	float medium = texture(noise_tex, place * 0.11 + 0.31).r;
	float fine = texture(noise_tex, place * 0.63 + 0.57).r;
	float jitter = (medium - 0.5) * 0.5 + (fine - 0.5) * 0.25;

	vec2 uv = place / 3.2;
	vec3 color = textureGrad(floor_color, uv, dx / 3.2, dy / 3.2).rgb;
	vec3 orm = textureGrad(floor_orm, uv, dx / 3.2, dy / 3.2).rgb;
	vec2 bump = textureGrad(floor_normal, uv, dx / 3.2, dy / 3.2).rg;
	// A second, larger copy of the forest floor hides its repetition in the distance.
	vec2 wide = place / 11.0 + 0.4;
	float far = smoothstep(18.0, 60.0, length(VERTEX));
	color = mix(color, textureGrad(floor_color, wide, dx / 11.0, dy / 11.0).rgb, far * 0.7);
	// The scanned floor is pale and dry, where this one is deep moss under old trees.
	color *= vec3(0.6, 0.74, 0.56) * mix(0.8, 1.1, broad);
	float relief = orm.r;

	float litter = smoothstep(0.42, 0.86, broad * 0.5 + medium * 0.4 + fine * 0.22) * (1.0 - max(max(paint.b, paint.a), paint.r)) * (1.0 - far * 0.6);
	if (litter > 0.004) {
		vec2 at = place / 2.8 + 0.21;
		vec3 next = textureGrad(litter_orm, at, dx / 2.8, dy / 2.8).rgb;
		float blend = clamp((litter * 1.5 - 0.3 + (next.r - relief) * 0.5) / 0.8, 0.0, 0.85);
		color = mix(color, textureGrad(litter_color, at, dx / 2.8, dy / 2.8).rgb * 1.5 * mix(0.85, 1.1, medium), blend);
		bump = mix(bump, textureGrad(litter_normal, at, dx / 2.8, dy / 2.8).rg, blend);
		orm = mix(orm, next, blend);
		relief = mix(relief, next.r, blend);
	}
	float dirt = clamp(paint.r + jitter * step(0.02, paint.r), 0.0, 1.0);
	if (dirt > 0.004) {
		vec2 at = place / 3.0 + 0.63;
		vec3 next = textureGrad(dirt_orm, at, dx / 3.0, dy / 3.0).rgb;
		float blend = clamp((dirt * 1.8 - 0.4 + (next.r - relief) * 0.9) / 0.3, 0.0, 1.0);
		color = mix(color, textureGrad(dirt_color, at, dx / 3.0, dy / 3.0).rgb, blend);
		bump = mix(bump, textureGrad(dirt_normal, at, dx / 3.0, dy / 3.0).rg, blend);
		orm = mix(orm, next, blend);
		relief = mix(relief, next.r, blend);
	}
	float cobble = clamp(paint.b + jitter * step(0.02, paint.b), 0.0, 1.0);
	if (cobble > 0.004) {
		vec2 at = place / 2.6;
		vec3 next = textureGrad(cobble_orm, at, dx / 2.6, dy / 2.6).rgb;
		float blend = clamp((cobble * 1.9 - 0.45 + (next.r - relief) * 1.2) / 0.25, 0.0, 1.0);
		color = mix(color, textureGrad(cobble_color, at, dx / 2.6, dy / 2.6).rgb, blend);
		bump = mix(bump, textureGrad(cobble_normal, at, dx / 2.6, dy / 2.6).rg, blend);
		orm = mix(orm, next, blend);
		relief = mix(relief, next.r, blend);
	}
	float tiles = clamp(paint.a + jitter * step(0.02, paint.a), 0.0, 1.0);
	if (tiles > 0.004) {
		vec2 at = place / 3.2;
		vec3 next = textureGrad(tiles_orm, at, dx / 3.2, dy / 3.2).rgb;
		float blend = clamp((tiles * 1.9 - 0.45 + (next.r - relief) * 1.2) / 0.25, 0.0, 1.0);
		// Moss and dirt gather where the paving is seldom walked, in broad patches.
		vec3 paving = textureGrad(tiles_color, at, dx / 3.2, dy / 3.2).rgb * mix(0.62, 0.9, medium);
		paving = mix(paving, paving * vec3(0.62, 0.8, 0.5), smoothstep(0.5, 0.8, broad * 0.6 + fine * 0.5) * 0.7);
		color = mix(color, paving, blend);
		bump = mix(bump, textureGrad(tiles_normal, at, dx / 3.2, dy / 3.2).rg, blend);
		orm = mix(orm, next, blend);
		relief = mix(relief, next.r, blend);
	}
	float mud = clamp(paint.g + jitter * step(0.02, paint.g), 0.0, 1.0);
	if (mud > 0.004) {
		vec2 at = place / 3.4 + 0.17;
		vec3 next = textureGrad(mud_orm, at, dx / 3.4, dy / 3.4).rgb;
		float blend = clamp((mud * 1.8 - 0.4 + (relief - next.r) * 0.6) / 0.3, 0.0, 1.0);
		color = mix(color, textureGrad(mud_color, at, dx / 3.4, dy / 3.4).rgb, blend);
		bump = mix(bump, textureGrad(mud_normal, at, dx / 3.4, dy / 3.4).rg, blend);
		orm = mix(orm, next, blend);
		relief = mix(relief, next.r, blend);
	}
	float steep = smoothstep(0.24, 0.42, 1.0 - world_normal.y + jitter * 0.12);
	if (steep > 0.004) {
		vec2 at = place / 5.5 + world_position.y / 5.5;
		vec3 next = textureGrad(rock_orm, at, dx / 5.5, dy / 5.5).rgb;
		color = mix(color, textureGrad(rock_color, at, dx / 5.5, dy / 5.5).rgb * 0.8, steep);
		bump = mix(bump, textureGrad(rock_normal, at, dx / 5.5, dy / 5.5).rg, steep);
		orm = mix(orm, next, steep);
		relief = mix(relief, next.r, steep);
	}

	// Water stands where the ground is low within its own relief, most of all in mud.
	float level = wetness * (0.34 + 0.4 * mud + 0.16 * broad) * (1.0 - steep);
	float pool = smoothstep(level - 0.06, level - 0.16, relief + (medium - 0.5) * 0.2) * step(0.05, wetness);
	float damp = wetness * mix(0.75, 1.0, medium);
	color *= mix(1.0, 0.66, damp * orm.g);
	float roughness = mix(orm.g, orm.g * 0.42 + 0.06, damp * 0.8);
	color = mix(color, color * 0.45, pool);
	roughness = mix(roughness, 0.03, pool);
	bump = mix(bump, vec2(0.5), pool);
	if (pool > 0.01 && rain > 0.0) {
		bump += ripples(place, TIME) * 0.035 * pool * rain * smoothstep(40.0, 10.0, length(VERTEX));
	}
	ALBEDO = color;
	ROUGHNESS = roughness;
	METALLIC = 0.0;
	SPECULAR = mix(0.5, 0.7, pool);
	AO = mix(orm.r, 1.0, pool);
	AO_LIGHT_AFFECT = 0.4;
	NORMAL_MAP = vec3(bump, 1.0);
}
