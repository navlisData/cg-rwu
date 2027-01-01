#version 330 core

out vec4 outputColor;

in vec2 texCoord;
in vec3 shadowPosition;
in vec3 worldPosition;
flat in vec4 overrideColor;
flat in float blendFactor;

uniform sampler2D texture0;
uniform float uAlphaCutoff;
uniform sampler2D uShadowMap;
uniform float uShadowBias;
uniform float uShadowStrength;
uniform vec2 uCutoutCenter;
uniform float uCutoutPixelsPerUnit;
uniform vec3 uCutoutPosition;
uniform float uCutoutRadius;

// Ordered dithering with a 4x4 Bayer matrix: hides more pixels the closer they are to the center of the cutout.
const float bayer[16] = float[16](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);

bool isCutOut()
{
    if (uCutoutRadius <= 0.0 || worldPosition.y >= uCutoutPosition.y || worldPosition.z <= uCutoutPosition.z + 0.1)
    {
        return false;
    }

    vec2 ground = vec2(worldPosition.x, worldPosition.y + worldPosition.z);
    float edge = smoothstep(uCutoutRadius * 0.55, uCutoutRadius, distance(ground, uCutoutCenter));
    // The small offset keeps rounding errors from flipping pixels that are exactly on an edge.
    ivec2 pixel = ivec2(floor(ground * uCutoutPixelsPerUnit + 0.01)) & 3;
    return mix(0.1, 1.0, edge) <= (bayer[pixel.y * 4 + pixel.x] + 0.5) / 16.0;
}

void main()
{
    vec4 texColor = texture(texture0, texCoord);
    if (texColor.a <= uAlphaCutoff || isCutOut())
    {
        discard;
    }

    outputColor = vec4(mix(texColor.rgb, overrideColor.rgb, blendFactor), texColor.a * overrideColor.a);

    if (uShadowStrength > 0.0 && texture(uShadowMap, shadowPosition.xy).r + uShadowBias < shadowPosition.z)
    {
        outputColor.rgb *= 1.0 - uShadowStrength;
    }
}
