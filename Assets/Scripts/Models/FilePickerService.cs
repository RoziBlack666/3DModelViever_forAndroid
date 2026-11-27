using System;
using System.IO;
using UnityEngine;
using UnityEditor;


//#if UNITY_EDITOR || UNITY_STANDALONE_WIN
//using System.Windows.Forms;
//#endif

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


    /// Открывает выбор 3D-модели. Возвращает путь к выбранному файлу.    
    public static string PickModelFile()
    {
        #if UNITY_EDITOR || UNITY_STANDALONE_WIN
        
            return null;
        #elif UNITY_ANDROID

            return PickFileAndroid();            
        #else

            Debug.LogWarning("FilePickerService: платформа не поддерживается.");
            return null;
        #endif
    }


    #if UNITY_EDITOR || UNITY_STANDALONE_WIN
        //private static string PickFileWindows()
        //{
        //    using (OpenFileDialog dialog = new OpenFileDialog())
        //    {
        //        dialog.Title = "Выберите 3D-модель";
        //        dialog.Filter = "3D Models|" + "*.obj;*.stl;*.fbx;*.glb;*.gltf|" + "OBJ files|*.obj|" +
        //            "STL files|*.stl|" + "FBX files|*.fbx|" + "GLB files|*.glb|" + "GLTF files|*.gltf";

        //        dialog.Multiselect = false;

        //        DialogResult result = dialog.ShowDialog();

        //        if (result == DialogResult.OK)
        //        {
        //            return dialog.FileName;
        //        }
        //    }

        //    return null;
        //}
    #endif

    #if UNITY_ANDROID
        private static string PickFileAndroid()
        {
            try
            {
                using (AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent"))
                {
                    using (AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent"))
                    {
                        intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_OPEN_DOCUMENT"));
                        intent.Call<AndroidJavaObject>("addCategory", intentClass.GetStatic<string>("CATEGORY_OPENABLE"));
                        intent.Call<AndroidJavaObject>("setType", "*/*");

                        using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                        {
                            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                            {
                                activity.Call("startActivityForResult", intent, 777);
                            }
                        }
                    }
                }

                Debug.Log("Android File Picker открыт.");

                /*
                 * ВАЖНО:
                 *
                 * Android возвращает результат
                 * асинхронно через onActivityResult.
                 *
                 * Поэтому полноценная Android-реализация
                 * должна использовать callback/UnitySendMessage
                 * или отдельный Android bridge.
                 */

                return null;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Ошибка Android File Picker: {exception}");

                return null;
            }
        }
    #endif


    /// Проверяет расширение файла.    
    public static bool IsSupportedFile(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            return false;
        }

        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        foreach (string supportedExtension in SupportedExtensions)
        {
            if (extension == supportedExtension)
            {
                return true;
            }
        }

        return false;
    }
}