using System;
using System.IO;

public static class FilePickerService
{
    private static readonly string[] SupportedExtensions =
    {
        ".obj", 
        ".stl", 
        ".fbx", 
        ".glb", 
        ".gltf"
    };

    public static void PickModelFile(Action<string> callback)
    {
        NativeFilePicker.PickFile(path =>
        {
            if (string.IsNullOrEmpty(path))
            {
                callback?.Invoke(null);
                return;
            }

            if (!IsSupportedFile(path))
            {
                UnityEngine.Debug.LogError(
                    "Неподдерживаемый формат модели: " +
                    Path.GetExtension(path));

                callback?.Invoke(null);
                return;
            }

            callback?.Invoke(path);

        });
    }

    public static bool IsSupportedFile(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        string extension = Path.GetExtension(path)
            .ToLowerInvariant();

        return Array.Exists(
            SupportedExtensions,
            item => item == extension);
    }
}