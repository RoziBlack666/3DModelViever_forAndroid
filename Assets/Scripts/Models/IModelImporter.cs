using System.Threading.Tasks;
using UnityEngine;

public interface IModelImporter
{    
    /// Проверяет, умеет ли импортёр работать с указанным расширением.       
    bool CanImport(string extension);
    
    /// Загружает модель и создаёт GameObject.   
    Task<GameObject> ImportAsync(string filePath);
}