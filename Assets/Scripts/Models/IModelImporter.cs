using System.Threading.Tasks;
using UnityEngine;

public interface IModelImporter
{
    /// <summary>
    /// Проверяет, умеет ли импортёр
    /// работать с указанным расширением.
    /// </summary>
    bool CanImport(string extension);


    /// <summary>
    /// Загружает модель и создаёт GameObject.
    /// </summary>
    Task<GameObject> ImportAsync(
        string filePath);
}