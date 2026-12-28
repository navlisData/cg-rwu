#version 330 core

layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec2 aTexCoord;
layout (location = 2) in vec4 aOverrideColor;
layout (location = 3) in float aBlendFactor;

out vec2 texCoord;
out vec3 shadowPosition;
out vec3 worldPosition;
flat out vec4 overrideColor;
flat out float blendFactor;

uniform mat4 uViewProjection;
uniform mat4 uWorldToShadowMap;

void main(void)
{
    texCoord = aTexCoord;
    worldPosition = aPosition;
    shadowPosition = (uWorldToShadowMap * vec4(aPosition, 1.0)).xyz;
    overrideColor = aOverrideColor;
    blendFactor = aBlendFactor;

    gl_Position = uViewProjection * vec4(aPosition, 1.0);
}
