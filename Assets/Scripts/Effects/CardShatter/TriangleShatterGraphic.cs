
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Отображает треугольные фрагменты изображения и управляет их движением.
/// </summary>
public class TriangleShatterGraphic : MaskableGraphic
{
    private Texture2D sourceTexture;

    private Vector2[] vertices;
    private Vector2[] uvs;
    private Vector2[] centers;
    private Vector2[] velocities;

    private float[] angularVelocities;
    private float[] rotations;

    private float elapsed;
    private float duration;
    private float gravity;

    public override Texture mainTexture =>
        sourceTexture != null ? sourceTexture : base.mainTexture;

    public void Initialize(
        Texture2D texture,
        Vector2[] sourceVertices,
        Vector2[] sourceUvs,
        Vector2[] sourceVelocities,
        float[] sourceAngularVelocities,
        float animationDuration,
        float gravityForce)
    {
        sourceTexture = texture;

        vertices = sourceVertices;
        uvs = sourceUvs;
        velocities = sourceVelocities;
        angularVelocities = sourceAngularVelocities;

        duration = Mathf.Max(0.01f, animationDuration);
        gravity = gravityForce;

        int triangleCount = vertices.Length / 3;

        centers = new Vector2[triangleCount];
        rotations = new float[triangleCount];

        for (int i = 0; i < triangleCount; i++)
        {
            int index = i * 3;

            centers[i] = (
                vertices[index] +
                vertices[index + 1] +
                vertices[index + 2]
            ) / 3f;

            rotations[i] = 0f;
        }

        elapsed = 0f;

        raycastTarget = false;
        SetAllDirty();
    }

    public void UpdateAnimation(float deltaTime)
    {
        elapsed += deltaTime;
        SetVerticesDirty();
    }

    public bool IsFinished => elapsed >= duration;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (vertices == null || centers == null)
            return;

        float time = Mathf.Min(elapsed, duration);
        float alpha = 1f - Mathf.Clamp01(time / duration);

        for (int i = 0; i < centers.Length; i++)
        {
            int index = i * 3;

            Vector2 center = centers[i];

            Vector2 offset =
                velocities[i] * time +
                Vector2.down * (0.5f * gravity * time * time);

            float angle = angularVelocities[i] * time;
            float radians = angle * Mathf.Deg2Rad;

            float sin = Mathf.Sin(radians);
            float cos = Mathf.Cos(radians);

            Color32 fragmentColor = color;
            fragmentColor.a = (byte)(255f * alpha);

            for (int j = 0; j < 3; j++)
            {
                Vector2 point = vertices[index + j] - center;

                Vector2 rotated = new Vector2(
                    point.x * cos - point.y * sin,
                    point.x * sin + point.y * cos
                );

                Vector2 finalPosition = center + rotated + offset;

                vh.AddVert(
                    finalPosition,
                    fragmentColor,
                    uvs[index + j]
                );
            }

            vh.AddTriangle(index, index + 1, index + 2);
        }
    }
}
