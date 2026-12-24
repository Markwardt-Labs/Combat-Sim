// The look of every solid surface: a PBR texture set or a plain color, with paint laid over wood, moss that grows on what faces up and near the ground, and rain that darkens and polishes.
#include "res://Assets/Shaders/Wind.gdshaderinc"

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D orm_tex : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D moss_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D noise_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform bool has_textures = false;
uniform vec3 tint : source_color = vec3(1.0);
uniform float uv_scale = 1.0;
uniform float rough = 0.7;
uniform float rough_scale = 1.0;
uniform float metal = -1.0;
uniform vec4 paint : source_color = vec4(0.0);
uniform float moss = 0.0;
uniform float climb = 0.0;
uniform float wet = 1.0;
uniform vec3 glow : source_color = vec3(0.0);
uniform float glow_energy = 0.0;
uniform float sway = 0.0;
uniform float lean = 0.0;
global uniform float wetness;
instance uniform vec4 flash : source_color = vec4(0.0);
instance uniform float fade = 1.0;
instance uniform float ground = -1000.0;

float dither(vec2 pixel) {
	return fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715))));
}

void vertex() {
	if (lean > 0.0) {
		VERTEX += wind_lean(VERTEX, MODEL_MATRIX, lean);
	}
	if (sway > 0.0) {
		vec3 anchor = MODEL_MATRIX[3].xyz;
		float reach = clamp(-VERTEX.y, 0.0, 4.0);
		float push = pow(reach, 1.3) * sway;
		float phase = TIME * 1.7 + anchor.x * 0.7 + anchor.z * 0.9 + VERTEX.x * 1.3;
		vec3 gust = wind * (0.55 + 0.45 * sin(phase) + 0.2 * sin(phase * 2.7 + reach * 3.0));
		vec3 local = (inverse(MODEL_MATRIX) * vec4(gust, 0.0)).xyz;
		VERTEX += vec3(local.x, 0.0, local.z) * push * 0.22;
		VERTEX.y += dot(local.xz, local.xz) * push * 0.02;
	}
}

void fragment() {
	if (fade < 1.0 && dither(FRAGCOORD.xy) > fade) {
		discard;
	}
	vec2 uv = UV * uv_scale;
	vec3 world_normal = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	vec3 world_position = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 color = tint;
	float roughness = rough;
	float metallic = max(metal, 0.0);
	float occlusion = 1.0;
	vec3 bump = vec3(0.5, 0.5, 1.0);
	float broad = texture(noise_tex, world_position.xz * 0.043 + world_position.y * 0.021).r;
	float fine = texture(noise_tex, world_position.xz * 0.31 + world_position.y * 0.17 + 0.37).r;
	if (has_textures) {
		vec3 base = texture(albedo_tex, uv).rgb;
		vec3 orm = texture(orm_tex, uv).rgb;
		bump = texture(normal_tex, uv).rgb;
		occlusion = orm.r;
		roughness = clamp(orm.g * rough_scale, 0.04, 1.0);
		metallic = metal >= 0.0 ? metal : orm.b;
		color = base * tint;
		if (paint.a > 0.0) {
			float grain = dot(base, vec3(0.333));
			float chipped = smoothstep(0.7, 0.8, fine * 0.5 + broad * 0.22 + (1.0 - occlusion) * 0.9 + (0.5 - grain) * 0.9);
			float cover = paint.a * (1.0 - chipped * 0.85);
			color = mix(base * 0.9, paint.rgb * (0.72 + 0.5 * grain), cover);
			roughness = mix(roughness, 0.42 + 0.2 * fine, cover);
			bump.xy = mix(bump.xy, vec2(0.5), cover * 0.45);
		}
	}
	float facing_up = smoothstep(0.25, 0.85, world_normal.y);
	float near_ground = 1.0 - smoothstep(0.0, 1.6, world_position.y - ground);
	if (moss > 0.0) {
		float growth = facing_up * (0.35 + 0.9 * broad) + near_ground * (0.25 + 0.5 * broad) + (1.0 - occlusion) * 0.5;
		if (climb > 0.0) {
			// Up a trunk the moss keeps to the side the weather comes from, in patches.
			float patches = texture(noise_tex, world_position.xz * 0.83 + world_position.y * 0.29 + 0.61).r;
			float weather = 0.5 + 0.5 * dot(normalize(world_normal.xz + vec2(0.0001)), vec2(-0.6, 0.8));
			growth += climb * smoothstep(0.35, 0.75, patches) * (0.3 + 0.7 * weather) * (1.0 - facing_up);
		}
		float covered = smoothstep(1.0 - moss * 0.9, 1.15 - moss * 0.9, growth * (0.75 + 0.5 * fine)) * (1.0 - metallic);
		vec3 green = texture(moss_tex, world_position.xz * 0.9 + world_position.y * 0.45).rgb;
		color = mix(color, green * 0.8, covered);
		roughness = mix(roughness, 0.92, covered);
		bump.xy = mix(bump.xy, vec2(0.5), covered * 0.6);
	}
	color *= mix(1.0, 0.62, near_ground * 0.5 * (1.0 - metallic));
	float soaked = wetness * wet * mix(0.3, 1.0, smoothstep(-0.3, 0.5, world_normal.y));
	color *= mix(1.0, 0.58, soaked * roughness * (1.0 - metallic));
	roughness = mix(roughness, roughness * 0.32 + 0.05, soaked * 0.85);
	color = mix(color, flash.rgb, flash.a * 0.55);
	ALBEDO = color;
	ROUGHNESS = roughness;
	METALLIC = metallic;
	AO = occlusion;
	AO_LIGHT_AFFECT = 0.35;
	NORMAL_MAP = bump;
	EMISSION = glow * glow_energy * (has_textures ? texture(albedo_tex, uv).rgb + 0.25 : vec3(1.0)) + flash.rgb * flash.a * 1.5;
}
