using System;
using UnityEngine;
using UnityEngine.Rendering;

public static class ModelMaterialManager
{
    private const string MaterialResourcePath = "ModelLitMaterial";

    private static Material template;

    /// <summary>
    /// Загружает материал-шаблон из Resources.
    /// </summary>
    private static Material Template
    {
        get
        {
            if (template == null)
            {
                template = Resources.Load<Material>(
                    MaterialResourcePath
                );
            }

            if (template == null)
            {
                throw new InvalidOperationException(
                    "Не найден ModelLitMaterial. " +
                    "Создай материал в Assets/Resources/ModelLitMaterial.mat"
                );
            }

            if (template.shader == null)
            {
                throw new InvalidOperationException(
                    "У ModelLitMaterial отсутствует Shader."
                );
            }

            if (template.shader.name != "Universal Render Pipeline/Lit")
            {
                throw new InvalidOperationException(
                    "ModelLitMaterial должен использовать " +
                    "Universal Render Pipeline/Lit. Текущий Shader: " +
                    template.shader.name
                );
            }

            return template;
        }
    }

    /// <summary>
    /// Создаёт экземпляр URP Lit материала.
    /// </summary>
    public static Material CreateMaterial(
        string materialName,
        Color? color = null,
        Texture2D texture = null)
    {
        Material material = new Material(Template);

        material.name = materialName;
        material.color = color ?? Color.white;

        if (texture != null)
        {
            material.SetTexture("_BaseMap", texture);
        }

        return material;
    }

    /// <summary>
    /// Загружает текстуру из файла.
    /// </summary>
    public static Texture2D LoadTexture(string path)
    {
        if (string.IsNullOrEmpty(path) ||
            !System.IO.File.Exists(path))
        {
            Debug.LogWarning(
                "Текстура не найдена: " + path
            );

            return null;
        }

        byte[] bytes = System.IO.File.ReadAllBytes(path);

        Texture2D texture = new Texture2D(
            2,
            2,
            TextureFormat.RGBA32,
            true
        );

        if (!texture.LoadImage(bytes))
        {
            UnityEngine.Object.Destroy(texture);

            Debug.LogWarning(
                "Не удалось загрузить текстуру: " + path
            );

            return null;
        }

        texture.name = System.IO.Path.GetFileNameWithoutExtension(path);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;

        return texture;
    }

    /// <summary>
    /// Настраивает MeshRenderer для отображения модели.
    /// </summary>
    public static void ConfigureRenderer(MeshRenderer renderer)
    {
        if (renderer == null)
            return;

        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;

        renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
    }
}